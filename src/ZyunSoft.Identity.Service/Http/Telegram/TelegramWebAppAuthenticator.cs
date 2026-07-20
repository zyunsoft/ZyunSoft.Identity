using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ZyunSoft.Identity.Service.Http.Telegram;

/// <summary>
/// Перевіряє підпис initData, що його Telegram передає Mini App.
/// </summary>
public sealed class TelegramWebAppAuthenticator(TelegramBotOptions options)
{
	private static readonly TimeSpan MaximumInitDataAge = TimeSpan.FromMinutes(15);

	/// <summary>Перевіряє initData та повертає ідентифікатор Telegram-користувача.</summary>
	/// <param name="initData">Рядок Telegram.WebApp.initData.</param>
	/// <exception cref="TelegramWebAppUnauthorizedException">Виникає, якщо дані не належать Telegram.</exception>
	public string Authenticate(string? initData)
	{
		if (string.IsNullOrWhiteSpace(options.Token) || string.IsNullOrWhiteSpace(initData))
		{
			throw new TelegramWebAppUnauthorizedException();
		}

		Dictionary<string, string> values = Parse(initData);
		if (!values.TryGetValue("hash", out var hash)
			|| !values.TryGetValue("user", out var userJson)
			|| !values.TryGetValue("auth_date", out var authDate)
			|| !long.TryParse(authDate, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var unixTimestamp)
			|| !IsCurrent(unixTimestamp)
			|| !HasValidHash(hash, options.Token, values))
		{
			throw new TelegramWebAppUnauthorizedException();
		}

		try
		{
			using JsonDocument document = JsonDocument.Parse(userJson);
			if (!document.RootElement.TryGetProperty("id", out JsonElement id)
				|| id.ValueKind is not JsonValueKind.Number
				|| !id.TryGetInt64(out var telegramUserId))
			{
				throw new TelegramWebAppUnauthorizedException();
			}

			return telegramUserId.ToString(System.Globalization.CultureInfo.InvariantCulture);
		}
		catch (JsonException)
		{
			throw new TelegramWebAppUnauthorizedException();
		}
	}

	private static Dictionary<string, string> Parse(string initData)
	{
		Dictionary<string, string> values = new(StringComparer.Ordinal);
		foreach (var part in initData.Split('&', StringSplitOptions.RemoveEmptyEntries))
		{
			var pair = part.Split('=', 2, StringSplitOptions.None);
			if (pair.Length == 2)
			{
				values[Uri.UnescapeDataString(pair[0])] = Uri.UnescapeDataString(pair[1]);
			}
		}

		return values;
	}

	private static bool IsCurrent(long unixTimestamp)
	{
		DateTimeOffset authenticatedAt;
		try
		{
			authenticatedAt = DateTimeOffset.FromUnixTimeSeconds(unixTimestamp);
		}
		catch (ArgumentOutOfRangeException)
		{
			return false;
		}

		DateTimeOffset now = DateTimeOffset.UtcNow;
		return authenticatedAt <= now.AddMinutes(1) && now - authenticatedAt <= MaximumInitDataAge;
	}

	private static bool HasValidHash(string hash, string token, IReadOnlyDictionary<string, string> values)
	{
		try
		{
			return CryptographicOperations.FixedTimeEquals(
				Convert.FromHexString(hash),
				CalculateHash(token, values));
		}
		catch (FormatException)
		{
			return false;
		}
	}

	private static byte[] CalculateHash(string token, IReadOnlyDictionary<string, string> values)
	{
		var secret = HMACSHA256.HashData(Encoding.UTF8.GetBytes("WebAppData"), Encoding.UTF8.GetBytes(token));
		var dataCheckString = string.Join('\n', values
			.Where(pair => !string.Equals(pair.Key, "hash", StringComparison.Ordinal))
			.OrderBy(pair => pair.Key, StringComparer.Ordinal)
			.Select(pair => $"{pair.Key}={pair.Value}"));
		return HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(dataCheckString));
	}
}

/// <summary>Дані Telegram Mini App не пройшли перевірку підпису.</summary>
internal sealed class TelegramWebAppUnauthorizedException : Exception;
