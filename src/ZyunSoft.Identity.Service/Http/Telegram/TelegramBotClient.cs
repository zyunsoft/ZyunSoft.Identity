namespace ZyunSoft.Identity.Service.Http.Telegram;

/// <summary>Мінімальний клієнт Telegram Bot API.</summary>
public sealed class TelegramBotClient(
	IHttpClientFactory httpClientFactory,
	TelegramBotOptions options)
{
	private const string HttpClientName = "TelegramBot";
	private static readonly string[] AllowedUpdates = ["message"];

	/// <summary>Налаштовує webhook для поточного бота.</summary>
	public async Task SetWebhookAsync(CancellationToken cancellationToken = default)
	{
		if (!options.IsConfigured)
		{
			return;
		}

		await SendAsync(
			"setWebhook",
			new
			{
				url = options.GetWebhookUri().AbsoluteUri,
				secret_token = options.GetWebhookSecret(),
				allowed_updates = AllowedUpdates
			},
			cancellationToken);
		await SendAsync(
			"setChatMenuButton",
			new
			{
				menu_button = new
				{
					type = "web_app",
					text = "Сканувати QR",
					web_app = new { url = options.GetWebAppUri().AbsoluteUri }
				}
			},
			cancellationToken);
	}

	/// <summary>Надсилає коротке пояснення після команди старту.</summary>
	public async Task SendWelcomeMessageAsync(long chatId, CancellationToken cancellationToken = default)
	{
		if (!options.IsConfigured)
		{
			return;
		}

		await SendAsync(
			"sendMessage",
			new
			{
				chat_id = chatId,
				text = "Відкрийте «Сканувати QR» у меню біля поля введення, щоб підтвердити вхід.",
				reply_markup = new { remove_keyboard = true }
			},
			cancellationToken);
	}

	private async Task SendAsync(string method, object body, CancellationToken cancellationToken)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(options.Token);
		HttpClient client = httpClientFactory.CreateClient(HttpClientName);
		using HttpResponseMessage response = await client.PostAsJsonAsync(
			$"/bot{options.Token}/{method}",
			body,
			cancellationToken);
		_ = response.EnsureSuccessStatusCode();
	}
}
