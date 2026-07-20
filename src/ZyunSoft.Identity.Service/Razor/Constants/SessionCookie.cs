using System.Diagnostics.CodeAnalysis;

namespace ZyunSoft.Identity.Service.Razor.Constants;

/// <summary>
/// Формат browser cookie для сесії.
/// </summary>
internal static class SessionCookie
{
	private const char Separator = '.';

	/// <summary>
	/// Формує значення session cookie.
	/// </summary>
	/// <param name="sessionId">Ідентифікатор сесії.</param>
	/// <param name="sessionSecret">Секрет сесії.</param>
	/// <returns>Значення cookie.</returns>
	internal static string Create(Guid sessionId, string sessionSecret)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(sessionSecret);

		return $"{sessionId:D}{Separator}{sessionSecret}";
	}

	/// <summary>
	/// Розбирає значення session cookie.
	/// </summary>
	/// <param name="value">Значення cookie.</param>
	/// <param name="sessionId">Розібраний ідентифікатор сесії.</param>
	/// <param name="sessionSecret">Розібраний секрет сесії.</param>
	/// <returns><see langword="true"/>, якщо значення має коректний формат.</returns>
	internal static bool TryParse(
		string? value,
		out Guid sessionId,
		[NotNullWhen(true)] out string? sessionSecret)
	{
		sessionId = Guid.Empty;
		sessionSecret = null;

		if (string.IsNullOrWhiteSpace(value))
		{
			return false;
		}

		var separatorIndex = value.IndexOf(Separator);
		if (separatorIndex <= 0 || separatorIndex == value.Length - 1)
		{
			return false;
		}

		var sessionIdValue = value[..separatorIndex];
		var secret = value[(separatorIndex + 1)..];
		if (!Guid.TryParse(sessionIdValue, out sessionId) || string.IsNullOrWhiteSpace(secret))
		{
			return false;
		}

		sessionSecret = secret;
		return true;
	}
}
