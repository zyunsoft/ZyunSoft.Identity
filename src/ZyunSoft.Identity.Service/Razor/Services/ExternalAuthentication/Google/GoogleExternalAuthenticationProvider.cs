using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;

using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication.Google;

/// <summary>
/// Google OpenID Connect-провайдер.
/// </summary>
internal sealed class GoogleExternalAuthenticationProvider(
	IHttpClientFactory httpClientFactory,
	IOptions<GoogleAuthenticationOptions> options) : ExternalAuthenticationProvider
{
	private const string AuthorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
	private const string TokenEndpoint = "https://oauth2.googleapis.com/token";
	private const string JwksEndpoint = "https://www.googleapis.com/oauth2/v3/certs";
	private const string Issuer = "https://accounts.google.com";
	private const string HttpClientName = "GoogleExternalAuthentication";

	private readonly GoogleAuthenticationOptions options = options.Value;

	/// <inheritdoc />
	public override Provider Provider => Provider.Google;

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

		GoogleTokenResponse token = await ExchangeCodeAsync(code, codeVerifier, callbackUri, cancellationToken);
		ClaimsPrincipal principal = await ValidateIdTokenAsync(token.IdToken, cancellationToken);
		var providerId = principal.FindFirstValue("sub")
			?? throw new SecurityTokenValidationException("Google ID token does not contain subject.");

		return new ProviderIdentity(Provider, providerId);
	}

	private async Task<GoogleTokenResponse> ExchangeCodeAsync(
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
				["client_secret"] = options.ClientSecret!,
				["code_verifier"] = codeVerifier
			})
		};

		HttpClient client = httpClientFactory.CreateClient(HttpClientName);
		using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
		_ = response.EnsureSuccessStatusCode();

		await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
		GoogleTokenResponse? token = await JsonSerializer.DeserializeAsync<GoogleTokenResponse>(stream, cancellationToken: cancellationToken);

		return token ?? throw new SecurityTokenException("Google token response is empty.");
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
			throw new InvalidOperationException("Google OAuth is not configured.");
		}
	}

	private sealed record GoogleTokenResponse(
		[property: System.Text.Json.Serialization.JsonPropertyName("id_token")] string IdToken);
}
