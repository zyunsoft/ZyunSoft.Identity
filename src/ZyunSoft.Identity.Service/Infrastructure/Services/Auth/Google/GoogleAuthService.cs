using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using ZyunSoft.Identity.Service.Application.Features.Auth.Services;
using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Infrastructure.Configuration.Google;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.Auth.Google;

/// <summary>
/// Google OAuth service.
/// </summary>
public sealed class GoogleAuthService(
	IHttpContextAccessor httpContextAccessor,
	IHttpClientFactory httpClientFactory,
	IOptions<GoogleEnvironmentOptions> googleEnvironmentOptions) : IGoogleAuthService
{
	private const string GoogleAuthorizeEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
	private const string GoogleTokenEndpoint = "https://oauth2.googleapis.com/token";
	private const string GoogleOpenIdConfigurationEndpoint = "https://accounts.google.com/.well-known/openid-configuration";

	/// <inheritdoc />
	public string BuildAuthorizeUrl(AuthFlow authFlow)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		var redirectUri = BuildRedirectUri();
		return QueryHelpers.AddQueryString(
			GoogleAuthorizeEndpoint,
			[
				new KeyValuePair<string, string?>("client_id", googleEnvironmentOptions.Value.ClientId),
				new KeyValuePair<string, string?>("response_type", "code"),
				new KeyValuePair<string, string?>("redirect_uri", redirectUri),
				new KeyValuePair<string, string?>("scope", "openid email profile"),
				new KeyValuePair<string, string?>("state", authFlow.Id.Value.ToString("D"))
			]);
	}

	/// <inheritdoc />
	public async Task<string> GetProviderUserIdAsync(AuthFlow authFlow, string code, CancellationToken cancellationToken)
	{
		_ = authFlow;

		GoogleTokenResponse tokenResponse = await ExchangeAsync(code, cancellationToken);
		OpenIdConfiguration configuration = await GetConfigurationAsync(cancellationToken);
		return await ValidateTokenAsync(tokenResponse.IdToken, configuration, cancellationToken);
	}

	private async Task<GoogleTokenResponse> ExchangeAsync(string code, CancellationToken cancellationToken)
	{
		HttpClient httpClient = httpClientFactory.CreateClient();
		using HttpRequestMessage request = new(HttpMethod.Post, GoogleTokenEndpoint)
		{
			Content = new FormUrlEncodedContent(
				[
					new KeyValuePair<string, string?>("client_id", googleEnvironmentOptions.Value.ClientId),
					new KeyValuePair<string, string?>("client_secret", googleEnvironmentOptions.Value.ClientSecret),
					new KeyValuePair<string, string?>("grant_type", "authorization_code"),
					new KeyValuePair<string, string?>("code", code),
					new KeyValuePair<string, string?>("redirect_uri", BuildRedirectUri())
				])
		};

		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
			throw new InvalidOperationException(
				$"Google token exchange failed with status {(int)response.StatusCode}: {responseBody}");
		}

		await using Stream responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
		GoogleTokenResponse? tokenResponse = await JsonSerializer.DeserializeAsync<GoogleTokenResponse>(
			responseStream,
			cancellationToken: cancellationToken);

		return tokenResponse
			?? throw new InvalidOperationException("Google token response is empty.");
	}

	private async Task<OpenIdConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
	{
		HttpClient httpClient = httpClientFactory.CreateClient();
		using HttpResponseMessage response = await httpClient.GetAsync(GoogleOpenIdConfigurationEndpoint, cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
			throw new InvalidOperationException(
				$"Google OpenID configuration request failed with status {(int)response.StatusCode}: {responseBody}");
		}

		await using Stream responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
		OpenIdConfiguration? configuration = await JsonSerializer.DeserializeAsync<OpenIdConfiguration>(
			responseStream,
			cancellationToken: cancellationToken);

		return configuration
			?? throw new InvalidOperationException("Google OpenID configuration is empty.");
	}

	private async Task<string> ValidateTokenAsync(
		string idToken,
		OpenIdConfiguration configuration,
		CancellationToken cancellationToken)
	{
		HttpClient httpClient = httpClientFactory.CreateClient();
		using HttpResponseMessage response = await httpClient.GetAsync(configuration.JwksUri, cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
			throw new InvalidOperationException(
				$"Google JWKS request failed with status {(int)response.StatusCode}: {responseBody}");
		}

		await using Stream responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
		using StreamReader reader = new(responseStream, Encoding.UTF8);
		var jwksJson = await reader.ReadToEndAsync(cancellationToken);
		JsonWebKeySet jwks = new(jwksJson);

		TokenValidationParameters validationParameters = new()
		{
			ValidIssuer = configuration.Issuer,
			ValidAudience = googleEnvironmentOptions.Value.ClientId,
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
			throw new InvalidOperationException("Google id token is invalid.");
		}

		var subject = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
		if (string.IsNullOrWhiteSpace(subject))
		{
			subject = jwtToken.Subject;
		}

		return !string.IsNullOrWhiteSpace(subject)
			? subject
			: throw new InvalidOperationException("Google subject is missing.");
	}

	private string BuildRedirectUri()
	{
		ArgumentNullException.ThrowIfNull(httpContextAccessor.HttpContext);
		return $"https://{httpContextAccessor.HttpContext.Request.Host}/api/webhook/google";
	}

	private sealed record GoogleTokenResponse(
		[property: JsonPropertyName("access_token")] string AccessToken,
		[property: JsonPropertyName("expires_in")] int ExpiresIn,
		[property: JsonPropertyName("id_token")] string IdToken,
		[property: JsonPropertyName("scope")] string Scope,
		[property: JsonPropertyName("token_type")] string TokenType,
		[property: JsonPropertyName("refresh_token")] string? RefreshToken);

	private sealed record OpenIdConfiguration(
		[property: JsonPropertyName("issuer")] string Issuer,
		[property: JsonPropertyName("jwks_uri")] string JwksUri);
}
