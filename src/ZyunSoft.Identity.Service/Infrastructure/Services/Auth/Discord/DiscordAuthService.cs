using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.Service.Application.Features.Auth.Services;
using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Infrastructure.Configuration.Discord;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.Auth.Discord;

/// <summary>
/// Discord OAuth service.
/// </summary>
public sealed class DiscordAuthService(
	IHttpContextAccessor httpContextAccessor,
	IHttpClientFactory httpClientFactory,
	IOptions<DiscordEnvironmentOptions> discordEnvironmentOptions) : IDiscordAuthService
{
	private const string DiscordAuthorizeEndpoint = "https://discord.com/api/oauth2/authorize";
	private const string DiscordTokenEndpoint = "https://discord.com/api/oauth2/token";
	private const string DiscordUserEndpoint = "https://discord.com/api/users/@me";

	/// <inheritdoc />
	public string BuildAuthorizeUrl(AuthFlow authFlow)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		var redirectUri = BuildRedirectUri();
		return QueryHelpers.AddQueryString(
			DiscordAuthorizeEndpoint,
				[
				new KeyValuePair<string, string?>("client_id", discordEnvironmentOptions.Value.ClientId),
				new KeyValuePair<string, string?>("response_type", "code"),
				new KeyValuePair<string, string?>("redirect_uri", redirectUri),
				new KeyValuePair<string, string?>("scope", "identify"),
				new KeyValuePair<string, string?>("state", authFlow.Id.Value.ToString("D"))
			]);
	}

	/// <inheritdoc />
	public async Task<string> GetProviderUserIdAsync(AuthFlow authFlow, string code, CancellationToken cancellationToken)
	{
		_ = authFlow;
		DiscordTokenResponse tokenResponse = await ExchangeAsync(code, cancellationToken);
		DiscordUserResponse discordUser = await GetUserAsync(tokenResponse.AccessToken, cancellationToken);

		return discordUser.Id;
	}

	private async Task<DiscordTokenResponse> ExchangeAsync(string code, CancellationToken cancellationToken)
	{
		HttpClient httpClient = httpClientFactory.CreateClient();
		using HttpRequestMessage request = new(HttpMethod.Post, DiscordTokenEndpoint)
		{
			Content = new FormUrlEncodedContent(
				[
					new KeyValuePair<string, string?>("client_id", discordEnvironmentOptions.Value.ClientId),
					new KeyValuePair<string, string?>("client_secret", discordEnvironmentOptions.Value.ClientSecret),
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
				$"Discord token exchange failed with status {(int)response.StatusCode}: {responseBody}");
		}

		await using Stream responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
		DiscordTokenResponse? tokenResponse = await JsonSerializer.DeserializeAsync<DiscordTokenResponse>(
			responseStream,
			cancellationToken: cancellationToken);

		return tokenResponse
			?? throw new InvalidOperationException("Discord token response is empty.");
	}

	private async Task<DiscordUserResponse> GetUserAsync(
		string accessToken,
		CancellationToken cancellationToken)
	{
		HttpClient httpClient = httpClientFactory.CreateClient();
		using HttpRequestMessage request = new(HttpMethod.Get, DiscordUserEndpoint);
		request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
			throw new InvalidOperationException(
				$"Discord user request failed with status {(int)response.StatusCode}: {responseBody}");
		}

		await using Stream responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
		DiscordUserResponse? discordUser = await JsonSerializer.DeserializeAsync<DiscordUserResponse>(
			responseStream,
			cancellationToken: cancellationToken);

		return discordUser
			?? throw new InvalidOperationException("Discord user response is empty.");
	}

	private string BuildRedirectUri()
	{
		ArgumentNullException.ThrowIfNull(httpContextAccessor.HttpContext);
		return $"https://{httpContextAccessor.HttpContext.Request.Host}/api/webhook/discord";
	}

	private sealed record DiscordTokenResponse(
		[property: JsonPropertyName("access_token")] string AccessToken,
		[property: JsonPropertyName("token_type")] string TokenType,
		[property: JsonPropertyName("expires_in")] int ExpiresIn,
		[property: JsonPropertyName("refresh_token")] string? RefreshToken,
		[property: JsonPropertyName("scope")] string Scope);

	private sealed record DiscordUserResponse(
		[property: JsonPropertyName("id")] string Id,
		[property: JsonPropertyName("username")] string Username);
}
