using ZyunSoft.Identity.Service.Features.User.NicknameDelivery;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserNicknameDelivery;

using UserNicknameChangedDeliveryRecord = ZyunSoft.Identity.Service.Features.User.NicknameDelivery.UserNicknameChangedDelivery;

namespace ZyunSoft.Identity.Service.Background.UserNicknameChangedDelivery;

/// <summary>Періодично доставляє проєктам події зміни нікнеймів із outbox.</summary>
public sealed class UserNicknameChangedDeliveryBackgroundService(
	IServiceScopeFactory serviceScopeFactory,
	ILogger<UserNicknameChangedDeliveryBackgroundService> logger) : BackgroundService
{
	private static readonly Action<ILogger, Exception?> LogOutboxProcessingFailed = LoggerMessage.Define(
		LogLevel.Error, new EventId(1, nameof(LogOutboxProcessingFailed)), "Не вдалося обробити outbox зміни нікнеймів.");
	private static readonly Action<ILogger, Guid, Exception?> LogDeliveryFailed = LoggerMessage.Define<Guid>(
		LogLevel.Warning, new EventId(2, nameof(LogDeliveryFailed)), "Не вдалося доставити подію зміни нікнейма користувача {UserId}.");
	private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(5);
	private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(1);
	private const int BatchSize = 50;

	/// <inheritdoc />
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		using PeriodicTimer timer = new(PollingInterval);
		do { await ProcessBatchAsync(stoppingToken); }
		while (await timer.WaitForNextTickAsync(stoppingToken));
	}

	private async Task ProcessBatchAsync(CancellationToken cancellationToken)
	{
		try
		{
			using IServiceScope scope = serviceScopeFactory.CreateScope();
			UserNicknameChangedDeliveryRepository repository = scope.ServiceProvider.GetRequiredService<UserNicknameChangedDeliveryRepository>();
			ProcessUserNicknameChangedDeliveryWorkflow workflow = scope.ServiceProvider.GetRequiredService<ProcessUserNicknameChangedDeliveryWorkflow>();
			DateTimeOffset now = DateTimeOffset.UtcNow;
			await repository.DeleteExpiredAsync(now, cancellationToken);
			IReadOnlyCollection<UserNicknameChangedDeliveryRecord> deliveries = await repository.ClaimDueAsync(now, now.Add(LeaseDuration), BatchSize, cancellationToken);
			foreach (UserNicknameChangedDeliveryRecord delivery in deliveries)
			{
				UserNicknameChangedDeliveryProcessingResult result = await workflow.ExecuteAsync(delivery, cancellationToken);
				if (result.IsFailed) { LogDeliveryFailed(logger, delivery.ExternalUserId, result.Error); }
			}
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
		catch (Exception exception) { LogOutboxProcessingFailed(logger, exception); }
	}
}
