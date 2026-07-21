using System.Text.Json.Serialization;

using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Http.SessionUpdates;
using ZyunSoft.Identity.Service.Http.Telegram;
using ZyunSoft.Identity.Service.Workflows.UserNotifications;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.Telegram;

/// <summary>
/// Контролер прийому Telegram webhook.
/// </summary>
[ApiController]
[Route("api/telegram/webhook")]
public sealed class WebhookController(
	TelegramBotOptions telegramBotOptions,
	TelegramBotClient telegramBotClient,
	SessionWebSocketNotifier sessionWebSocketNotifier,
	TerminateSessionFromTelegramWorkflow terminateSessionFromTelegramWorkflow) : ControllerBase
{
	/// <summary>
	/// Приймає POST-запити від Telegram webhook.
	/// </summary>
	[HttpPost]
	public async Task<IActionResult> PostAsync(TelegramWebhookUpdate update, CancellationToken cancellationToken = default)
	{
		if (!telegramBotOptions.IsConfigured
			|| !Request.Headers.TryGetValue("X-Telegram-Bot-Api-Secret-Token", out Microsoft.Extensions.Primitives.StringValues secret)
			|| !string.Equals(secret.ToString(), telegramBotOptions.GetWebhookSecret(), StringComparison.Ordinal))
		{
			return Unauthorized();
		}

		if (update.Message is { Chat.Id: var chatId, Text: { } text }
			&& text.StartsWith("/start", StringComparison.OrdinalIgnoreCase))
		{
			await telegramBotClient.SendWelcomeMessageAsync(chatId, cancellationToken);
		}

		if (update.CallbackQuery is { } callbackQuery)
		{
			await HandleCallbackQueryAsync(callbackQuery, cancellationToken);
		}

		return NoContent();
	}

	private async Task HandleCallbackQueryAsync(
		TelegramWebhookCallbackQuery callbackQuery,
		CancellationToken cancellationToken)
	{
		if (callbackQuery.Message is not { } message)
		{
			await telegramBotClient.AnswerCallbackQueryAsync(callbackQuery.Id, cancellationToken: cancellationToken);
			return;
		}

		if (TryGetSessionId(callbackQuery.Data, "session_logout_request:", out Guid requestedSessionId))
		{
			var canTerminate = await terminateSessionFromTelegramWorkflow.CanExecuteAsync(
				callbackQuery.From.Id,
				new SessionId(requestedSessionId),
				cancellationToken);
			if (canTerminate)
			{
				await telegramBotClient.EditSessionLogoutConfirmationAsync(
					message.Chat.Id,
					message.MessageId,
					requestedSessionId,
					cancellationToken);
				await telegramBotClient.AnswerCallbackQueryAsync(
					callbackQuery.Id,
					"Підтвердіть завершення сесії",
					cancellationToken);
			}
			else
			{
				await telegramBotClient.MarkSessionInactiveAsync(
					message.Chat.Id,
					message.MessageId,
					message.Text,
					cancellationToken);
				await telegramBotClient.AnswerCallbackQueryAsync(
					callbackQuery.Id,
					"Цю сесію вже завершено",
					cancellationToken);
			}
			return;
		}

		if (TryGetSessionId(callbackQuery.Data, "session_logout_confirm:", out Guid confirmedSessionId))
		{
			var terminated = await terminateSessionFromTelegramWorkflow.ExecuteAsync(
				callbackQuery.From.Id,
				new SessionId(confirmedSessionId),
				cancellationToken);
			await telegramBotClient.MarkSessionInactiveAsync(
				message.Chat.Id,
				message.MessageId,
				message.Text,
				cancellationToken);
			await sessionWebSocketNotifier.NotifyTerminatedAsync(confirmedSessionId, cancellationToken);
			await telegramBotClient.AnswerCallbackQueryAsync(
				callbackQuery.Id,
				terminated ? "Сесію успішно завершено" : "Цю сесію вже завершено",
				cancellationToken);
			return;
		}

		if (TryGetSessionId(callbackQuery.Data, "session_logout_cancel:", out Guid cancelledSessionId))
		{
			await telegramBotClient.EditSessionLogoutCancellationAsync(
				message.Chat.Id,
				message.MessageId,
				cancelledSessionId,
				cancellationToken);
			await telegramBotClient.AnswerCallbackQueryAsync(callbackQuery.Id, "Завершення скасовано", cancellationToken);
			return;
		}

		await telegramBotClient.AnswerCallbackQueryAsync(callbackQuery.Id, cancellationToken: cancellationToken);
	}

	private static bool TryGetSessionId(string? data, string prefix, out Guid sessionId)
	{
		sessionId = default;
		return data is not null
			&& data.StartsWith(prefix, StringComparison.Ordinal)
			&& Guid.TryParse(data[prefix.Length..], out sessionId);
	}
}

/// <summary>Оновлення, що надсилає Telegram Bot API.</summary>
public sealed record TelegramWebhookUpdate(
	TelegramWebhookMessage? Message,
	[property: JsonPropertyName("callback_query")]
	TelegramWebhookCallbackQuery? CallbackQuery);

/// <summary>Повідомлення Telegram.</summary>
public sealed record TelegramWebhookMessage(TelegramWebhookChat Chat, string? Text);

/// <summary>Чат Telegram.</summary>
public sealed record TelegramWebhookChat(long Id);

/// <summary>Натискання inline-кнопки Telegram.</summary>
public sealed record TelegramWebhookCallbackQuery(
	string Id,
	TelegramWebhookUser From,
	TelegramWebhookCallbackMessage? Message,
	string? Data);

/// <summary>Повідомлення, до якого належить inline-кнопка.</summary>
public sealed record TelegramWebhookCallbackMessage(
	[property: JsonPropertyName("message_id")]
	long MessageId,
	TelegramWebhookChat Chat,
	string? Text);

/// <summary>Користувач Telegram.</summary>
public sealed record TelegramWebhookUser(long Id);
