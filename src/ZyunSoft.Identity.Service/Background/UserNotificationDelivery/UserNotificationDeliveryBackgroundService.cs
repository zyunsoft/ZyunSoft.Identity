using ZyunSoft.Identity.Service.Features.User.Notifications.Delivery;
using ZyunSoft.Identity.Service.Workflows.UserNotifications;

using UserNotificationDeliveryRecord = ZyunSoft.Identity.Service.Features.User.Notifications.Delivery.UserNotificationDelivery;

namespace ZyunSoft.Identity.Service.Background.UserNotificationDelivery;

/// <summary>Періодично доставляє користувацькі сповіщення з outbox.</summary>
public sealed class UserNotificationDeliveryBackgroundService(
	IServiceScopeFactory serviceScopeFactory,
	ILogger<UserNotificationDeliveryBackgroundService> logger) : BackgroundService
{
	private static readonly Action<ILogger, Exception?> LogOutboxProcessingFailed = LoggerMessage.Define(
		LogLevel.Error,
		new EventId(1, nameof(LogOutboxProcessingFailed)),
		"Не вдалося обробити outbox користувацьких сповіщень.");
	private static readonly Action<ILogger, Guid, Exception?> LogDeliveryFailed = LoggerMessage.Define<Guid>(
		LogLevel.Warning,
		new EventId(2, nameof(LogDeliveryFailed)),
		"Не вдалося доставити користувацьке сповіщення {DeliveryId}.");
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
			UserNotificationDeliveryRepository repository = scope.ServiceProvider
				.GetRequiredService<UserNotificationDeliveryRepository>();
			ProcessUserNotificationDeliveryWorkflow workflow = scope.ServiceProvider
				.GetRequiredService<ProcessUserNotificationDeliveryWorkflow>();
			DateTimeOffset now = DateTimeOffset.UtcNow;
			await repository.DeleteExpiredAsync(now, cancellationToken);
			IReadOnlyCollection<UserNotificationDeliveryRecord> deliveries =
				await repository.ClaimDueAsync(now, now.Add(LeaseDuration), BatchSize, cancellationToken);

			foreach (UserNotificationDeliveryRecord delivery in deliveries)
			{
				UserNotificationDeliveryProcessingResult result = await workflow.ExecuteAsync(delivery, cancellationToken);
				if (result.IsFailed)
				{
					LogDeliveryFailed(logger, delivery.Id, result.Error);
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
