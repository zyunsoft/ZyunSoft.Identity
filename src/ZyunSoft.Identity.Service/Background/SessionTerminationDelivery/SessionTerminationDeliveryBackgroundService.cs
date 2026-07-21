using ZyunSoft.Identity.Service.Features.Session.Delivery;
using ZyunSoft.Identity.Service.Workflows.SessionManagement;

using SessionTerminationDeliveryRecord = ZyunSoft.Identity.Service.Features.Session.Delivery.SessionTerminationDelivery;

namespace ZyunSoft.Identity.Service.Background.SessionTerminationDelivery;

/// <summary>Періодично доставляє події завершення сесій із outbox.</summary>
public sealed class SessionTerminationDeliveryBackgroundService(
	IServiceScopeFactory serviceScopeFactory,
	ILogger<SessionTerminationDeliveryBackgroundService> logger) : BackgroundService
{
	private static readonly Action<ILogger, Exception?> LogOutboxProcessingFailed = LoggerMessage.Define(
		LogLevel.Error,
		new EventId(1, nameof(LogOutboxProcessingFailed)),
		"Не вдалося обробити outbox завершення сесій.");
	private static readonly Action<ILogger, Guid, Exception?> LogDeliveryFailed = LoggerMessage.Define<Guid>(
		LogLevel.Warning,
		new EventId(2, nameof(LogDeliveryFailed)),
		"Не вдалося доставити завершення сесії {SessionId}.");
	private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(5);
	private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(1);
	private const int BatchSize = 50;

	/// <inheritdoc />
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		using PeriodicTimer timer = new(PollingInterval);
		do
		{
			await ProcessBatchAsync(stoppingToken);
		}
		while (await timer.WaitForNextTickAsync(stoppingToken));
	}

	private async Task ProcessBatchAsync(CancellationToken cancellationToken)
	{
		try
		{
			using IServiceScope scope = serviceScopeFactory.CreateScope();
			SessionTerminationDeliveryRepository repository = scope.ServiceProvider.GetRequiredService<SessionTerminationDeliveryRepository>();
			ProcessSessionTerminationDeliveryWorkflow workflow = scope.ServiceProvider.GetRequiredService<ProcessSessionTerminationDeliveryWorkflow>();
			DateTimeOffset now = DateTimeOffset.UtcNow;
			await repository.DeleteExpiredAsync(now, cancellationToken);
			IReadOnlyCollection<SessionTerminationDeliveryRecord> deliveries = await repository.ClaimDueAsync(
				now,
				now.Add(LeaseDuration),
				BatchSize,
				cancellationToken);

			foreach (SessionTerminationDeliveryRecord delivery in deliveries)
			{
				SessionTerminationDeliveryProcessingResult result = await workflow.ExecuteAsync(delivery, cancellationToken);
				if (result.IsFailed)
				{
					LogDeliveryFailed(logger, delivery.SessionId.Value, result.Error);
				}
			}
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
		}
		catch (Exception exception)
		{
			LogOutboxProcessingFailed(logger, exception);
		}
	}
}
