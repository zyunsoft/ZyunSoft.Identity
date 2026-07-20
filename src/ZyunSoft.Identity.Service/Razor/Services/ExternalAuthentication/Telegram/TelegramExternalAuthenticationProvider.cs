using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;

using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication.Telegram;

/// <summary>
/// Telegram OpenID Connect OAuth-провайдер.
/// </summary>
internal sealed class TelegramExternalAuthenticationProvider(
	IHttpClientFactory httpClientFactory,
	IOptions<TelegramAuthenticationOptions> options) : ExternalAuthenticationProvider
{
	private const string AuthorizationEndpoint = "https://oauth.telegram.org/auth";
	private const string TokenEndpoint = "https://oauth.telegram.org/token";
	private const string JwksEndpoint = "https://oauth.telegram.org/.well-known/jwks.json";
	private const string Issuer = "https://oauth.telegram.org";
	private const string HttpClientName = "TelegramExternalAuthentication";

	private readonly TelegramAuthenticationOptions options = options.Value;

	/// <inheritdoc />
	public override Provider Provider => Provider.Telegram;

	/// <inheritdoc />
	public override bool IsConfigured =>
		!string.IsNullOrWhiteSpace(options.ClientId) &&
		!string.IsNullOrWhiteSpace(options.ClientSecret);

	/// <inheritdoc />
	public override Uri CreateAuthorizationUri(ExternalAuthenticationRequest request, Uri callbackUri)
	{
		ArgumentNullException.ThrowIfNull(request);
		ArgumentNullException.ThrowIfNull(callbackUri);
		EnsureConfigured();

		Dictionary<string, string?> parameters = new()
		{
			["client_id"] = options.ClientId,
			["redirect_uri"] = callbackUri.AbsoluteUri,
			["response_type"] = "code",
			["scope"] = "openid profile",
			["state"] = request.State,
			["code_challenge"] = request.CodeChallenge,
			["code_challenge_method"] = "S256"
		};

		return new Uri(QueryHelpers.AddQueryString(AuthorizationEndpoint, parameters));
	}

	/// <inheritdoc />
	public override async Task<ProviderIdentity> GetProviderIdentityAsync(
		string code,
		string codeVerifier,
		Uri callbackUri,
		CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(code);
		ArgumentException.ThrowIfNullOrWhiteSpace(codeVerifier);
		ArgumentNullException.ThrowIfNull(callbackUri);
		EnsureConfigured();

		TelegramTokenResponse tokenResponse = await ExchangeCodeAsync(code, codeVerifier, callbackUri, cancellationToken);
		ClaimsPrincipal principal = await ValidateIdTokenAsync(tokenResponse.IdToken, cancellationToken);
		var providerId = principal.FindFirstValue("sub")
			?? throw new SecurityTokenValidationException("Telegram ID token does not contain subject.");

		return new ProviderIdentity(Provider, providerId);
	}

	private async Task<TelegramTokenResponse> ExchangeCodeAsync(
		string code,
		string codeVerifier,
		Uri callbackUri,
		CancellationToken cancellationToken)
	{
		using HttpRequestMessage request = new(HttpMethod.Post, TokenEndpoint)
		{
			Content = new FormUrlEncodedContent(new Dictionary<string, string>
			{
				["grant_type"] = "authorization_code",
				["code"] = code,
				["redirect_uri"] = callbackUri.AbsoluteUri,
				["client_id"] = options.ClientId!,
				["code_verifier"] = codeVerifier
			})
		};

		var credentials = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{options.ClientId}:{options.ClientSecret}"));
		request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

		HttpClient client = httpClientFactory.CreateClient(HttpClientName);
		using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
		_ = response.EnsureSuccessStatusCode();

		await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
		TelegramTokenResponse? tokenResponse = await JsonSerializer.DeserializeAsync<TelegramTokenResponse>(stream, cancellationToken: cancellationToken);

		return tokenResponse
			?? throw new SecurityTokenException("Telegram token response is empty.");
	}

	private async Task<ClaimsPrincipal> ValidateIdTokenAsync(string idToken, CancellationToken cancellationToken)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(idToken);

		HttpClient client = httpClientFactory.CreateClient(HttpClientName);
		var jwks = await client.GetStringAsync(JwksEndpoint, cancellationToken);
		TokenValidationParameters validationParameters = new()
		{
			ValidateIssuer = true,
			ValidIssuer = Issuer,
			ValidateAudience = true,
			ValidAudience = options.ClientId,
			ValidateIssuerSigningKey = true,
			IssuerSigningKeys = new JsonWebKeySet(jwks).GetSigningKeys(),
			ValidateLifetime = true,
			RequireSignedTokens = true,
			ClockSkew = TimeSpan.FromMinutes(1)
		};

		JwtSecurityTokenHandler tokenHandler = new()
		{
			MapInboundClaims = false
		};
		return tokenHandler.ValidateToken(idToken, validationParameters, out _);
	}

	private void EnsureConfigured()
	{
		if (!IsConfigured)
		{
			throw new InvalidOperationException("Telegram OAuth is not configured.");
		}
	}

	private sealed record TelegramTokenResponse(
		[property: System.Text.Json.Serialization.JsonPropertyName("id_token")] string IdToken);
}
