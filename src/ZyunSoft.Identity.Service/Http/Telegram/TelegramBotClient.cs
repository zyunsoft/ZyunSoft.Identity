using System.Net;
using System.Text;
using System.Text.Json;

using ZyunSoft.Identity.Service.Features.User.Notifications;
using ZyunSoft.Identity.Service.Features.User.Notifications.Payloads;
using ZyunSoft.Identity.Service.Platform.Time;
using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Http.Telegram;

/// <summary>Мінімальний клієнт Telegram Bot API.</summary>
public sealed class TelegramBotClient(
	IHttpClientFactory httpClientFactory,
	TelegramBotOptions options,
	ILogger<TelegramBotClient> logger)
{
	private const string HttpClientName = "TelegramBot";
	private const string MarkdownV2ParseMode = "MarkdownV2";
	private static readonly string[] AllowedUpdates = ["message", "callback_query"];

	/// <summary>Налаштовує webhook для поточного бота.</summary>
	public async Task SetWebhookAsync(CancellationToken cancellationToken = default)
	{
		if (!options.IsConfigured)
		{
			return;
		}

		await SendAsync(
			"setWebhook",
			new
			{
				url = options.GetWebhookUri().AbsoluteUri,
				secret_token = options.GetWebhookSecret(),
				allowed_updates = AllowedUpdates
			},
			cancellationToken);
		await SendAsync(
			"setChatMenuButton",
			new
			{
				menu_button = new
				{
					type = "default"
				}
			},
			cancellationToken);
	}

	/// <summary>Надсилає коротке пояснення після команди старту.</summary>
	public async Task SendWelcomeMessageAsync(long chatId, CancellationToken cancellationToken = default)
	{
		if (!options.IsConfigured)
		{
			return;
		}

		await SendAsync(
			"sendMessage",
			new
			{
				chat_id = chatId,
				parse_mode = MarkdownV2ParseMode,
				text = """
					👋 *Ласкаво просимо до Zyun ID*

					Тут ви отримуватимете:

					• 🔐 запити на авторизацію
					• 🟢 сповіщення про нові входи
					• ✨ повідомлення про зміни способів входу

					Натисніть кнопку нижче, щоб швидко керувати активними сесіями\.
					""",
				reply_markup = new
				{
					keyboard = new[]
					{
						new[]
						{
							new { text = "🚪 Завершити всі сесії" }
						}
					},
					resize_keyboard = true
				}
			},
			cancellationToken);
	}

	/// <summary>Надсилає підтвердження завершення всіх сесій.</summary>
	public Task SendAllSessionsLogoutConfirmationAsync(
		long chatId,
		int sessionCount,
		CancellationToken cancellationToken = default)
	{
		return SendAsync(
			"sendMessage",
			new
			{
				chat_id = chatId,
				parse_mode = MarkdownV2ParseMode,
				text = $"""
					🧹 *Ви впевнені, що хочете завершити всі активні сесії\?*

					Зараз у вас є *{sessionCount}* активних сесій\.
					""",
				reply_markup = new
				{
					inline_keyboard = new[]
					{
						new[]
						{
							new { text = "✅ Так, завершити всі", callback_data = "sessions_logout_all_confirm" },
							new { text = "❌ Скасувати", callback_data = "sessions_logout_all_cancel" }
						}
					}
				}
			},
			cancellationToken);
	}

	/// <summary>Надсилає повідомлення, якщо активних сесій не знайдено.</summary>
	public Task SendNoActiveSessionsMessageAsync(long chatId, CancellationToken cancellationToken = default)
	{
		return SendAsync(
			"sendMessage",
			new
			{
				chat_id = chatId,
				parse_mode = MarkdownV2ParseMode,
				text = "ℹ️ *Активних сесій не знайдено\\.*"
			},
			cancellationToken);
	}

	/// <summary>Замінює кнопку завершення всіх сесій кнопками підтвердження.</summary>
	public Task EditAllSessionsLogoutConfirmationAsync(
		long chatId,
		long messageId,
		int sessionCount,
		CancellationToken cancellationToken = default)
	{
		return SendInteractionUpdateAsync(
			"editMessageText",
			new
			{
				chat_id = chatId,
				message_id = messageId,
				parse_mode = MarkdownV2ParseMode,
				text = $"""
					🧹 *Ви впевнені, що хочете завершити всі активні сесії\?*

					Зараз у вас є *{sessionCount}* активних сесій\.
					""",
				reply_markup = new
				{
					inline_keyboard = new[]
					{
						new[]
						{
							new { text = "✅ Так, завершити всі", callback_data = "sessions_logout_all_confirm" },
							new { text = "❌ Скасувати", callback_data = "sessions_logout_all_cancel" }
						}
					}
				}
			},
			cancellationToken);
	}

	/// <summary>Повертає кнопку завершення всіх сесій після скасування.</summary>
	public Task EditAllSessionsLogoutCancellationAsync(
		long chatId,
		long messageId,
		CancellationToken cancellationToken = default)
	{
		return SendInteractionUpdateAsync(
			"editMessageReplyMarkup",
			new
			{
				chat_id = chatId,
				message_id = messageId,
				reply_markup = new
				{
					inline_keyboard = new[]
					{
						new[]
						{
							new { text = "🚪 Завершити всі сесії", callback_data = "sessions_logout_all_request" }
						}
					}
				}
			},
			cancellationToken);
	}

	/// <summary>Оновлює повідомлення після завершення всіх сесій.</summary>
	public async Task MarkAllSessionsInactiveAsync(
		long chatId,
		long messageId,
		int sessionCount,
		string? originalText = null,
		CancellationToken cancellationToken = default)
	{
		var status = sessionCount == 0
			? "ℹ️ Активних сесій не знайдено."
				: $"""
					✅ Усі активні сесії завершено!

					Завершено сесій: {sessionCount}.
					""";
		var text = AppendStatus(originalText, status);
		await EditCompletedMessageAsync(chatId, messageId, text, status, cancellationToken);
	}

	/// <summary>Позначає повідомлення про сесію завершеним, не видаляючи його.</summary>
	public async Task MarkSessionCompletedAsync(
		long chatId,
		long messageId,
		Guid sessionId,
		string? originalText = null,
		CancellationToken cancellationToken = default)
	{
		var status = "✅ Сесію завершено.";
		var text = AppendStatus(originalText, status);
		await EditCompletedMessageAsync(chatId, messageId, text, status, cancellationToken);
	}

	private static string AppendStatus(string? originalText, string status)
	{
		return string.IsNullOrWhiteSpace(originalText) ? status : $"{originalText}\n\n{status}";
	}

	private async Task EditCompletedMessageAsync(
		long chatId,
		long messageId,
		string text,
		string fallbackStatus,
		CancellationToken cancellationToken)
	{
		Dictionary<string, object?> body = new Dictionary<string, object?>
		{
			["chat_id"] = chatId,
			["message_id"] = messageId,
			["text"] = text,
			["reply_markup"] = new { inline_keyboard = Array.Empty<object[]>() }
		};

		try
		{
			// Редагуємо plain text і передаємо порожню клавіатуру: це одночасно
			// показує фінальний стан та прибирає всі неактуальні кнопки.
			await SendAsync("editMessageText", body, cancellationToken);
		}
		catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.BadRequest)
		{
			logger.LogWarning(exception, "Не вдалося відредагувати завершене Telegram-повідомлення.");

			// Якщо Telegram уже не дозволяє редагувати текст (застарілий callback,
			// видалене повідомлення тощо), окремо прибираємо клавіатуру і показуємо
			// статус новим повідомленням. Стан сесії при цьому вже збережений.
			try
			{
				await SendAsync(
					"editMessageReplyMarkup",
					new
					{
						chat_id = chatId,
						message_id = messageId,
						reply_markup = new { inline_keyboard = Array.Empty<object[]>() }
					},
					cancellationToken);
			}
			catch (HttpRequestException markupException) when (markupException.StatusCode == HttpStatusCode.BadRequest)
			{
				logger.LogWarning(markupException, "Не вдалося прибрати кнопки Telegram-повідомлення.");
			}

			try
			{
				await SendAsync("sendMessage", new { chat_id = chatId, text = fallbackStatus }, cancellationToken);
			}
			catch (HttpRequestException statusException) when (statusException.StatusCode == HttpStatusCode.BadRequest)
			{
				logger.LogWarning(statusException, "Не вдалося надіслати фінальний статус Telegram-сесії.");
			}
		}
	}

	/// <summary>Надсилає сповіщення про створення нової сесії.</summary>
	public async Task SendSessionCreatedNotificationAsync(
		long chatId,
		SessionCreatedNotificationPayload payload,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(payload);
		if (!options.IsConfigured)
		{
			return;
		}

		var text = $"""
			🟢 Новий вхід у ваш обліковий запис

			ID сесії: {payload.SessionId:D}
			Проєкт: {payload.ProjectName}
			Спосіб входу: {GetProviderDisplayName(payload.Provider)}
			IP: {payload.IpAddress}
			Час: {KyivTime.Format(payload.CreatedAt, "dd.MM.yyyy HH:mm")}

				Якщо це були не ви, завершіть сесію нижче.
			""";
		await SendAsync(
			"sendMessage",
			new
			{
				chat_id = chatId,
				text,
				reply_markup = new
				{
					inline_keyboard = new[]
					{
						new[]
						{
							new
							{
								text = "🚪 Завершити сесію",
								callback_data = $"session_logout_request:{payload.SessionId:D}"
							}
						}
					}
				}
			},
			cancellationToken);
	}

	/// <summary>Надсилає адресний запит на авторизацію до Telegram-чату.</summary>
	public async Task<long?> SendAuthorizationRequestNotificationAsync(
		long chatId,
		AuthorizationRequestReceivedNotificationPayload payload,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(payload);
		if (!options.IsConfigured)
		{
			return null;
		}

		List<string> lines =
		[
			"🔐 Новий запит на авторизацію",
			string.Empty,
			$"ID запиту: {payload.FlowId:D}",
			$"Проєкт: {payload.ProjectName}"
		];
		if (!string.IsNullOrWhiteSpace(payload.ProjectDescription))
		{
			lines.Add($"Опис: {payload.ProjectDescription}");
		}
		lines.Add($"IP: {payload.IpAddress}");
		lines.Add($"Час: {KyivTime.Format(payload.CreatedAt, "dd.MM.yyyy HH:mm")}");
		lines.Add(string.Empty);
		lines.Add("Підтвердьте або відхиліть запит нижче.");
		var text = string.Join('\n', lines);

		return await SendMessageAndGetIdAsync(
			"sendMessage",
			new
			{
				chat_id = chatId,
				text,
				reply_markup = new
				{
					inline_keyboard = new[]
					{
						new[]
						{
							new { text = "✅ Підтвердити", callback_data = $"auth_request_confirm:{payload.FlowId:D}" },
							new { text = "❌ Відхилити", callback_data = $"auth_request_reject:{payload.FlowId:D}" }
						}
					}
				}
			},
			cancellationToken);
	}

	/// <summary>Замінює початкове повідомлення кнопкою відкриття форми TOTP.</summary>
	public async Task<long?> SendAuthorizationTotpPromptAsync(
		long chatId,
		long originalMessageId,
		Guid flowId,
		string? originalText,
		CancellationToken cancellationToken = default)
	{
		var text = string.IsNullOrWhiteSpace(originalText)
			? "🔐 Відкрийте форму нижче та введіть код із застосунку-автентифікатора."
			: $"{RemoveAuthorizationInstruction(originalText)}\n\n🔐 Відкрийте форму нижче та введіть код із застосунку-автентифікатора.";
		await SendInteractionUpdateAsync(
			"editMessageText",
			new
			{
				chat_id = chatId,
				message_id = originalMessageId,
				text = ToPlainTelegramText(text),
				reply_markup = new
				{
					inline_keyboard = new[]
					{
						new object[]
						{
							new { text = "🔐 Ввести код 2FA", web_app = new { url = options.GetTotpWebAppUri(flowId).AbsoluteUri } },
							new { text = "↩️ Скасувати", callback_data = $"auth_request_cancel:{flowId:D}" }
						}
					}
				}
			},
			cancellationToken);
		return originalMessageId;
	}

	/// <summary>Повідомляє про помилковий код, не завершуючи запит і не прибираючи можливість повторити спробу.</summary>
	public Task SendAuthorizationTotpErrorAsync(
		long chatId,
		long promptMessageId,
		CancellationToken cancellationToken = default)
	{
		return SendAsync(
			"sendMessage",
			new
			{
				chat_id = chatId,
				reply_to_message_id = promptMessageId,
				text = "❌ Код недійсний. Спробуйте ще раз."
			},
			cancellationToken);
	}

	/// <summary>Редагує повідомлення адресного запиту.</summary>
	public Task EditAuthorizationRequestAsync(
		long chatId,
		long messageId,
		string text,
		Uri? continueUri = null,
		string? originalText = null,
		CancellationToken cancellationToken = default)
	{
		text = string.IsNullOrWhiteSpace(originalText)
			? text
			: $"{RemoveAuthorizationInstruction(originalText)}\n\n{text}";
		object[][] keyboard = continueUri is null
			? []
			: [[new { text = "↗️ Продовжити на сайті", url = continueUri.AbsoluteUri }]];
		return SendInteractionUpdateAsync(
			"editMessageText",
			new
			{
				chat_id = chatId,
				message_id = messageId,
				text = ToPlainTelegramText(text),
				reply_markup = new { inline_keyboard = keyboard }
			},
			cancellationToken);
	}

	/// <summary>Встановлює фінальний стан запиту без MarkdownV2 та неактуальних кнопок.</summary>
	public Task EditAuthorizationFinalStateAsync(
		long chatId,
		long messageId,
		string text,
		string? originalText = null,
		Uri? continueUri = null,
		CancellationToken cancellationToken = default)
	{
		object[][] keyboard = continueUri is null
			? []
			: [[new { text = "↗️ Продовжити на сайті", url = continueUri.AbsoluteUri }]];
		return SendInteractionUpdateAsync(
			"editMessageText",
			new Dictionary<string, object?>
			{
				["chat_id"] = chatId,
				["message_id"] = messageId,
				["text"] = string.IsNullOrWhiteSpace(originalText)
					? text
					: $"{RemoveAuthorizationInstruction(originalText)}\n\n{text}",
				["reply_markup"] = new { inline_keyboard = keyboard }
			},
			cancellationToken);
	}

	/// <summary>Повертає початкові кнопки запиту після скасування додаткового підтвердження.</summary>
	public Task EditAuthorizationChoicesAsync(
		long chatId,
		long messageId,
		Guid flowId,
		string? originalText = null,
		CancellationToken cancellationToken = default)
	{
		return SendInteractionUpdateAsync(
			"editMessageText",
			new
			{
				chat_id = chatId,
				message_id = messageId,
				text = ToPlainTelegramText(
					$"{RemoveAuthorizationInstruction(originalText ?? "🔐 Новий запит на авторизацію")}\n\nПідтвердьте або відхиліть запит нижче."),
				reply_markup = new
				{
					inline_keyboard = new[]
					{
						new object[]
						{
							new { text = "✅ Підтвердити", callback_data = $"auth_request_confirm:{flowId:D}" },
							new { text = "❌ Відхилити", callback_data = $"auth_request_reject:{flowId:D}" }
						}
					}
				}
			},
			cancellationToken);
	}

	private static string RemoveAuthorizationInstruction(string text)
	{
		return string.Join(
			'\n',
			text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Where(line =>
				!line.Contains("Підтвердьте або відхиліть запит нижче", StringComparison.OrdinalIgnoreCase)
				&& !line.Contains("Очікується код із застосунку", StringComparison.OrdinalIgnoreCase)
				&& !line.Contains("Відкрийте форму нижче та введіть код із застосунку", StringComparison.OrdinalIgnoreCase)
				&& !line.Contains("Ви впевнені, що хочете підтвердити авторизацію", StringComparison.OrdinalIgnoreCase)
					&& !line.Contains("Після підтвердження проєкт зможе створити", StringComparison.OrdinalIgnoreCase)))
			.Trim();
	}

	private static string ToPlainTelegramText(string text)
	{
		return text.Replace("\\.", ".", StringComparison.Ordinal)
			.Replace("\\?", "?", StringComparison.Ordinal)
			.Replace("\\-", "-", StringComparison.Ordinal)
			.Replace("*", string.Empty, StringComparison.Ordinal)
			.Replace("`", string.Empty, StringComparison.Ordinal);
	}

	/// <summary>Показує додаткове підтвердження авторизації в повідомленні.</summary>
	public Task EditAuthorizationConfirmationAsync(
		long chatId,
		long messageId,
		Guid flowId,
		string? originalText = null,
		CancellationToken cancellationToken = default)
	{
		const string confirmationText = "⚠️ Ви впевнені, що хочете підтвердити авторизацію?\n\nПісля підтвердження проєкт зможе створити Вашу сесію.";
		var text = string.IsNullOrWhiteSpace(originalText)
			? confirmationText
			: $"{RemoveAuthorizationInstruction(originalText)}\n\n{confirmationText}";

		return SendInteractionUpdateAsync(
			"editMessageText",
			new
			{
				chat_id = chatId,
				message_id = messageId,
				text = ToPlainTelegramText(text),
				reply_markup = new
				{
					inline_keyboard = new[]
					{
						new object[]
						{
							new { text = "✅ Так, підтвердити", callback_data = $"auth_request_approve:{flowId:D}" },
							new { text = "↩️ Скасувати", callback_data = $"auth_request_cancel:{flowId:D}" }
						}
					}
				}
			},
			cancellationToken);
	}

	/// <summary>Показує, що бот очікує код 2FA, і вимикає повторне натискання кнопок.</summary>
	public Task EditAuthorizationTotpWaitingAsync(
		long chatId,
		long messageId,
		string? originalText = null,
		CancellationToken cancellationToken = default)
	{
		return EditAuthorizationRequestAsync(
			chatId,
			messageId,
			"🔐 *Очікується код із застосунку\\-автентифікатора*\\.",
			cancellationToken: cancellationToken,
			originalText: originalText);
	}

	/// <summary>Надсилає сповіщення про зміну способу входу.</summary>
	public async Task SendProviderChangedNotificationAsync(
		long chatId,
		ProviderChangedNotificationPayload payload,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(payload);
		if (!options.IsConfigured)
		{
			return;
		}

		(var action, var emoji) = payload.Type switch
		{
			UserNotificationType.ProviderLinked => ("прив’язано", "✅"),
			UserNotificationType.ProviderUnlinked => ("відв’язано", "⚠️"),
			UserNotificationType.SessionCreated => throw new NotImplementedException(),
			UserNotificationType.AuthorizationRequestReceived => throw new NotImplementedException(),
			_ => ("змінено", "ℹ️")
		};
		var text = $"""
			{emoji} *Спосіб входу {action}*

			*Провайдер:* {GetProviderDisplayName(payload.Provider)}
			*Час:* {EscapeMarkdownV2(KyivTime.Format(payload.OccurredAt, "dd.MM.yyyy HH:mm"))}
			""";
		await SendAsync("sendMessage", new { chat_id = chatId, parse_mode = MarkdownV2ParseMode, text }, cancellationToken);
	}

	/// <summary>Замінює кнопку завершення сесії кнопками підтвердження.</summary>
	public Task EditSessionLogoutConfirmationAsync(
		long chatId,
		long messageId,
		Guid sessionId,
		CancellationToken cancellationToken = default)
	{
		return SendInteractionUpdateAsync(
			"editMessageReplyMarkup",
			new
			{
				chat_id = chatId,
				message_id = messageId,
				reply_markup = new
				{
					inline_keyboard = new[]
					{
						new[]
						{
							new { text = "✅ Так, завершити", callback_data = $"session_logout_confirm:{sessionId:D}" },
							new { text = "❌ Скасувати", callback_data = $"session_logout_cancel:{sessionId:D}" }
						}
					}
				}
			},
			cancellationToken);
	}

	/// <summary>Повертає початкову кнопку завершення сесії.</summary>
	public Task EditSessionLogoutCancellationAsync(
		long chatId,
		long messageId,
		Guid sessionId,
		CancellationToken cancellationToken = default)
	{
		return SendInteractionUpdateAsync(
			"editMessageReplyMarkup",
			new
			{
				chat_id = chatId,
				message_id = messageId,
				reply_markup = new
				{
					inline_keyboard = new[]
					{
						new[]
						{
							new
							{
								text = "🚪 Завершити сесію",
								callback_data = $"session_logout_request:{sessionId:D}"
							}
						}
					}
				}
			},
			cancellationToken);
	}

	/// <summary>Завершує обробку натискання inline-кнопки.</summary>
	public Task AnswerCallbackQueryAsync(
		string callbackQueryId,
		string? text = null,
		CancellationToken cancellationToken = default)
	{
		return SendInteractionUpdateAsync("answerCallbackQuery", new { callback_query_id = callbackQueryId, text }, cancellationToken);
	}

	/// <summary>
	/// Виконує зміну повідомлення або завершує callback без падіння webhook для вже зміненого повідомлення.
	/// </summary>
	private async Task SendInteractionUpdateAsync(string method, object body, CancellationToken cancellationToken)
	{
		try
		{
			await SendAsync(method, body, cancellationToken);
		}
		catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.BadRequest)
		{
			// Telegram повертає 400, якщо повідомлення вже змінене, видалене або callback застарів.
			// Стан сесії на цей момент уже збережено, тому повторна доставка webhook не має завершуватися 500.
			logger.LogWarning(
				exception,
				"Telegram interaction update {Method} was rejected with HTTP 400; message update was ignored.",
				method);
		}
	}

	private async Task SendAsync(string method, object body, CancellationToken cancellationToken)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(options.Token);
		HttpClient client = httpClientFactory.CreateClient(HttpClientName);
		using HttpResponseMessage response = await client.PostAsJsonAsync(
			$"/bot{options.Token}/{method}",
			body,
			cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
			throw new HttpRequestException(
				$"Telegram API method '{method}' failed: {responseBody}",
				null,
				response.StatusCode);
		}
	}

	private async Task<long?> SendMessageAndGetIdAsync(string method, object body, CancellationToken cancellationToken)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(options.Token);
		HttpClient client = httpClientFactory.CreateClient(HttpClientName);
		using HttpResponseMessage response = await client.PostAsJsonAsync($"/bot{options.Token}/{method}", body, cancellationToken);
		_ = response.EnsureSuccessStatusCode();
		using JsonDocument document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
		return document.RootElement.TryGetProperty("result", out JsonElement result)
			&& result.TryGetProperty("message_id", out JsonElement messageId)
			? messageId.GetInt64()
			: null;
	}

	private static string GetProviderDisplayName(Provider provider)
	{
		return provider switch
		{
			Provider.Discord => "💬 Discord",
			Provider.Telegram => "✈️ Telegram",
			Provider.Google => "🟢 Google",
			Provider.None => throw new NotImplementedException(),
			_ => provider.ToString()
		};
	}

	private static string EscapeMarkdownV2(string? value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return string.Empty;
		}

		StringBuilder builder = new(value.Length + 16);
		foreach (var character in value)
		{
			switch (character)
			{
				case '\\':
				case '_':
				case '*':
				case '[':
				case ']':
				case '(':
				case ')':
				case '~':
				case '`':
				case '>':
				case '#':
				case '+':
				case '-':
				case '=':
				case '|':
				case '{':
				case '}':
				case '.':
				case '!':
					_ = builder.Append('\\');
					_ = builder.Append(character);
					break;
				default:
					_ = builder.Append(character);
					break;
			}
		}

		return builder.ToString();
	}

}
