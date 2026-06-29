using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using ZyunSoft.Identity.Service.Application.Features.Auth.Services;
using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Infrastructure.Configuration.Telegram;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.Auth.Telegram;

/// <summary>
/// Telegram OAuth service.
/// </summary>
public sealed class TelegramAuthService(
	IHttpContextAccessor httpContextAccessor,
	IHttpClientFactory httpClientFactory,
	ILogger<TelegramAuthService> logger,
	IOptions<TelegramEnvironmentOptions> telegramEnvironmentOptions) : ITelegramAuthService
{
	private const string TelegramHttpClientName = "TelegramAuth";
	private const string TelegramAuthorizeEndpoint = "https://oauth.telegram.org/auth";
	private const string TelegramTokenEndpoint = "https://oauth.telegram.org/token";
	private const string TelegramOpenIdConfigurationEndpoint = "https://oauth.telegram.org/.well-known/openid-configuration";

	/// <inheritdoc />
	public string BuildAuthorizeUrl(AuthFlow authFlow)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		var redirectUri = BuildRedirectUri();
		var codeVerifier = authFlow.Data.Secret.Value;
		var codeChallenge = BuildCodeChallenge(codeVerifier);

		return QueryHelpers.AddQueryString(
			TelegramAuthorizeEndpoint,
			[
				new KeyValuePair<string, string?>("client_id", telegramEnvironmentOptions.Value.ClientId),
				new KeyValuePair<string, string?>("redirect_uri", redirectUri),
				new KeyValuePair<string, string?>("response_type", "code"),
				new KeyValuePair<string, string?>("scope", "openid"),
				new KeyValuePair<string, string?>("state", authFlow.Id.Value.ToString("D")),
				new KeyValuePair<string, string?>("code_challenge", codeChallenge),
				new KeyValuePair<string, string?>("code_challenge_method", "S256")
			]);
	}

	/// <inheritdoc />
	public async Task<string> GetProviderUserIdAsync(AuthFlow authFlow, string code, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		try
		{
			TelegramTokenResponse tokenResponse = await ExchangeAsync(authFlow, code, cancellationToken);
			OpenIdConfiguration openIdConfiguration = await GetConfigurationAsync(cancellationToken);
			var idToken = tokenResponse.IdToken
				?? throw CreateTelegramTokenException(tokenResponse);

			return await ValidateTokenAsync(idToken, openIdConfiguration, cancellationToken);
		}
		catch (JsonException ex)
		{
			throw new InvalidOperationException("Telegram повернув некоректну відповідь.", ex);
		}
		catch (SecurityTokenException ex)
		{
			throw new InvalidOperationException("Telegram id token є недійсним.", ex);
		}
	}

	private async Task<TelegramTokenResponse> ExchangeAsync(
		AuthFlow authFlow,
		string code,
		CancellationToken cancellationToken)
	{
		HttpClient httpClient = httpClientFactory.CreateClient(TelegramHttpClientName);
		using HttpRequestMessage request = new(HttpMethod.Post, TelegramTokenEndpoint)
		{
			Content = new FormUrlEncodedContent(
				[
					new KeyValuePair<string, string?>("client_id", telegramEnvironmentOptions.Value.ClientId),
					new KeyValuePair<string, string?>("grant_type", "authorization_code"),
					new KeyValuePair<string, string?>("code", code),
					new KeyValuePair<string, string?>("redirect_uri", BuildRedirectUri()),
					new KeyValuePair<string, string?>("code_verifier", authFlow.Data.Secret.Value)
				])
		};
		request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
			"Basic",
			Convert.ToBase64String(
				Encoding.ASCII.GetBytes(
					$"{telegramEnvironmentOptions.Value.ClientId}:{telegramEnvironmentOptions.Value.ClientSecret}")));

		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			logger.LogWarning(
				"Telegram token exchange failed. Status: {StatusCode}. Response: {ResponseBody}",
				(int)response.StatusCode,
				responseBody);

			throw new InvalidOperationException(
				$"Telegram token exchange failed with status {(int)response.StatusCode}: {responseBody}");
		}

		try
		{
			TelegramTokenResponse? tokenResponse = JsonSerializer.Deserialize<TelegramTokenResponse>(responseBody);

			return tokenResponse is not null
				? tokenResponse
				: throw new InvalidOperationException("Telegram token response is empty.");
		}
		catch (JsonException ex)
		{
			logger.LogWarning(
				ex,
				"Telegram token response could not be parsed. Response: {ResponseBody}",
				responseBody);

			throw new InvalidOperationException("Telegram повернув некоректну відповідь.", ex);
		}
	}

	private async Task<OpenIdConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
	{
		HttpClient httpClient = httpClientFactory.CreateClient(TelegramHttpClientName);
		using HttpResponseMessage response = await httpClient.GetAsync(TelegramOpenIdConfigurationEndpoint, cancellationToken);
		var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			logger.LogWarning(
				"Telegram OpenID configuration request failed. Status: {StatusCode}. Response: {ResponseBody}",
				(int)response.StatusCode,
				responseBody);

			throw new InvalidOperationException(
				$"Telegram OpenID configuration request failed with status {(int)response.StatusCode}: {responseBody}");
		}

		try
		{
			OpenIdConfiguration? configuration = JsonSerializer.Deserialize<OpenIdConfiguration>(responseBody);

			return configuration
				?? throw new InvalidOperationException("Telegram OpenID configuration is empty.");
		}
		catch (JsonException ex)
		{
			logger.LogWarning(
				ex,
				"Telegram OpenID configuration could not be parsed. Response: {ResponseBody}",
				responseBody);

			throw new InvalidOperationException("Telegram повернув некоректну відповідь.", ex);
		}
	}

	private async Task<string> ValidateTokenAsync(
		string idToken,
		OpenIdConfiguration configuration,
		CancellationToken cancellationToken)
	{
		HttpClient httpClient = httpClientFactory.CreateClient(TelegramHttpClientName);
		using HttpResponseMessage response = await httpClient.GetAsync(configuration.JwksUri, cancellationToken);
		var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			logger.LogWarning(
				"Telegram JWKS request failed. Status: {StatusCode}. Response: {ResponseBody}",
				(int)response.StatusCode,
				responseBody);

			throw new InvalidOperationException(
				$"Telegram JWKS request failed with status {(int)response.StatusCode}: {responseBody}");
		}

		JsonWebKeySet jwks = new(responseBody);

		TokenValidationParameters validationParameters = new()
		{
			ValidIssuer = configuration.Issuer,
			ValidAudience = telegramEnvironmentOptions.Value.ClientId,
			ValidateIssuer = true,
			ValidateAudience = true,
			ValidateLifetime = true,
			ValidateIssuerSigningKey = true,
			IssuerSigningKeys = jwks.GetSigningKeys(),
			ClockSkew = TimeSpan.FromMinutes(2)
		};

		JwtSecurityTokenHandler tokenHandler = new();
		ClaimsPrincipal principal = tokenHandler.ValidateToken(
			idToken,
			validationParameters,
			out SecurityToken validatedToken);

		if (validatedToken is not JwtSecurityToken jwtToken)
		{
			throw new InvalidOperationException("Telegram id token is invalid.");
		}

		var subject = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
		if (string.IsNullOrWhiteSpace(subject))
		{
			subject = jwtToken.Subject;
		}

		return !string.IsNullOrWhiteSpace(subject)
			? subject
			: throw new InvalidOperationException("Telegram subject is missing.");
	}

	private string BuildRedirectUri()
	{
		ArgumentNullException.ThrowIfNull(httpContextAccessor.HttpContext);
		return $"https://{httpContextAccessor.HttpContext.Request.Host}/api/webhook/telegram";
	}

	private static string BuildCodeChallenge(string codeVerifier)
	{
		var verifierBytes = Encoding.ASCII.GetBytes(codeVerifier);
		var hash = SHA256.HashData(verifierBytes);
		return WebEncoders.Base64UrlEncode(hash);
	}

	private static InvalidOperationException CreateTelegramTokenException(TelegramTokenResponse tokenResponse)
	{
		ArgumentNullException.ThrowIfNull(tokenResponse);

		if (!string.IsNullOrWhiteSpace(tokenResponse.Error))
		{
			var message = string.IsNullOrWhiteSpace(tokenResponse.ErrorDescription)
				? $"Telegram token exchange failed: {tokenResponse.Error}."
				: $"Telegram token exchange failed: {tokenResponse.Error}. {tokenResponse.ErrorDescription}";

			return new InvalidOperationException(message);
		}

		return new InvalidOperationException("Telegram token response does not contain an id token.");
	}

	private sealed record TelegramTokenResponse(
		[property: JsonPropertyName("access_token")] string AccessToken,
		[property: JsonPropertyName("token_type")] string TokenType,
		[property: JsonPropertyName("expires_in")] int ExpiresIn,
		[property: JsonPropertyName("id_token")] string? IdToken,
		[property: JsonPropertyName("refresh_token")] string? RefreshToken,
		[property: JsonPropertyName("scope")] string Scope,
		[property: JsonPropertyName("error")] string? Error = null,
		[property: JsonPropertyName("error_description")] string? ErrorDescription = null);

	private sealed record OpenIdConfiguration(
		[property: JsonPropertyName("issuer")] string Issuer,
		[property: JsonPropertyName("jwks_uri")] string JwksUri);
}
