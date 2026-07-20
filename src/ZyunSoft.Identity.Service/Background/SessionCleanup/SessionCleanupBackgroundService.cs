using ZyunSoft.Identity.Service.Features.Session;

namespace ZyunSoft.Identity.Service.Background.SessionCleanup;

/// <summary>Періодично видаляє збережені прострочені сесії.</summary>
public sealed class SessionCleanupBackgroundService(
	IServiceScopeFactory serviceScopeFactory,
	ILogger<SessionCleanupBackgroundService> logger) : BackgroundService
{
	private static readonly Action<ILogger, Exception?> LogSessionCleanupFailed = LoggerMessage.Define(
		LogLevel.Error,
		new EventId(1, nameof(LogSessionCleanupFailed)),
		"Не вдалося очистити прострочені сесії.");
	private static readonly TimeSpan CleanupInterval = TimeSpan.FromHours(1);

	/// <inheritdoc />
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		using PeriodicTimer timer = new(CleanupInterval);
		do
		{
			await CleanupAsync(stoppingToken);
		}
		while (await timer.WaitForNextTickAsync(stoppingToken));
	}

	private async Task CleanupAsync(CancellationToken cancellationToken)
	{
		try
		{
			using IServiceScope scope = serviceScopeFactory.CreateScope();
			SessionRepository sessionRepository = scope.ServiceProvider.GetRequiredService<SessionRepository>();
			await sessionRepository.DeleteExpiredAsync(DateTimeOffset.UtcNow, cancellationToken);
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
		}
		catch (Exception exception)
		{
			LogSessionCleanupFailed(logger, exception);
		}
	}
}
