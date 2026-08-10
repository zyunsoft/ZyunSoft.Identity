using System.Net.Http.Json;

namespace ZyunSoft.Identity.Service.Http.Discord;

/// <summary>Реєструє slash-команди Discord-застосунку.</summary>
internal sealed class DiscordBotCommandRegistrationService(
	IHttpClientFactory httpClientFactory,
	DiscordBotOptions options,
	ILogger<DiscordBotCommandRegistrationService> logger) : IHostedService
{
	public async Task StartAsync(CancellationToken cancellationToken)
	{
		if (!options.IsConfigured)
		{
			return;
		}

		HttpClient client = httpClientFactory.CreateClient("DiscordBot");
		client.DefaultRequestHeaders.Authorization = new("Bot", options.Token);
		using HttpResponseMessage response = await client.PutAsJsonAsync(
			$"applications/{options.ApplicationId}/commands",
			new[]
			{
				new
				{
					name = "logout_all_sessions",
					description = "Завершити всі активні сесії",
					name_localizations = new { uk = "завершити_всі_сесії" },
					description_localizations = new { uk = "Завершити всі активні сесії" }
				}
			},
			cancellationToken);

		if (!response.IsSuccessStatusCode)
		{
			logger.LogWarning("Не вдалося зареєструвати Discord slash-команду: HTTP {StatusCode}.", response.StatusCode);
		}
	}

	public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
