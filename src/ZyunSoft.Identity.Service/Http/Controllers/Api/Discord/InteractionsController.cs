using System.Text;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;

using NSec.Cryptography;

using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.Http.Discord;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Telegram;
using ZyunSoft.Identity.Service.Workflows.UserNotifications;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.Discord;

/// <summary>Приймає інтерактивні події Discord-бота.</summary>
[ApiController]
[Route("api/discord/interactions")]
public sealed class InteractionsController(
	DiscordBotOptions options,
	TerminateSessionFromProviderWorkflow terminateSessionWorkflow,
	UserRepository userRepository,
	TelegramUserAuthorizationRequestWorkflow authorizationRequestWorkflow,
	DiscordAuthorizationTotpStore authorizationTotpStore,
	ILogger<InteractionsController> logger) : ControllerBase
{
	/// <summary>Обробляє Discord Ping та натискання кнопок сповіщень.</summary>
	[HttpPost]
	public async Task<IActionResult> PostAsync(CancellationToken cancellationToken = default)
	{
		if (logger.IsEnabled(LogLevel.Information))
		{
			logger.LogInformation(
				"Отримано Discord interaction callback: contentLength={ContentLength}, hasSignature={HasSignature}, hasTimestamp={HasTimestamp}.",
				Request.ContentLength,
				Request.Headers.TryGetValue("X-Signature-Ed25519", out _),
				Request.Headers.TryGetValue("X-Signature-Timestamp", out _));
		}
		if (!await VerifySignatureAsync(cancellationToken))
		{
			logger.LogWarning(
				"Discord interaction відхилено: підпис не пройшов перевірку (налаштовано token={TokenConfigured}, applicationId={ApplicationConfigured}, publicKey={PublicKeyConfigured}).",
				!string.IsNullOrWhiteSpace(options.Token),
				!string.IsNullOrWhiteSpace(options.ApplicationId),
				!string.IsNullOrWhiteSpace(options.PublicKey));
			return Unauthorized();
		}

		JsonDocument document;
		try
		{
			document = await JsonDocument.ParseAsync(Request.Body, cancellationToken: cancellationToken);
		}
		catch (JsonException exception)
		{
			logger.LogWarning(exception, "Discord interaction містить некоректний JSON.");
			return InteractionMessage("Не вдалося обробити дію Discord.");
		}
		using (document)
		{
			JsonElement root = document.RootElement;
			if (root.TryGetProperty("type", out JsonElement type) && type.GetInt32() == 1)
			{
				return new JsonResult(new { type = 1 });
			}

			var customId = root.TryGetProperty("data", out JsonElement data)
				&& data.TryGetProperty("custom_id", out JsonElement custom)
				? custom.GetString()
				: null;
			if (customId is null
				&& root.TryGetProperty("data", out JsonElement commandData)
				&& commandData.TryGetProperty("name", out JsonElement commandName)
				&& (commandName.GetString() == "logout_all_sessions" || commandName.GetString() == "завершити_всі_сесії")
				&& TryGetDiscordUserId(root, out var commandDiscordUserId))
			{
				ArgumentNullException.ThrowIfNull(commandDiscordUserId);
				var count = await terminateSessionWorkflow.GetActiveSessionCountAsync(
					Provider.Discord, commandDiscordUserId, cancellationToken);
				return InteractionResponse(
					count == 0 ? "✅ Усі сесії вже завершено." : $"⚠️ Підтвердьте завершення всіх активних сесій ({count}).",
					count == 0 ? [] : AllSessionsConfirmationComponents());
			}
			if (customId is not null && customId.StartsWith("session_logout_request:", StringComparison.Ordinal)
				&& Guid.TryParse(customId["session_logout_request:".Length..], out Guid sessionId)
				&& TryGetDiscordUserId(root, out var discordUserId))
			{
				ArgumentNullException.ThrowIfNull(discordUserId);
				// На першому натисканні відповідаємо без запитів до БД, щоб Discord
				// не вважав interaction простроченим. Перевірки виконуються після підтвердження.
				return UpdateMessage(
					"⚠️ Ви впевнені, що хочете завершити цю сесію?",
					ConfirmationComponents(sessionId));
			}

			if (customId == "sessions_logout_all_request" && TryGetDiscordUserId(root, out var allRequestDiscordUserId))
			{
				ArgumentNullException.ThrowIfNull(allRequestDiscordUserId);
				var count = await terminateSessionWorkflow.GetActiveSessionCountAsync(
					Provider.Discord, allRequestDiscordUserId, cancellationToken);
				if (count == 0)
				{
					return UpdateCompletedMessage("✅ Усі сесії вже завершено.");
				}

				return UpdateMessage($"⚠️ Ви впевнені, що хочете завершити всі активні сесії ({count})?", AllSessionsConfirmationComponents());
			}

			if (customId == "sessions_logout_all_confirm" && TryGetDiscordUserId(root, out var allConfirmDiscordUserId))
			{
				ArgumentNullException.ThrowIfNull(allConfirmDiscordUserId);
				User? user = await userRepository.FindByProviderAsync(Provider.Discord, allConfirmDiscordUserId, cancellationToken);
				if (user is null)
				{
					return UpdateCompletedMessage("✅ Усі сесії вже завершено.");
				}
				_ = await terminateSessionWorkflow.ExecuteAllAsync(
					Provider.Discord, allConfirmDiscordUserId, cancellationToken);
				return UpdateCompletedMessage("✅ Усі сесії завершено.");
			}

			if (customId == "sessions_logout_all_cancel")
			{
				return UpdateMessage("↩️ Завершення скасовано.", Array.Empty<object>());
			}

			if (customId is not null && customId.StartsWith("session_logout_cancel:", StringComparison.Ordinal)
				&& Guid.TryParse(customId["session_logout_cancel:".Length..], out Guid cancelledSessionId))
			{
				return UpdateMessage(null, SessionLogoutComponents(cancelledSessionId));
			}

			if (customId is not null && customId.StartsWith("session_logout_confirm:", StringComparison.Ordinal)
				&& Guid.TryParse(customId["session_logout_confirm:".Length..], out Guid confirmedSessionId)
				&& TryGetDiscordUserId(root, out var confirmedDiscordUserId))
			{
				ArgumentNullException.ThrowIfNull(confirmedDiscordUserId);
				User? user = await userRepository.FindByProviderAsync(Provider.Discord, confirmedDiscordUserId, cancellationToken);
				if (user is null || !await terminateSessionWorkflow.CanExecuteAsync(Provider.Discord, confirmedDiscordUserId, new SessionId(confirmedSessionId), cancellationToken))
				{
					return UpdateCompletedMessage("✅ Сесію завершено або її вже було завершено.");
				}
				var terminated = await terminateSessionWorkflow.ExecuteAsync(
					Provider.Discord,
					confirmedDiscordUserId,
					new SessionId(confirmedSessionId),
					cancellationToken);
				return UpdateCompletedMessage(terminated ? "✅ Сесію завершено." : "✅ Сесію уже було завершено.");
			}

			if (customId is not null && customId.StartsWith("auth_request_confirm:", StringComparison.Ordinal)
				&& Guid.TryParse(customId["auth_request_confirm:".Length..], out Guid approvalFlowId)
				&& TryGetDiscordUserId(root, out var approvalDiscordUserId))
			{
				ArgumentNullException.ThrowIfNull(approvalDiscordUserId);
				User? user = await userRepository.FindByProviderAsync(Provider.Discord, approvalDiscordUserId, cancellationToken);
				if (user is null)
				{
					return UpdateMessage("❌ Обліковий запис для цього запиту не знайдено.", Array.Empty<object>());
				}

				return user.Data.HasTotp
					? AuthTotpModal(approvalFlowId)
					: UpdateMessage("⚠️ Ви впевнені, що хочете підтвердити авторизацію?", AuthAuthorizationConfirmationComponents(approvalFlowId));
			}

			if (customId is not null && customId.StartsWith("auth_request_approve:", StringComparison.Ordinal)
				&& Guid.TryParse(customId["auth_request_approve:".Length..], out Guid finalApprovalFlowId)
				&& TryGetDiscordUserId(root, out var finalApprovalDiscordUserId))
			{
				ArgumentNullException.ThrowIfNull(finalApprovalDiscordUserId);
				_ = authorizationTotpStore.TryGet(finalApprovalDiscordUserId, finalApprovalFlowId, out var totpCode);
				return await ConfirmAuthorizationAsync(finalApprovalFlowId, finalApprovalDiscordUserId, totpCode, cancellationToken);
			}

			if (customId is not null && customId.StartsWith("auth_request_cancel:", StringComparison.Ordinal)
				&& Guid.TryParse(customId["auth_request_cancel:".Length..], out Guid cancelledFlowId))
			{
				return UpdateMessage("🛡️ Запит на авторизацію очікує Вашого рішення.", AuthAuthorizationRequestComponents(cancelledFlowId));
			}

			if (customId is not null && customId.StartsWith("auth_request_totp_retry:", StringComparison.Ordinal)
				&& Guid.TryParse(customId["auth_request_totp_retry:".Length..], out Guid retryTotpFlowId))
			{
				return AuthTotpModal(retryTotpFlowId);
			}

			if (customId is not null && customId.StartsWith("auth_request_reject:", StringComparison.Ordinal)
				&& Guid.TryParse(customId["auth_request_reject:".Length..], out Guid rejectionFlowId)
				&& TryGetDiscordUserId(root, out var rejectionDiscordUserId))
			{
				ArgumentNullException.ThrowIfNull(rejectionDiscordUserId);
				try
				{
					await authorizationRequestWorkflow.RejectForProviderAsync(new AuthFlowId(rejectionFlowId), Provider.Discord, rejectionDiscordUserId, cancellationToken);
					return UpdateMessage("❌ Запит на авторизацію відхилено.", Array.Empty<object>());
				}
				catch (DomainException)
				{
					return UpdateMessage("ℹ️ Запит уже неактуальний або його вже оброблено.", Array.Empty<object>());
				}
			}

			if (customId is not null && customId.StartsWith("auth_request_totp:", StringComparison.Ordinal)
				&& Guid.TryParse(customId["auth_request_totp:".Length..], out Guid totpFlowId)
				&& TryGetDiscordUserId(root, out var authTotpDiscordUserId))
			{
				ArgumentNullException.ThrowIfNull(authTotpDiscordUserId);
				var code = TryGetModalValue(root, "totp_code");
				try
				{
					await authorizationRequestWorkflow.ValidateTotpAsync(
						new AuthFlowId(totpFlowId), Provider.Discord, authTotpDiscordUserId, code ?? string.Empty, cancellationToken);
					authorizationTotpStore.Set(authTotpDiscordUserId, totpFlowId, code ?? string.Empty);
					return UpdateMessage("⚠️ Код перевірено. Ви впевнені, що хочете підтвердити авторизацію?", AuthAuthorizationConfirmationComponents(totpFlowId));
				}
				catch (TotpCodeInvalidException)
				{
					return UpdateMessage(
						"❌ Код із застосунку-автентифікатора недійсний. Спробуйте ще раз.",
						AuthTotpRetryComponents(totpFlowId));
				}
				catch (DomainException)
				{
					return UpdateMessage("ℹ️ Запит уже неактуальний або його вже оброблено.", Array.Empty<object>());
				}
			}

			return InteractionMessage("Дію отримано.");
		}
	}

	private async Task<bool> VerifySignatureAsync(CancellationToken cancellationToken)
	{
		Request.EnableBuffering();
		if (!options.IsInteractionsConfigured)
		{
			logger.LogError("Discord interaction відхилено: DISCORD_PUBLIC_KEY не налаштований.");
			return false;
		}
		if (!Request.Headers.TryGetValue("X-Signature-Ed25519", out StringValues signatureHeader))
		{
			logger.LogWarning("Discord interaction відхилено: відсутній X-Signature-Ed25519.");
			return false;
		}
		if (!Request.Headers.TryGetValue("X-Signature-Timestamp", out StringValues timestampHeader))
		{
			logger.LogWarning("Discord interaction відхилено: відсутній X-Signature-Timestamp.");
			return false;
		}
		if (!ConvertHex(signatureHeader.ToString(), out var signature)
			|| !ConvertHex(options.PublicKey!, out var publicKey))
		{
			logger.LogWarning("Discord interaction відхилено: підпис або публічний ключ має некоректний hex-формат.");
			return false;
		}
		if (!long.TryParse(timestampHeader.ToString(), out var timestamp)
			|| Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - timestamp) > 300)
		{
			logger.LogWarning("Discord interaction відхилено: timestamp некоректний або старший за 5 хвилин.");
			return false;
		}

		using StreamReader reader = new(Request.Body, Encoding.UTF8, leaveOpen: true);
		var body = await reader.ReadToEndAsync(cancellationToken);
		Request.Body.Position = 0;
		var signed = Encoding.UTF8.GetBytes(timestampHeader.ToString() + body);
		try
		{
			PublicKey key = PublicKey.Import(SignatureAlgorithm.Ed25519, publicKey, KeyBlobFormat.RawPublicKey);
			var isValid = SignatureAlgorithm.Ed25519.Verify(key, signed, signature);
			if (!isValid)
			{
				logger.LogWarning("Discord interaction відхилено: Ed25519-підпис недійсний.");
			}
			return isValid;
		}
		catch (ArgumentException exception)
		{
			logger.LogWarning(exception, "Discord interaction відхилено: неможливо перевірити Ed25519-підпис.");
			return false;
		}
	}

	private static bool ConvertHex(string value, out byte[] result)
	{
		try
		{
			result = Convert.FromHexString(value.Trim());
			return true;
		}
		catch (FormatException)
		{
			result = [];
			return false;
		}
	}

	private static bool TryGetDiscordUserId(JsonElement root, out string? userId)
	{
		userId = null;
		if (root.TryGetProperty("member", out JsonElement member)
			&& member.TryGetProperty("user", out JsonElement memberUser)
			&& memberUser.TryGetProperty("id", out JsonElement memberId))
		{
			userId = memberId.GetString();
		}
		else if (root.TryGetProperty("user", out JsonElement user)
			&& user.TryGetProperty("id", out JsonElement userIdElement))
		{
			userId = userIdElement.GetString();
		}

		return !string.IsNullOrWhiteSpace(userId);
	}

	private static JsonResult InteractionMessage(string content)
	{
		return new(new
		{
			type = 4,
			data = new { content, flags = 64 }
		});
	}

	private static JsonResult InteractionResponse(string content, object components)
	{
		return new(new
		{
			type = 4,
			data = new { content, components }
		});
	}

	private static JsonResult UpdateMessage(string? content, object components)
	{
		return new(new
		{
			type = 7,
			data = new { content, components }
		});
	}

	private static JsonResult UpdateCompletedMessage(string content)
	{
		return new(new
		{
			type = 7,
			data = new
			{
				content,
				// Embed повідомлення має залишатися видимим; прибираємо лише кнопки.
				components = Array.Empty<object>()
			}
		});
	}

	private static object[] ConfirmationComponents(Guid sessionId)
	{
		return
		[
			new
			{
				type = 1,
				components = new object[]
				{
					new { type = 2, style = 4, label = "✅ Так, завершити", custom_id = $"session_logout_confirm:{sessionId:D}" },
					new { type = 2, style = 2, label = "↩️ Скасувати", custom_id = $"session_logout_cancel:{sessionId:D}" }
				}
			}
		];
	}

	private static object[] SessionLogoutComponents(Guid sessionId)
	{
		return
		[
			new
		{
				type = 1,
				components = new object[]
				{
					new { type = 2, style = 4, label = "🚪 Завершити сесію", custom_id = $"session_logout_request:{sessionId:D}" }
				}
			}
		];
	}

	private static object[] AuthAuthorizationConfirmationComponents(Guid flowId)
	{
		return
		[
			new { type = 1, components = new object[]
			{
				new { type = 2, style = 3, label = "✅ Підтвердити", custom_id = $"auth_request_approve:{flowId:D}" },
				new { type = 2, style = 2, label = "↩️ Скасувати", custom_id = $"auth_request_cancel:{flowId:D}" }
			} }
		];
	}

	private static object[] AuthAuthorizationRequestComponents(Guid flowId)
	{
		return
		[
			new { type = 1, components = new object[]
			{
				new { type = 2, style = 3, label = "✅ Підтвердити", custom_id = $"auth_request_confirm:{flowId:D}" },
				new { type = 2, style = 4, label = "❌ Відхилити", custom_id = $"auth_request_reject:{flowId:D}" }
			} }
		];
	}

	private static object[] AuthTotpRetryComponents(Guid flowId)
	{
		return
		[
			new { type = 1, components = new object[]
			{
				new { type = 2, style = 1, label = "🔁 Ввести код ще раз", custom_id = $"auth_request_totp_retry:{flowId:D}" },
				new { type = 2, style = 4, label = "❌ Відхилити", custom_id = $"auth_request_reject:{flowId:D}" }
			} }
		];
	}

	private static object[] AllSessionsConfirmationComponents()
	{
		return
		[
			new
			{
				type = 1,
				components = new object[]
				{
					new { type = 2, style = 4, label = "✅ Так, завершити всі", custom_id = "sessions_logout_all_confirm" },
					new { type = 2, style = 2, label = "↩️ Скасувати", custom_id = "sessions_logout_all_cancel" }
				}
			}
		];
	}

	private static JsonResult AuthTotpModal(Guid flowId)
	{
		return new(new
		{
			type = 9,
			data = new
			{
				custom_id = $"auth_request_totp:{flowId:D}",
				title = "Підтвердження авторизації",
				components = new[] { new { type = 1, components = new[] { new { type = 4, custom_id = "totp_code", label = "Код із застосунку-автентифікатора", style = 1, required = true, min_length = 6, max_length = 6 } } } }
			}
		});
	}

	private async Task<IActionResult> ConfirmAuthorizationAsync(Guid flowId, string providerId, string? totpCode, CancellationToken cancellationToken)
	{
		try
		{
			TelegramUserAuthorizationRequestResult result = await authorizationRequestWorkflow.ConfirmForProviderAsync(
				new AuthFlowId(flowId), Provider.Discord, providerId, totpCode, cancellationToken);
			authorizationTotpStore.Remove(providerId, flowId);
			return UpdateMessage(
				result.IsConfirmed ? "✅ Авторизацію підтверджено." : "ℹ️ Запит потребує додаткових дій.",
				Array.Empty<object>());
		}
		catch (DomainException)
		{
			return UpdateMessage("ℹ️ Запит уже неактуальний або його вже оброблено.", Array.Empty<object>());
		}
	}

	private static string? TryGetModalValue(JsonElement root, string customId)
	{
		if (!root.TryGetProperty("data", out JsonElement data)
			|| !data.TryGetProperty("components", out JsonElement rows))
		{
			return null;
		}
		foreach (JsonElement row in rows.EnumerateArray())
		{
			if (!row.TryGetProperty("components", out JsonElement components))
			{
				continue;
			}

			foreach (JsonElement component in components.EnumerateArray())
			{
				if (component.TryGetProperty("custom_id", out JsonElement id) && id.GetString() == customId)
				{
					return component.TryGetProperty("value", out JsonElement value) ? value.GetString() : null;
				}
			}
		}
		return null;
	}

}
