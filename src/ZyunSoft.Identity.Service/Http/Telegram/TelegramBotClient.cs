using System.Net;

using ZyunSoft.Identity.Service.Features.User.Notifications;
using ZyunSoft.Identity.Service.Features.User.Notifications.Payloads;
using ZyunSoft.Identity.Service.Platform.Time;
using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Http.Telegram;

/// <summary>Мінімальний клієнт Telegram Bot API.</summary>
public sealed class TelegramBotClient(
	IHttpClientFactory httpClientFactory,
	TelegramBotOptions options)
{
	private const string HttpClientName = "TelegramBot";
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
					type = "web_app",
					text = "Сканувати QR",
					web_app = new { url = options.GetWebAppUri().AbsoluteUri }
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
				text = "Відкрийте «Сканувати QR» у меню біля поля введення, щоб підтвердити вхід.",
				reply_markup = new
				{
					keyboard = new[]
					{
						new[]
						{
							new { text = "Завершити всі сесії" }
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
				text = $"Завершити всі активні сесії ({sessionCount})?",
				reply_markup = new
				{
					inline_keyboard = new[]
					{
						new[]
						{
							new { text = "Так, завершити всі", callback_data = "sessions_logout_all_confirm" },
							new { text = "Скасувати", callback_data = "sessions_logout_all_cancel" }
						}
					}
				}
			},
			cancellationToken);
	}

	/// <summary>Надсилає повідомлення, якщо активних сесій не знайдено.</summary>
	public Task SendNoActiveSessionsMessageAsync(long chatId, CancellationToken cancellationToken = default)
	{
		return SendAsync("sendMessage", new { chat_id = chatId, text = "Активних сесій не знайдено." }, cancellationToken);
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
				text = $"Завершити всі активні сесії ({sessionCount})?",
				reply_markup = new
				{
					inline_keyboard = new[]
					{
						new[]
						{
							new { text = "Так, завершити всі", callback_data = "sessions_logout_all_confirm" },
							new { text = "Скасувати", callback_data = "sessions_logout_all_cancel" }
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
							new { text = "Завершити всі сесії", callback_data = "sessions_logout_all_request" }
						}
					}
				}
			},
			cancellationToken);
	}

	/// <summary>Оновлює повідомлення після завершення всіх сесій.</summary>
	public Task MarkAllSessionsInactiveAsync(
		long chatId,
		long messageId,
		int sessionCount,
		CancellationToken cancellationToken = default)
	{
		var text = sessionCount == 0
			? "Активних сесій не знайдено."
			: $"Усі активні сесії завершено: {sessionCount}.";
		return SendInteractionUpdateAsync(
			"editMessageText",
			new
			{
				chat_id = chatId,
				message_id = messageId,
				text,
				reply_markup = new { inline_keyboard = Array.Empty<object[]>() }
			},
			cancellationToken);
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
			Новий вхід до облікового запису

			Проєкт: {payload.ProjectName}
			Спосіб входу: {payload.Provider}
			IP-адреса: {payload.IpAddress}
			Час: {KyivTime.Format(payload.CreatedAt, "dd.MM.yyyy HH:mm")} (Київ)

			Якщо це були не Ви, завершіть цю сесію.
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
								text = "Завершити сесію",
								callback_data = $"session_logout_request:{payload.SessionId:D}"
							}
						}
					}
				}
			},
			cancellationToken);
	}

	/// <summary>Надсилає адресний запит на авторизацію до Telegram Mini App.</summary>
	public async Task SendAuthorizationRequestNotificationAsync(
		long chatId,
		AuthorizationRequestReceivedNotificationPayload payload,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(payload);
		if (!options.IsConfigured)
		{
			return;
		}

		var text = $"""
			Новий запит на авторизацію

			Проєкт: {payload.ProjectName}
			{payload.ProjectDescription}
			IP-адреса: {payload.IpAddress}

			Підтвердьте або відхиліть запит у Mini App.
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
							new { text = "Переглянути запит", web_app = new { url = options.GetAuthorizationRequestWebAppUri(payload.FlowId).AbsoluteUri } }
						}
					}
				}
			},
			cancellationToken);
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

		var action = payload.Type switch
		{
			UserNotificationType.ProviderLinked => "підключено",
			UserNotificationType.ProviderUnlinked => "відв’язано",
			UserNotificationType.SessionCreated => throw new NotImplementedException(),
			UserNotificationType.AuthorizationRequestReceived => throw new NotImplementedException(),
			_ => throw new ArgumentOutOfRangeException(nameof(payload))
		};
		var text = $"Спосіб входу {GetProviderName(payload.Provider)} {action}.\n\nЧас: {KyivTime.Format(payload.OccurredAt, "dd.MM.yyyy HH:mm")} (Київ)";
		await SendAsync("sendMessage", new { chat_id = chatId, text }, cancellationToken);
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
							new { text = "Так, завершити", callback_data = $"session_logout_confirm:{sessionId:D}" },
							new { text = "Скасувати", callback_data = $"session_logout_cancel:{sessionId:D}" }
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
								text = "Завершити сесію",
								callback_data = $"session_logout_request:{sessionId:D}"
							}
						}
					}
				}
			},
			cancellationToken);
	}

	/// <summary>Позначає сесію неактивною та прибирає кнопки завершення.</summary>
	public Task MarkSessionInactiveAsync(
		long chatId,
		long messageId,
		string? currentText,
		CancellationToken cancellationToken = default)
	{
		var text = string.IsNullOrWhiteSpace(currentText)
			? "Сесія не активна."
			: $"{currentText.TrimEnd()}\n\nСесія не активна.";
		return SendInteractionUpdateAsync(
			"editMessageText",
			new
			{
				chat_id = chatId,
				message_id = messageId,
				text,
				reply_markup = new { inline_keyboard = Array.Empty<object[]>() }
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
		_ = response.EnsureSuccessStatusCode();
	}

	private static string GetProviderName(Provider provider)
	{
		return provider switch
		{
			Provider.Discord => "Discord",
			Provider.Telegram => "Telegram",
			Provider.Google => "Google",
			Provider.None => throw new NotImplementedException(),
			_ => provider.ToString()
		};
	}
}
