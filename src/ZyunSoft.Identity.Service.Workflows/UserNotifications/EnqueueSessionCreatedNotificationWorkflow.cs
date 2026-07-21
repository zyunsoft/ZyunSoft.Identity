using System.Text.Json;

using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.User.Notifications;
using ZyunSoft.Identity.Service.Features.User.Notifications.Delivery;
using ZyunSoft.Identity.Service.Features.User.Notifications.Payloads;
using ZyunSoft.Identity.Service.SharedKernel.Enums;

using SessionAggregate = ZyunSoft.Identity.Service.Features.Session.Session;

namespace ZyunSoft.Identity.Service.Workflows.UserNotifications;

/// <summary>Створює канальні outbox-записи сповіщення про нову сесію.</summary>
public sealed class EnqueueSessionCreatedNotificationWorkflow(
	UserNotificationSubscriptionRepository subscriptionRepository,
	UserNotificationDeliveryRepository deliveryRepository,
	ProjectRepository projectRepository,
	JsonSerializerOptions jsonSerializerOptions)
{
	/// <summary>Додає сповіщення для всіх активних каналів користувача.</summary>
	public async Task ExecuteAsync(SessionAggregate session, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(session);
		IReadOnlyCollection<UserNotificationSubscription> subscriptions =
			await subscriptionRepository.FindByUserIdAsync(session.Data.UserId, cancellationToken);
		UserNotificationSubscription[] matchingSubscriptions = [.. subscriptions.Where(subscription =>
			subscription.Type == UserNotificationType.SessionCreated)];
		if (matchingSubscriptions.Length == 0)
		{
			return;
		}

		Project project = await projectRepository.GetByIdAsync(session.Data.ProjectId, cancellationToken);
		var projectName = project.Data.Translations
			.FirstOrDefault(translation => translation.Language == Language.Ukrainian)?.Name.Value
			?? project.Data.Translations.First().Name.Value;
		SessionCreatedNotificationPayload payload = new(
			session.Id.Value,
			projectName,
			session.Data.Provider,
			session.Data.IpAddress.ToString(),
			session.Data.CreatedAt);
		var serializedPayload = JsonSerializer.Serialize(payload, jsonSerializerOptions);
		DateTimeOffset now = DateTimeOffset.UtcNow;
		foreach (UserNotificationSubscription subscription in matchingSubscriptions)
		{
			await deliveryRepository.EnqueueAsync(
				new UserNotificationDelivery(
					Guid.NewGuid(),
					session.Data.UserId,
					subscription.Channel,
					UserNotificationType.SessionCreated,
					serializedPayload,
					0,
					now,
					now.AddDays(1),
					null),
				cancellationToken);
		}
	}
}
