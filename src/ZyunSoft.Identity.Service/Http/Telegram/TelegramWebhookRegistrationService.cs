namespace ZyunSoft.Identity.Service.Http.Telegram;

/// <summary>Реєструє webhook Telegram-бота після запуску застосунку.</summary>
internal sealed class TelegramWebhookRegistrationService(
	TelegramBotClient telegramBotClient,
	ILogger<TelegramWebhookRegistrationService> logger) : BackgroundService
{
	private static readonly Action<ILogger, Exception?> LogRegistrationFailed = LoggerMessage.Define(
		LogLevel.Error,
		new EventId(1, nameof(LogRegistrationFailed)),
		"Не вдалося зареєструвати Telegram webhook.");

	/// <inheritdoc />
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			try
			{
				await telegramBotClient.SetWebhookAsync(stoppingToken);
				return;
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				return;
			}
			catch (Exception exception)
			{
				LogRegistrationFailed(logger, exception);
				await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
			}
		}
	}
}
