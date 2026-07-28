using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Lifecycle;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Background.AuthFlowCleanup;

/// <summary>Періодично видаляє збережені прострочені auth flow.</summary>
public sealed class AuthFlowCleanupBackgroundService(
	IServiceScopeFactory serviceScopeFactory,
	ILogger<AuthFlowCleanupBackgroundService> logger) : BackgroundService
{
	private static readonly Action<ILogger, Exception?> LogAuthFlowCleanupFailed = LoggerMessage.Define(
		LogLevel.Error,
		new EventId(1, nameof(LogAuthFlowCleanupFailed)),
		"Не вдалося очистити прострочені auth flow.");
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
			AuthFlowRepository authFlowRepository = scope.ServiceProvider.GetRequiredService<AuthFlowRepository>();
			ExpireAuthFlowWorkflow expireAuthFlowWorkflow = scope.ServiceProvider.GetRequiredService<ExpireAuthFlowWorkflow>();
			IReadOnlyCollection<AuthFlowAggregate> expiredFlows = await authFlowRepository.GetExpiredAsync(DateTimeOffset.UtcNow, cancellationToken);
			foreach (AuthFlowAggregate flow in expiredFlows)
			{
				await expireAuthFlowWorkflow.ExecuteAsync(flow, cancellationToken);
			}
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
		}
		catch (Exception exception)
		{
			LogAuthFlowCleanupFailed(logger, exception);
		}
	}
}
