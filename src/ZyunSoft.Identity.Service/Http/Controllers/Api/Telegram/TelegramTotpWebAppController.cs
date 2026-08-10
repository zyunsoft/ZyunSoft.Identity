using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;

using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.Http.Telegram;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Telegram;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.Telegram;

/// <summary>Web App Telegram для приватного введення та підтвердження TOTP.</summary>
[ApiController]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[Route("api/telegram/auth/totp")]
public sealed class TelegramTotpWebAppController(
	TelegramBotOptions options,
	TelegramAuthorizationReplyStore authorizationReplyStore,
	TelegramUserAuthorizationRequestWorkflow authorizationRequestWorkflow,
	TelegramBotClient telegramBotClient,
	ILogger<TelegramTotpWebAppController> logger) : ControllerBase
{
	/// <summary>Перевіряє код та завершує підтвердження авторизації.</summary>
	[HttpPost]
	public async Task<IActionResult> PostAsync([FromBody] TelegramTotpWebAppRequest request, CancellationToken cancellationToken)
	{
		if (!options.IsConfigured)
		{
			return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Telegram-бот не налаштований." });
		}

		if (request.FlowId == Guid.Empty || string.IsNullOrWhiteSpace(request.InitData))
		{
			return BadRequest(new { message = "Не вдалося підтвердити Telegram-користувача." });
		}

		if (!TryGetTelegramUserId(request.InitData, out var telegramUserId))
		{
			return Unauthorized(new { message = "Відкрийте цю форму з Telegram-бота." });
		}

		if (!authorizationReplyStore.TryGetByFlowAndTelegramUser(request.FlowId, telegramUserId, out TelegramPendingAuthorization pending))
		{
			return BadRequest(new { message = "Запит уже неактуальний або його вже оброблено." });
		}

		if (string.Equals(request.Action, "cancel", StringComparison.Ordinal))
		{
			try
			{
				authorizationReplyStore.Remove(pending.ChatId, request.FlowId);
				await telegramBotClient.EditAuthorizationChoicesAsync(
					pending.ChatId,
					pending.OriginalMessageId,
					request.FlowId,
					pending.OriginalText,
					cancellationToken);
				return Ok(new { message = "Дію скасовано.", state = "cancelled" });
			}
			catch (Exception exception)
			{
				logger.LogError(exception, "Не вдалося скасувати Telegram TOTP для auth flow {FlowId}.", request.FlowId);
				return StatusCode(StatusCodes.Status500InternalServerError,
					new { message = "Не вдалося скасувати запит на сервері. Спробуйте ще раз." });
			}
		}

		if (string.Equals(request.Action, "validate", StringComparison.Ordinal))
		{
			if (string.IsNullOrWhiteSpace(request.Code))
			{
				return BadRequest(new { message = "Введіть шестизначний код." });
			}

			try
			{
				await authorizationRequestWorkflow.ValidateTotpAsync(
					new AuthFlowId(request.FlowId), Provider.Telegram,
					telegramUserId.ToString(System.Globalization.CultureInfo.InvariantCulture),
					request.Code.Trim(), cancellationToken);
				_ = authorizationReplyStore.TrySetCode(pending.ChatId, request.FlowId, telegramUserId, request.Code.Trim());
				await telegramBotClient.EditAuthorizationConfirmationAsync(
					pending.ChatId,
					pending.OriginalMessageId,
					request.FlowId,
					pending.OriginalText,
					cancellationToken);
				return Ok(new { message = "Код перевірено. Підтвердьте авторизацію в повідомленні Telegram.", state = "confirmation", close = true });
			}
			catch (TotpCodeInvalidException)
			{
				return BadRequest(new { message = "Код із застосунку-автентифікатора недійсний. Спробуйте ще раз." });
			}
			catch (TotpNotEnabledException)
			{
				// 2FA могли вимкнути в іншому вікні між відкриттям Web App і вводом коду.
				await telegramBotClient.EditAuthorizationConfirmationAsync(
					pending.ChatId,
					pending.OriginalMessageId,
					request.FlowId,
					pending.OriginalText,
					cancellationToken);
				return Ok(new { message = "Двоетапну перевірку вимкнено. Підтвердьте авторизацію в повідомленні Telegram.", state = "confirmation", close = true });
			}
			catch (DomainException)
			{
				return await CloseWithTelegramMessageAsync(
					pending,
					"ℹ️ Запит уже неактуальний або його вже оброблено.",
					cancellationToken);
			}
			catch (Exception exception)
			{
				logger.LogError(exception, "Не вдалося перевірити Telegram TOTP для auth flow {FlowId}.", request.FlowId);
				return await CloseWithTelegramMessageAsync(
					pending,
					"⚠️ Не вдалося обробити запит. Спробуйте відкрити його ще раз.",
					cancellationToken);
			}
		}

		if (!string.Equals(request.Action, "confirm", StringComparison.Ordinal))
		{
			return BadRequest(new { message = "Спочатку перевірте код." });
		}

		try
		{
			// Не вимагайте старий код, якщо 2FA вимкнули після відкриття форми.
			TelegramUserAuthorizationRequestPreview preview = await authorizationRequestWorkflow.PreviewAsync(
				new AuthFlowId(request.FlowId),
				telegramUserId.ToString(System.Globalization.CultureInfo.InvariantCulture),
				cancellationToken);
			TelegramUserAuthorizationRequestResult result = await authorizationRequestWorkflow.ConfirmAsync(
				new AuthFlowId(request.FlowId),
				telegramUserId.ToString(System.Globalization.CultureInfo.InvariantCulture),
				preview.RequiresTotp ? pending.TotpCode : null,
				cancellationToken);
			authorizationReplyStore.Remove(pending.ChatId, request.FlowId);
			await CompleteMessageAsync(pending, result, cancellationToken);
			return Ok(new { message = "Авторизацію підтверджено.", state = "completed" });
		}
		catch (DomainException)
		{
			return await CloseWithTelegramMessageAsync(
				pending,
				"ℹ️ Запит уже неактуальний або його вже оброблено.",
				cancellationToken);
		}
		catch (Exception exception)
		{
			logger.LogError(exception, "Не вдалося обробити Telegram TOTP для auth flow {FlowId}.", request.FlowId);
			return await CloseWithTelegramMessageAsync(
				pending,
				"⚠️ Не вдалося обробити запит. Спробуйте відкрити його ще раз.",
				cancellationToken);
		}
	}

	private async Task<IActionResult> CloseWithTelegramMessageAsync(
		TelegramPendingAuthorization pending,
		string message,
		CancellationToken cancellationToken)
	{
		authorizationReplyStore.Remove(pending.ChatId, pending.FlowId);
		try
		{
			await telegramBotClient.EditAuthorizationFinalStateAsync(
				pending.ChatId,
				pending.OriginalMessageId,
				message,
				pending.OriginalText,
				cancellationToken: cancellationToken);
		}
		catch (Exception exception)
		{
			logger.LogWarning(exception, "Не вдалося оновити Telegram-повідомлення для auth flow {FlowId}.", pending.FlowId);
		}

		return Ok(new { message, state = "closed", close = true });
	}

	private async Task CompleteMessageAsync(TelegramPendingAuthorization pending, TelegramUserAuthorizationRequestResult result, CancellationToken cancellationToken)
	{
		if (!result.IsConfirmed || result.MissingProviders.Count > 0)
		{
			await telegramBotClient.EditAuthorizationRequestAsync(
				pending.ChatId, pending.OriginalMessageId,
				$"⚠️ Потрібні додаткові способи входу.\n\nПідключіть: {string.Join(", ", result.MissingProviders)}.",
				options.GetAuthFlowUri(result.Flow.Id.Value, result.Flow.Secret.Value),
				originalText: pending.OriginalText,
				cancellationToken: cancellationToken);
			return;
		}

		if (result.RequiresBrowserCompletion)
		{
			await telegramBotClient.EditAuthorizationRequestAsync(
				pending.ChatId, pending.OriginalMessageId,
				"✅ Запит підтверджено.\n\nПродовжіть авторизацію у браузері.",
				options.GetAuthFlowUri(result.Flow.Id.Value, result.Flow.Secret.Value),
				originalText: pending.OriginalText,
				cancellationToken: cancellationToken);
			return;
		}

		await telegramBotClient.EditAuthorizationRequestAsync(
			pending.ChatId, pending.OriginalMessageId, "✅ Авторизацію підтверджено.",
			originalText: pending.OriginalText, cancellationToken: cancellationToken);
	}

	private bool TryGetTelegramUserId(string initData, out long userId)
	{
		userId = default;
		Dictionary<string, StringValues> values = QueryHelpers.ParseQuery(initData);
		if (!values.TryGetValue("hash", out StringValues hashValue)
			|| string.IsNullOrWhiteSpace(hashValue)
			|| !values.TryGetValue("user", out StringValues userValue)
			|| !values.TryGetValue("auth_date", out StringValues authDateValue)
			|| !long.TryParse(authDateValue, out var authDate)
			|| Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - authDate) > 600)
		{
			return false;
		}

		var dataCheckString = string.Join('\n', values
			.Where(pair => !string.Equals(pair.Key, "hash", StringComparison.Ordinal))
			.OrderBy(pair => pair.Key, StringComparer.Ordinal)
			.Select(pair => $"{pair.Key}={pair.Value}"));
		var secretKey = HMACSHA256.HashData(Encoding.UTF8.GetBytes("WebAppData"), Encoding.UTF8.GetBytes(options.Token!));
		var expectedHash = HMACSHA256.HashData(secretKey, Encoding.UTF8.GetBytes(dataCheckString));
		byte[] providedHash;
		try
		{
			providedHash = Convert.FromHexString(hashValue!);
		}
		catch (FormatException)
		{
			return false;
		}
		if (!CryptographicOperations.FixedTimeEquals(expectedHash, providedHash))
		{
			return false;
		}

		try
		{
			using JsonDocument user = JsonDocument.Parse(userValue!);
			return user.RootElement.TryGetProperty("id", out JsonElement id)
				&& id.TryGetInt64(out userId);
		}
		catch (JsonException)
		{
			return false;
		}
	}

}

/// <summary>Дані дії Web App Telegram.</summary>
/// <param name="FlowId">Ідентифікатор auth flow.</param>
/// <param name="InitData">Підписані Telegram init data.</param>
/// <param name="Action">Дія: validate або confirm.</param>
/// <param name="Code">Код TOTP.</param>
public sealed record TelegramTotpWebAppRequest(Guid FlowId, string? InitData, string? Action, string? Code);
