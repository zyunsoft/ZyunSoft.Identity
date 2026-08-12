using System.Collections.Concurrent;

namespace ZyunSoft.Identity.Service.Http.Discord;

/// <summary>Тимчасово зберігає перевірений код до другого підтвердження Discord-взаємодії.</summary>
public sealed class DiscordAuthorizationTotpStore
{
	private readonly ConcurrentDictionary<(string UserId, Guid FlowId), Pending> values = new();

	/// <summary>Зберігає перевірений код до натискання другого підтвердження.</summary>
	public void Set(string userId, Guid flowId, string code)
	{
		values[(userId, flowId)] = new(code, DateTimeOffset.UtcNow.AddMinutes(5));
	}

	/// <summary>Повертає код, якщо він ще не протермінований.</summary>
	public bool TryGet(string userId, Guid flowId, out string? code)
	{
		code = null;
		if (!values.TryGetValue((userId, flowId), out Pending? pending) || pending.ExpiresAt <= DateTimeOffset.UtcNow)
		{
			_ = values.TryRemove((userId, flowId), out _);
			return false;
		}
		code = pending.Code;
		return true;
	}

	/// <summary>Видаляє тимчасовий код.</summary>
	public void Remove(string userId, Guid flowId)
	{
		_ = values.TryRemove((userId, flowId), out _);
	}

	private sealed record Pending(string Code, DateTimeOffset ExpiresAt);
}
