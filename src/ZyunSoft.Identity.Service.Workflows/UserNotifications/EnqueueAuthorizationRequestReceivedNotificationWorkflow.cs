using System.Text.Json;

using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.Translation;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Notifications;
using ZyunSoft.Identity.Service.Features.User.Notifications.Delivery;
using ZyunSoft.Identity.Service.Features.User.Notifications.Payloads;
using ZyunSoft.Identity.Service.SharedKernel.Enums;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.UserNotifications;

/// <summary>Створює надійні сповіщення про адресний запит на авторизацію.</summary>
public sealed class EnqueueAuthorizationRequestReceivedNotificationWorkflow(
	UserNotificationSubscriptionRepository subscriptionRepository,
	UserNotificationDeliveryRepository deliveryRepository,
	JsonSerializerOptions jsonSerializerOptions)
{
	/// <summary>Додає сповіщення для всіх увімкнених каналів.</summary>
	public async Task ExecuteAsync(
		User user,
		Project project,
		AuthFlowAggregate flow,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(user);
		ArgumentNullException.ThrowIfNull(project);
		ArgumentNullException.ThrowIfNull(flow);
		// Не сповіщаємо користувача про адресний запит, доки він не має
		// всіх способів входу, які проєкт визначив обов'язковими.
		// Сам flow при цьому зберігається: його можна завершити іншим дозволеним шляхом,
		// а перевірка перед створенням сесії все одно виконується окремо.
		if (project.Data.RequiredProviders.HasAnyMissing(user.Data.ToProviderMask()))
		{
			return;
		}
		if (!project.Data.AuthCompletion.SupportsBackgroundDelivery)
		{
			return;
		}

		UserNotificationSubscription[] subscriptions = [.. (await subscriptionRepository.FindByUserIdAsync(user.Id, cancellationToken)).Where(subscription =>
			subscription.Type == UserNotificationType.AuthorizationRequestReceived)];
		if (subscriptions.Length == 0)
		{
			return;
		}

		ProjectTranslation translation = project.Data.Translations.FirstOrDefault(candidate => candidate.Language == Language.Ukrainian)
			?? project.Data.Translations.First();
		AuthorizationRequestReceivedNotificationPayload payload = new(
			flow.Id.Value,
			translation.Name.Value,
			translation.Description?.Value,
			flow.IpAddress.ToString(),
			flow.CreatedAt);
		DateTimeOffset now = DateTimeOffset.UtcNow;
		var serializedPayload = JsonSerializer.Serialize(payload, jsonSerializerOptions);
		foreach (UserNotificationSubscription subscription in subscriptions)
		{
			await deliveryRepository.EnqueueAsync(
				new UserNotificationDelivery(Guid.NewGuid(), user.Id, subscription.Channel,
					UserNotificationType.AuthorizationRequestReceived, serializedPayload, 0, now, now.AddDays(1), null),
				cancellationToken);
		}
	}

}
