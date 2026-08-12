using System.Collections.Concurrent;

namespace ZyunSoft.Identity.Service.Http.Telegram;

/// <summary>Тимчасово зберігає очікувані відповіді з кодом 2FA у Telegram-чаті.</summary>
public sealed class TelegramAuthorizationReplyStore
{
	private readonly ConcurrentDictionary<(long ChatId, Guid FlowId), TelegramPendingAuthorization> pending = new();

	/// <summary>Реєструє очікування коду для Telegram-чату.</summary>
	public void Set(long chatId, Guid flowId, long telegramUserId, long originalMessageId, long promptMessageId, string? originalText)
	{
		pending[(chatId, flowId)] = new TelegramPendingAuthorization(chatId, flowId, telegramUserId, originalMessageId, promptMessageId, originalText, null, DateTimeOffset.UtcNow.AddMinutes(5));
	}

	/// <summary>Повертає очікування коду, якщо воно належить цьому Telegram-користувачу.</summary>
	public bool TryGet(
		long chatId,
		long telegramUserId,
		out TelegramPendingAuthorization authorization,
		Guid? flowId = null,
		long? promptMessageId = null)
	{
		authorization = default!;
		KeyValuePair<(long ChatId, Guid FlowId), TelegramPendingAuthorization> entry = pending.FirstOrDefault(x =>
			x.Key.ChatId == chatId
			&& (!flowId.HasValue || x.Key.FlowId == flowId.Value)
			&& (!promptMessageId.HasValue || x.Value.PromptMessageId == promptMessageId.Value));
		if (entry.Equals(default(KeyValuePair<(long ChatId, Guid FlowId), TelegramPendingAuthorization>))
			|| !pending.TryGetValue(entry.Key, out TelegramPendingAuthorization? value)
			|| value is null
			|| value.ExpiresAt <= DateTimeOffset.UtcNow
			|| value.TelegramUserId != telegramUserId)
		{
			if (!entry.Equals(default(KeyValuePair<(long ChatId, Guid FlowId), TelegramPendingAuthorization>)))
			{
				_ = pending.TryRemove(entry.Key, out _);
			}
			return false;
		}

		authorization = value;
		return true;
	}

	/// <summary>Зберігає код після успішної первинної перевірки.</summary>
	public bool TrySetCode(long chatId, Guid flowId, long telegramUserId, string code)
	{
		if (!pending.TryGetValue((chatId, flowId), out TelegramPendingAuthorization? value) || value.TelegramUserId != telegramUserId)
		{
			return false;
		}

		pending[(chatId, flowId)] = value with { TotpCode = code };
		return true;
	}

	/// <summary>Повертає очікування за auth flow і Telegram-користувачем.</summary>
	public bool TryGetByFlowAndTelegramUser(Guid flowId, long telegramUserId, out TelegramPendingAuthorization authorization)
	{
		authorization = default!;
		KeyValuePair<(long ChatId, Guid FlowId), TelegramPendingAuthorization> entry = pending.FirstOrDefault(x => x.Key.FlowId == flowId && x.Value.TelegramUserId == telegramUserId);
		if (entry.Equals(default(KeyValuePair<(long ChatId, Guid FlowId), TelegramPendingAuthorization>))
			|| !pending.TryGetValue(entry.Key, out TelegramPendingAuthorization? value)
			|| value is null
			|| value.ExpiresAt <= DateTimeOffset.UtcNow)
		{
			if (!entry.Equals(default(KeyValuePair<(long ChatId, Guid FlowId), TelegramPendingAuthorization>)))
			{
				_ = pending.TryRemove(entry.Key, out _);
			}

			return false;
		}

		authorization = value;
		return true;
	}

	/// <summary>Видаляє очікування після успішної обробки коду.</summary>
	public void Remove(long chatId, Guid flowId)
	{
		_ = pending.TryRemove((chatId, flowId), out _);
	}
}

/// <summary>Дані очікуваного підтвердження auth flow.</summary>
public sealed record TelegramPendingAuthorization(
	long ChatId,
	Guid FlowId,
	long TelegramUserId,
	long OriginalMessageId,
	long PromptMessageId,
	string? OriginalText,
	string? TotpCode,
	DateTimeOffset ExpiresAt);
