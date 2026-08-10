using System.Text.Json.Serialization;
using System.Globalization;

using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.Http.AuthFlow;
using ZyunSoft.Identity.Service.Http.SessionUpdates;
using ZyunSoft.Identity.Service.Http.Telegram;
using ZyunSoft.Identity.Service.Workflows.UserNotifications;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Telegram;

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
	TerminateSessionFromProviderWorkflow terminateSessionWorkflow,
	TelegramUserAuthorizationRequestWorkflow authorizationRequestWorkflow,
	TelegramAuthorizationReplyStore authorizationReplyStore) : ControllerBase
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
		else if (update.Message is { Chat.Id: var replyChatId, From.Id: var replyTelegramUserId, Text: { } code }
				&& update.Message.ReplyToMessage is { MessageId: var promptMessageId }
				&& authorizationReplyStore.TryGet(
					replyChatId,
					replyTelegramUserId,
					out TelegramPendingAuthorization pendingAuthorization,
					promptMessageId: promptMessageId))
		{
			await HandleAuthorizationTotpReplyAsync(
				replyChatId,
				replyTelegramUserId,
				pendingAuthorization,
				code.Trim(),
				cancellationToken);
		}
		else if (update.Message is { Chat.Id: var messageChatId, From.Id: var telegramUserId, Text: "Завершити всі сесії" or "🚪 Завершити всі сесії" })
		{
			var activeSessionCount = await terminateSessionWorkflow.GetActiveSessionCountAsync(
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

		if (TryGetFlowId(callbackQuery.Data, "auth_request_confirm:", out Guid confirmationFlowId))
		{
			try
			{
				TelegramUserAuthorizationRequestPreview preview = await authorizationRequestWorkflow.PreviewAsync(
				new AuthFlowId(confirmationFlowId), callbackQuery.From.Id.ToString(CultureInfo.InvariantCulture), cancellationToken);
				if (preview.RequiresTotp)
				{
					long? promptMessageId = await telegramBotClient.SendAuthorizationTotpPromptAsync(message.Chat.Id, message.MessageId, confirmationFlowId, message.Text, cancellationToken);
					if (promptMessageId is null)
						throw new InvalidOperationException("Не вдалося відкрити форму введення коду TOTP.");
					authorizationReplyStore.Set(message.Chat.Id, confirmationFlowId, callbackQuery.From.Id, message.MessageId, promptMessageId.Value, message.Text);
					await telegramBotClient.AnswerCallbackQueryAsync(callbackQuery.Id, "🔐 Введіть код 2FA", cancellationToken);
					return;
				}

				await telegramBotClient.EditAuthorizationConfirmationAsync(message.Chat.Id, message.MessageId, confirmationFlowId, message.Text, cancellationToken);
				await telegramBotClient.AnswerCallbackQueryAsync(callbackQuery.Id, "Перевірте підтвердження", cancellationToken);
			}
			catch (DomainException)
			{
				await telegramBotClient.EditAuthorizationFinalStateAsync(message.Chat.Id, message.MessageId, "ℹ️ Запит уже неактуальний або його вже оброблено.", message.Text, cancellationToken: cancellationToken);
				await telegramBotClient.AnswerCallbackQueryAsync(callbackQuery.Id, "Запит уже неактуальний", cancellationToken);
			}
			return;
		}

		if (TryGetFlowId(callbackQuery.Data, "auth_request_approve:", out Guid approvalFlowId))
		{
			try
			{
				TelegramUserAuthorizationRequestPreview preview = await authorizationRequestWorkflow.PreviewAsync(
					new AuthFlowId(approvalFlowId), callbackQuery.From.Id.ToString(CultureInfo.InvariantCulture), cancellationToken);
				string providerId = callbackQuery.From.Id.ToString(CultureInfo.InvariantCulture);
				string? totpCode = authorizationReplyStore.TryGet(message.Chat.Id, callbackQuery.From.Id, out var pending, approvalFlowId)
					? pending.TotpCode
					: null;
				TelegramUserAuthorizationRequestResult result = await authorizationRequestWorkflow.ConfirmAsync(
					new AuthFlowId(approvalFlowId), providerId, totpCode, cancellationToken);
				authorizationReplyStore.Remove(message.Chat.Id, approvalFlowId);
				await CompleteAuthorizationMessageAsync(message.Chat.Id, message.MessageId, result, preview.FlowSecret, message.Text, cancellationToken);
				await telegramBotClient.AnswerCallbackQueryAsync(callbackQuery.Id, "✅ Запит підтверджено", cancellationToken);
			}
			catch (DomainException)
			{
				await telegramBotClient.EditAuthorizationFinalStateAsync(message.Chat.Id, message.MessageId, "ℹ️ Запит уже неактуальний або його вже оброблено.", message.Text, cancellationToken: cancellationToken);
				await telegramBotClient.AnswerCallbackQueryAsync(callbackQuery.Id, "Запит уже неактуальний", cancellationToken);
			}
			return;
		}

		if (TryGetFlowId(callbackQuery.Data, "auth_request_cancel:", out Guid cancelledFlowId))
		{
			if (authorizationReplyStore.TryGetByFlowAndTelegramUser(cancelledFlowId, callbackQuery.From.Id, out TelegramPendingAuthorization pending))
			{
				authorizationReplyStore.Remove(pending.ChatId, cancelledFlowId);
				await telegramBotClient.EditAuthorizationChoicesAsync(
					pending.ChatId,
					pending.OriginalMessageId,
					cancelledFlowId,
					pending.OriginalText,
					cancellationToken);
			}
			else
			{
				authorizationReplyStore.Remove(message.Chat.Id, cancelledFlowId);
				await telegramBotClient.EditAuthorizationChoicesAsync(
					message.Chat.Id,
					message.MessageId,
					cancelledFlowId,
					message.Text,
					cancellationToken);
			}
			await telegramBotClient.AnswerCallbackQueryAsync(callbackQuery.Id, "↩️ Дію скасовано", cancellationToken);
			return;
		}

		if (TryGetFlowId(callbackQuery.Data, "auth_request_reject:", out Guid rejectionFlowId))
		{
			TelegramPendingAuthorization? pending = authorizationReplyStore.TryGetByFlowAndTelegramUser(
				rejectionFlowId,
				callbackQuery.From.Id,
				out TelegramPendingAuthorization pendingAuthorization)
				? pendingAuthorization
				: null;
			try
			{
				await authorizationRequestWorkflow.RejectAsync(new AuthFlowId(rejectionFlowId), callbackQuery.From.Id.ToString(CultureInfo.InvariantCulture), cancellationToken);
				if (pending is not null)
				{
					authorizationReplyStore.Remove(pending.ChatId, rejectionFlowId);
					await telegramBotClient.EditAuthorizationFinalStateAsync(pending.ChatId, pending.OriginalMessageId, "❌ Запит відхилено.", pending.OriginalText, cancellationToken: cancellationToken);
				}
				else
				{
					await telegramBotClient.EditAuthorizationFinalStateAsync(message.Chat.Id, message.MessageId, "❌ Запит відхилено.", message.Text, cancellationToken: cancellationToken);
				}
				await telegramBotClient.AnswerCallbackQueryAsync(callbackQuery.Id, "↩️ Запит відхилено", cancellationToken);
			}
			catch (DomainException)
			{
				if (pending is not null)
				{
					authorizationReplyStore.Remove(pending.ChatId, rejectionFlowId);
					await telegramBotClient.EditAuthorizationFinalStateAsync(pending.ChatId, pending.OriginalMessageId, "ℹ️ Запит уже неактуальний або його вже оброблено.", pending.OriginalText, cancellationToken: cancellationToken);
				}
				else
				{
					await telegramBotClient.EditAuthorizationFinalStateAsync(message.Chat.Id, message.MessageId, "ℹ️ Запит уже неактуальний або його вже оброблено.", message.Text, cancellationToken: cancellationToken);
				}
				await telegramBotClient.AnswerCallbackQueryAsync(callbackQuery.Id, "ℹ️ Запит уже неактуальний", cancellationToken);
			}
			return;
		}

		if (TryGetSessionId(callbackQuery.Data, "session_logout_request:", out Guid requestedSessionId))
		{
			var canTerminate = await terminateSessionWorkflow.CanExecuteAsync(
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
				await telegramBotClient.MarkSessionCompletedAsync(message.Chat.Id, message.MessageId, requestedSessionId, message.Text, cancellationToken);
				await telegramBotClient.AnswerCallbackQueryAsync(
					callbackQuery.Id,
					"✅ Сесію вже завершено",
					cancellationToken);
			}
			return;
		}

		if (string.Equals(callbackQuery.Data, "sessions_logout_all_request", StringComparison.Ordinal))
		{
			var activeSessionCount = await terminateSessionWorkflow.GetActiveSessionCountAsync(
				callbackQuery.From.Id,
				cancellationToken);
			if (activeSessionCount == 0)
			{
				// Повідомлення з кнопкою більше не має сенсу, якщо активних сесій
				// уже немає (їх могли завершити в іншому місці).
				await telegramBotClient.MarkAllSessionsInactiveAsync(message.Chat.Id, message.MessageId, 0, message.Text, cancellationToken);
				await telegramBotClient.AnswerCallbackQueryAsync(
					callbackQuery.Id,
					"✅ Усі сесії вже завершено",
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
			IReadOnlyCollection<SessionId> terminatedSessionIds = await terminateSessionWorkflow.ExecuteAllAsync(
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
				message.Text,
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
			var terminated = await terminateSessionWorkflow.ExecuteAsync(
				callbackQuery.From.Id,
				new SessionId(confirmedSessionId),
				cancellationToken);
			await telegramBotClient.AnswerCallbackQueryAsync(
				callbackQuery.Id,
				terminated ? "✅ Сесію успішно завершено" : "✅ Сесію вже завершено",
				cancellationToken);
			if (terminated)
			{
				await sessionWebSocketNotifier.NotifyTerminatedAsync(confirmedSessionId, cancellationToken);
			}
			// Замінюємо повідомлення на фінальний стан без неактуальних кнопок.
			await telegramBotClient.MarkSessionCompletedAsync(message.Chat.Id, message.MessageId, confirmedSessionId, message.Text, cancellationToken);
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

	private async Task HandleAuthorizationTotpReplyAsync(
		long chatId,
		long telegramUserId,
			TelegramPendingAuthorization pendingAuthorization,
			string code,
			CancellationToken cancellationToken)
	{
		try
		{
			await authorizationRequestWorkflow.ValidateTotpAsync(
				new AuthFlowId(pendingAuthorization.FlowId),
				ZyunSoft.Identity.Service.SharedKernel.Enums.Provider.Telegram,
				telegramUserId.ToString(CultureInfo.InvariantCulture),
				code,
				cancellationToken);
			authorizationReplyStore.TrySetCode(chatId, pendingAuthorization.FlowId, telegramUserId, code);
			await telegramBotClient.EditAuthorizationConfirmationAsync(chatId, pendingAuthorization.OriginalMessageId, pendingAuthorization.FlowId, pendingAuthorization.OriginalText, cancellationToken);
		}
		catch (TotpCodeInvalidException)
		{
			await telegramBotClient.SendAuthorizationTotpErrorAsync(
				chatId,
				pendingAuthorization.PromptMessageId,
				cancellationToken);
		}
		catch (DomainException)
		{
			await telegramBotClient.EditAuthorizationFinalStateAsync(
				chatId,
				pendingAuthorization.OriginalMessageId,
				"ℹ️ Запит уже неактуальний або його вже оброблено.",
				originalText: pendingAuthorization.OriginalText,
				cancellationToken: cancellationToken);
		}
	}

	private async Task CompleteAuthorizationMessageAsync(
		long chatId,
		long messageId,
		TelegramUserAuthorizationRequestResult result,
		string flowSecret,
		string? originalText,
		CancellationToken cancellationToken)
	{
		if (!result.IsConfirmed || result.MissingProviders.Count > 0)
		{
			string providers = string.Join(", ", result.MissingProviders);
			await telegramBotClient.EditAuthorizationRequestAsync(
				chatId,
				messageId,
				$"⚠️ *Потрібні додаткові способи входу*\\.\n\nПідключіть: {EscapeMarkdownV2(providers)}\\.",
				telegramBotOptions.GetAuthFlowUri(result.Flow.Id.Value, flowSecret),
				cancellationToken: cancellationToken,
				originalText: originalText);
			return;
		}

		if (result.RequiresBrowserCompletion)
		{
			await telegramBotClient.EditAuthorizationRequestAsync(
				chatId,
				messageId,
				"✅ *Запит підтверджено*\\.\n\nПродовжіть авторизацію у браузері\\.",
				telegramBotOptions.GetAuthFlowUri(result.Flow.Id.Value, flowSecret),
				originalText,
				cancellationToken);
			return;
		}

		await telegramBotClient.EditAuthorizationRequestAsync(
			chatId,
			messageId,
			"✅ Авторизацію підтверджено.",
			cancellationToken: cancellationToken,
			originalText: originalText);
	}

	private static bool TryGetFlowId(string? data, string prefix, out Guid flowId)
	{
		flowId = default;
		return data is not null && data.StartsWith(prefix, StringComparison.Ordinal)
			&& Guid.TryParse(data[prefix.Length..], out flowId);
	}

	private static string EscapeMarkdownV2(string value) => value.Replace(".", "\\.", StringComparison.Ordinal).Replace("-", "\\-", StringComparison.Ordinal);
}

/// <summary>Оновлення, що надсилає Telegram Bot API.</summary>
public sealed record TelegramWebhookUpdate(
	TelegramWebhookMessage? Message,
	[property: JsonPropertyName("callback_query")]
	TelegramWebhookCallbackQuery? CallbackQuery);

/// <summary>Повідомлення Telegram.</summary>
public sealed record TelegramWebhookMessage(
	TelegramWebhookChat Chat,
	TelegramWebhookUser? From,
	string? Text,
	[property: JsonPropertyName("reply_to_message")] TelegramWebhookReplyMessage? ReplyToMessage);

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


/// <summary>Мінімальні дані повідомлення, на яке відповідає користувач.</summary>
public sealed record TelegramWebhookReplyMessage(
	[property: JsonPropertyName("message_id")] long MessageId);

/// <summary>Користувач Telegram.</summary>
public sealed record TelegramWebhookUser(long Id);
