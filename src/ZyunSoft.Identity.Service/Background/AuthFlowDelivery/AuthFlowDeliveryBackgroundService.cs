using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Delivery;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Delivery;

using AuthFlowDeliveryRecord = ZyunSoft.Identity.Service.Features.AuthFlow.Delivery.AuthFlowDelivery;

namespace ZyunSoft.Identity.Service.Background.AuthFlowDelivery;

/// <summary>Періодично запускає обробку захоплених записів outbox auth flow.</summary>
public sealed class AuthFlowDeliveryBackgroundService(
	IServiceScopeFactory serviceScopeFactory,
	ILogger<AuthFlowDeliveryBackgroundService> logger) : BackgroundService
{
	private static readonly Action<ILogger, Exception?> LogOutboxProcessingFailed = LoggerMessage.Define(
		LogLevel.Error,
		new EventId(1, nameof(LogOutboxProcessingFailed)),
		"Не вдалося обробити outbox доставки auth flow.");
	private static readonly Action<ILogger, Guid, Exception?> LogDeliveryFailed = LoggerMessage.Define<Guid>(
		LogLevel.Warning,
		new EventId(2, nameof(LogDeliveryFailed)),
		"Не вдалося доставити auth flow {AuthFlowId}.");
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
			AuthFlowRepository authFlowRepository = scope.ServiceProvider.GetRequiredService<AuthFlowRepository>();
			AuthFlowDeliveryRepository repository = scope.ServiceProvider.GetRequiredService<AuthFlowDeliveryRepository>();
			ProcessProjectAuthenticationDeliveryWorkflow workflow = scope.ServiceProvider.GetRequiredService<ProcessProjectAuthenticationDeliveryWorkflow>();
			DateTimeOffset now = DateTimeOffset.UtcNow;
			await authFlowRepository.DeleteExpiredAsync(now, cancellationToken);
			await repository.DeleteExpiredAsync(now, cancellationToken);
			IReadOnlyCollection<AuthFlowDeliveryRecord> deliveries = await repository.ClaimDueAsync(
				now,
				now.Add(LeaseDuration),
				BatchSize,
				cancellationToken);

			foreach (AuthFlowDeliveryRecord delivery in deliveries)
			{
				ProjectAuthenticationDeliveryProcessingResult result = await workflow.ExecuteAsync(delivery, cancellationToken);
				if (result.IsFailed)
				{
					LogDeliveryFailed(logger, delivery.FlowId.Value, result.Error);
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
