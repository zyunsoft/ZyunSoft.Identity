using ZyunSoft.Identity.Service.Features.User.TwoFactorDelivery;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserTwoFactorDelivery;

using UserTwoFactorDeliveryRecord = ZyunSoft.Identity.Service.Features.User.TwoFactorDelivery.UserTwoFactorAuthenticationChangedDelivery;

namespace ZyunSoft.Identity.Service.Background.UserTwoFactorAuthenticationChangedDelivery;

/// <summary>Періодично доставляє проєктам події зміни стану 2FA з outbox.</summary>
public sealed class UserTwoFactorAuthenticationChangedDeliveryBackgroundService(
	IServiceScopeFactory serviceScopeFactory,
	ILogger<UserTwoFactorAuthenticationChangedDeliveryBackgroundService> logger) : BackgroundService
{
	private static readonly Action<ILogger, Exception?> LogProcessingFailed = LoggerMessage.Define(LogLevel.Error, new EventId(1, nameof(LogProcessingFailed)), "Не вдалося обробити outbox зміни 2FA.");
	private static readonly Action<ILogger, Guid, Exception?> LogDeliveryFailed = LoggerMessage.Define<Guid>(LogLevel.Warning, new EventId(2, nameof(LogDeliveryFailed)), "Не вдалося доставити подію зміни 2FA користувача {UserId}.");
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
			UserTwoFactorAuthenticationChangedDeliveryRepository repository = scope.ServiceProvider.GetRequiredService<UserTwoFactorAuthenticationChangedDeliveryRepository>();
			ProcessUserTwoFactorAuthenticationChangedDeliveryWorkflow workflow = scope.ServiceProvider.GetRequiredService<ProcessUserTwoFactorAuthenticationChangedDeliveryWorkflow>();
			DateTimeOffset now = DateTimeOffset.UtcNow;
			await repository.DeleteExpiredAsync(now, cancellationToken);
			IReadOnlyCollection<UserTwoFactorDeliveryRecord> deliveries = await repository.ClaimDueAsync(now, now.Add(LeaseDuration), BatchSize, cancellationToken);
			foreach (UserTwoFactorDeliveryRecord delivery in deliveries)
			{
				ProcessingResult result = await workflow.ExecuteAsync(delivery, cancellationToken);
				if (result.IsFailed) { LogDeliveryFailed(logger, delivery.ExternalUserId, result.Error); }
			}
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
		catch (Exception exception) { LogProcessingFailed(logger, exception); }
	}
}
