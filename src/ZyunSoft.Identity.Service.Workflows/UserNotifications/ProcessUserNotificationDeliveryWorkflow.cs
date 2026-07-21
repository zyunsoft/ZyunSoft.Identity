using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Notifications.Delivery;
using ZyunSoft.Identity.Service.Workflows.Delivery;

namespace ZyunSoft.Identity.Service.Workflows.UserNotifications;

/// <summary>Обробляє один outbox-запис користувацького сповіщення.</summary>
public sealed class ProcessUserNotificationDeliveryWorkflow(
	UserNotificationDeliveryRepository deliveryRepository,
	UserRepository userRepository,
	IEnumerable<UserNotificationSender> senders)
{
	/// <summary>Доставляє повідомлення або планує повторну спробу.</summary>
	public async Task<UserNotificationDeliveryProcessingResult> ExecuteAsync(
		UserNotificationDelivery delivery,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(delivery);
		try
		{
			User? user = await userRepository.FindByIdAsync(delivery.UserId, cancellationToken);
			if (user is null)
			{
				await deliveryRepository.DeleteAsync(delivery.Id, cancellationToken);
				return UserNotificationDeliveryProcessingResult.Completed;
			}

			UserNotificationSender sender = senders.SingleOrDefault(candidate => candidate.Channel == delivery.Channel)
				?? throw new InvalidOperationException($"Sender каналу {delivery.Channel} не зареєстровано.");
			await sender.SendAsync(user, delivery, cancellationToken);
			await deliveryRepository.DeleteAsync(delivery.Id, cancellationToken);
			return UserNotificationDeliveryProcessingResult.Completed;
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			DateTimeOffset nextAttemptAt = DateTimeOffset.UtcNow.Add(DeliveryRetryPolicy.GetDelay(delivery.AttemptCount));
			await deliveryRepository.ScheduleRetryAsync(
				delivery.Id,
				delivery.AttemptCount,
				nextAttemptAt,
				DeliveryRetryPolicy.FormatError(exception),
				cancellationToken);
			return new UserNotificationDeliveryProcessingResult(exception);
		}
	}
}

/// <summary>Результат обробки користувацького сповіщення.</summary>
public sealed record UserNotificationDeliveryProcessingResult(Exception? Error)
{
	/// <summary>Успішна обробка.</summary>
	public static UserNotificationDeliveryProcessingResult Completed { get; } = new((Exception?)null);

	/// <summary>Чи сталася помилка.</summary>
	public bool IsFailed => Error is not null;
}
