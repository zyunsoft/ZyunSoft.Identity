using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.Service.Http.Telegram;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.Telegram;

/// <summary>
/// Контролер прийому Telegram webhook.
/// </summary>
[ApiController]
[Route("api/telegram/webhook")]
public sealed class WebhookController(
	TelegramBotOptions telegramBotOptions,
	TelegramBotClient telegramBotClient) : ControllerBase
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

		return NoContent();
	}
}

/// <summary>Оновлення, що надсилає Telegram Bot API.</summary>
public sealed record TelegramWebhookUpdate(TelegramWebhookMessage? Message);

/// <summary>Повідомлення Telegram.</summary>
public sealed record TelegramWebhookMessage(TelegramWebhookChat Chat, string? Text);

/// <summary>Чат Telegram.</summary>
public sealed record TelegramWebhookChat(long Id);
