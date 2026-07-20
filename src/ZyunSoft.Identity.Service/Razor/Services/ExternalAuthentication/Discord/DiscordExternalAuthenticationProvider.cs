using System.Net.Http.Headers;
using System.Text.Json;

using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication.Discord;

/// <summary>
/// Discord OAuth-провайдер.
/// </summary>
internal sealed class DiscordExternalAuthenticationProvider(
	IHttpClientFactory httpClientFactory,
	IOptions<DiscordAuthenticationOptions> options) : ExternalAuthenticationProvider
{
	private const string AuthorizationEndpoint = "https://discord.com/oauth2/authorize";
	private const string TokenEndpoint = "https://discord.com/api/v10/oauth2/token";
	private const string CurrentUserEndpoint = "https://discord.com/api/v10/users/@me";
	private const string HttpClientName = "DiscordExternalAuthentication";

	private readonly DiscordAuthenticationOptions options = options.Value;

	/// <inheritdoc />
	public override Provider Provider => Provider.Discord;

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
			["scope"] = "identify",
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

		DiscordTokenResponse token = await ExchangeCodeAsync(code, codeVerifier, callbackUri, cancellationToken);
		DiscordUserResponse user = await GetCurrentUserAsync(token.AccessToken, cancellationToken);

		return new ProviderIdentity(Provider, user.Id);
	}

	private async Task<DiscordTokenResponse> ExchangeCodeAsync(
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
				["code_verifier"] = codeVerifier
			})
		};

		var credentials = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{options.ClientId}:{options.ClientSecret}"));
		request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

		HttpClient client = httpClientFactory.CreateClient(HttpClientName);
		using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
		_ = response.EnsureSuccessStatusCode();

		await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
		DiscordTokenResponse? token = await JsonSerializer.DeserializeAsync<DiscordTokenResponse>(stream, cancellationToken: cancellationToken);

		return token ?? throw new JsonException("Discord token response is empty.");
	}

	private async Task<DiscordUserResponse> GetCurrentUserAsync(string accessToken, CancellationToken cancellationToken)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

		using HttpRequestMessage request = new(HttpMethod.Get, CurrentUserEndpoint);
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

		HttpClient client = httpClientFactory.CreateClient(HttpClientName);
		using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
		_ = response.EnsureSuccessStatusCode();

		await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
		DiscordUserResponse? user = await JsonSerializer.DeserializeAsync<DiscordUserResponse>(stream, cancellationToken: cancellationToken);

		return user ?? throw new JsonException("Discord user response is empty.");
	}

	private void EnsureConfigured()
	{
		if (!IsConfigured)
		{
			throw new InvalidOperationException("Discord OAuth is not configured.");
		}
	}

	private sealed record DiscordTokenResponse(
		[property: System.Text.Json.Serialization.JsonPropertyName("access_token")] string AccessToken);

	private sealed record DiscordUserResponse(
		[property: System.Text.Json.Serialization.JsonPropertyName("id")] string Id);
}
