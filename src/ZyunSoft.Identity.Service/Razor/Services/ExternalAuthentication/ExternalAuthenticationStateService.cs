using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication;

/// <summary>
/// Створює й одноразово повертає короткий OAuth-стан.
/// </summary>
public sealed class ExternalAuthenticationStateService
{
	private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);
	private const string KeyPrefix = "identity:external-authentication-state:";
	private const string TakeStateScript = """
		local state = redis.call('GET', KEYS[1])
		if state then
			redis.call('DEL', KEYS[1])
		end

		return state
		""";

	private readonly IDatabase database;

	/// <summary>
	/// Створює сервіс короткоживучого OAuth-стану.
	/// </summary>
	/// <param name="connectionMultiplexer">Підключення до Redis.</param>
	public ExternalAuthenticationStateService(IConnectionMultiplexer connectionMultiplexer)
	{
		ArgumentNullException.ThrowIfNull(connectionMultiplexer);
		database = connectionMultiplexer.GetDatabase();
	}

	/// <summary>
	/// Створює короткий одноразовий стан і PKCE challenge для переходу до провайдера.
	/// </summary>
	/// <param name="flowId">Ідентифікатор auth flow.</param>
	/// <param name="provider">Обраний провайдер.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Дані переходу до провайдера.</returns>
	internal async Task<ExternalAuthenticationRequest> CreateAsync(
		Guid flowId,
		Provider provider,
		CancellationToken cancellationToken = default)
	{
		ArgumentOutOfRangeException.ThrowIfEqual(provider, Provider.None);
		cancellationToken.ThrowIfCancellationRequested();

		var codeVerifier = CreateCodeVerifier();
		var stateId = Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
		ExternalAuthenticationState state = new(flowId, provider, codeVerifier);
		var serializedState = JsonSerializer.Serialize(state);
		var stored = await database.StringSetAsync(
			ComposeKey(stateId),
			serializedState,
			Lifetime).WaitAsync(cancellationToken);

		if (!stored)
		{
			throw new InvalidOperationException("External authentication state cannot be stored.");
		}

		return new ExternalAuthenticationRequest(
			stateId,
			CreateCodeChallenge(codeVerifier));
	}

	/// <summary>
	/// Повертає та видаляє стан, повернений OAuth-провайдером.
	/// </summary>
	/// <param name="stateId">Короткий стан із callback-запиту.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Дані повернення або <see langword="null"/>, якщо стан невалідний, застарілий чи вже використаний.</returns>
	internal async Task<ExternalAuthenticationState?> TakeAsync(
		string stateId,
		CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(stateId);
		cancellationToken.ThrowIfCancellationRequested();

		RedisResult result = await database.ScriptEvaluateAsync(TakeStateScript, [ComposeKey(stateId)]);
		if (result.IsNull)
		{
			return null;
		}

		return JsonSerializer.Deserialize<ExternalAuthenticationState>(result.ToString());
	}

	private static string CreateCodeVerifier()
	{
		return Base64UrlEncode(RandomNumberGenerator.GetBytes(64));
	}

	private static string CreateCodeChallenge(string codeVerifier)
	{
		var hash = SHA256.HashData(Encoding.ASCII.GetBytes(codeVerifier));
		return Base64UrlEncode(hash);
	}

	private static string Base64UrlEncode(byte[] bytes)
	{
		return Convert.ToBase64String(bytes)
			.TrimEnd('=')
			.Replace('+', '-')
			.Replace('/', '_');
	}

	private static RedisKey ComposeKey(string stateId)
	{
		return $"{KeyPrefix}{stateId}";
	}
}
