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
		else if (update.Message is { Chat.Id: var messageChatId, From.Id: var telegramUserId, Text: "Завершити всі сесії" or "🚪 Завершити всі сесії" })
		{
			var activeSessionCount = await terminateSessionFromTelegramWorkflow.GetActiveSessionCountAsync(
				telegramUserId,
				cancellationToken);
			if (activeSessionCount == 0)
			{
				await telegramBotClient.SendNoActiveSessionsMessageAsync(messageChatId, cancellationToken);
			}
			else
			{
				await telegramBotClient.SendAllSessionsLogoutConfirmationAsync(messageChatId, activeSessionCount, cancellationToken);
			}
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
					"🔎 Підтвердіть завершення сесії",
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
					"ℹ️ Цю сесію вже завершено",
					cancellationToken);
			}
			return;
		}

		if (string.Equals(callbackQuery.Data, "sessions_logout_all_request", StringComparison.Ordinal))
		{
			var activeSessionCount = await terminateSessionFromTelegramWorkflow.GetActiveSessionCountAsync(
				callbackQuery.From.Id,
				cancellationToken);
			if (activeSessionCount == 0)
			{
				await telegramBotClient.MarkAllSessionsInactiveAsync(
					message.Chat.Id,
					message.MessageId,
					activeSessionCount,
					cancellationToken);
				await telegramBotClient.AnswerCallbackQueryAsync(
					callbackQuery.Id,
					"ℹ️ Активних сесій не знайдено",
					cancellationToken);
				return;
			}

			await telegramBotClient.EditAllSessionsLogoutConfirmationAsync(
				message.Chat.Id,
				message.MessageId,
				activeSessionCount,
				cancellationToken);
			await telegramBotClient.AnswerCallbackQueryAsync(
				callbackQuery.Id,
				"🔎 Підтвердіть завершення всіх сесій",
				cancellationToken);
			return;
		}

		if (string.Equals(callbackQuery.Data, "sessions_logout_all_confirm", StringComparison.Ordinal))
		{
			IReadOnlyCollection<SessionId> terminatedSessionIds = await terminateSessionFromTelegramWorkflow.ExecuteAllAsync(
				callbackQuery.From.Id,
				cancellationToken);
			foreach (SessionId terminatedSessionId in terminatedSessionIds)
			{
				await sessionWebSocketNotifier.NotifyTerminatedAsync(terminatedSessionId.Value, cancellationToken);
			}

			await telegramBotClient.MarkAllSessionsInactiveAsync(
				message.Chat.Id,
				message.MessageId,
				terminatedSessionIds.Count,
				cancellationToken);
			await telegramBotClient.AnswerCallbackQueryAsync(
				callbackQuery.Id,
				terminatedSessionIds.Count == 0 ? "ℹ️ Активних сесій не знайдено" : "✅ Усі сесії завершено",
				cancellationToken);
			return;
		}

		if (string.Equals(callbackQuery.Data, "sessions_logout_all_cancel", StringComparison.Ordinal))
		{
			await telegramBotClient.EditAllSessionsLogoutCancellationAsync(
				message.Chat.Id,
				message.MessageId,
				cancellationToken);
			await telegramBotClient.AnswerCallbackQueryAsync(callbackQuery.Id, "↩️ Завершення скасовано", cancellationToken);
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
				terminated ? "✅ Сесію успішно завершено" : "ℹ️ Цю сесію вже завершено",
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
			await telegramBotClient.AnswerCallbackQueryAsync(callbackQuery.Id, "↩️ Завершення скасовано", cancellationToken);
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
public sealed record TelegramWebhookMessage(TelegramWebhookChat Chat, TelegramWebhookUser? From, string? Text);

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
