using ZyunSoft.Identity.Service.Features.User.DeletionDelivery;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserDeletionDelivery;

using UserDeletionDeliveryRecord = ZyunSoft.Identity.Service.Features.User.DeletionDelivery.UserDeletionDelivery;

namespace ZyunSoft.Identity.Service.Background.UserDeletionDelivery;

/// <summary>Періодично доставляє проєктам події видалення користувачів із outbox.</summary>
public sealed class UserDeletionDeliveryBackgroundService(
	IServiceScopeFactory serviceScopeFactory,
	ILogger<UserDeletionDeliveryBackgroundService> logger) : BackgroundService
{
	private static readonly Action<ILogger, Exception?> LogOutboxProcessingFailed = LoggerMessage.Define(
		LogLevel.Error,
		new EventId(1, nameof(LogOutboxProcessingFailed)),
		"Не вдалося обробити outbox видалення користувачів.");
	private static readonly Action<ILogger, Guid, Exception?> LogDeliveryFailed = LoggerMessage.Define<Guid>(
		LogLevel.Warning,
		new EventId(2, nameof(LogDeliveryFailed)),
		"Не вдалося доставити подію видалення користувача {UserId}.");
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
			UserDeletionDeliveryRepository repository = scope.ServiceProvider.GetRequiredService<UserDeletionDeliveryRepository>();
			ProcessUserDeletionDeliveryWorkflow workflow = scope.ServiceProvider.GetRequiredService<ProcessUserDeletionDeliveryWorkflow>();
			DateTimeOffset now = DateTimeOffset.UtcNow;
			await repository.DeleteExpiredAsync(now, cancellationToken);
			IReadOnlyCollection<UserDeletionDeliveryRecord> deliveries = await repository.ClaimDueAsync(now, now.Add(LeaseDuration), BatchSize, cancellationToken);

			foreach (UserDeletionDeliveryRecord delivery in deliveries)
			{
				UserDeletionDeliveryProcessingResult result = await workflow.ExecuteAsync(delivery, cancellationToken);
				if (result.IsFailed)
				{
					LogDeliveryFailed(logger, delivery.ExternalUserId, result.Error);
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
