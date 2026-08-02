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

/// <summary>Створює надійне Telegram-сповіщення про адресний запит на авторизацію.</summary>
public sealed class EnqueueAuthorizationRequestReceivedNotificationWorkflow(
	UserNotificationSubscriptionRepository subscriptionRepository,
	UserNotificationDeliveryRepository deliveryRepository,
	JsonSerializerOptions jsonSerializerOptions)
{
	/// <summary>Додає сповіщення, якщо до облікового запису прив'язаний Telegram.</summary>
	public async Task ExecuteAsync(
		User user,
		Project project,
		AuthFlowAggregate flow,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(user);
		ArgumentNullException.ThrowIfNull(project);
		ArgumentNullException.ThrowIfNull(flow);
		if (!project.Data.AuthCompletion.SupportsBackgroundDelivery)
		{
			return;
		}

		if (user.Data.FindExternalAccount(Provider.Telegram) is null)
		{
			return;
		}
		var isSubscribed = (await subscriptionRepository.FindByUserIdAsync(user.Id, cancellationToken)).Any(subscription =>
			subscription.Channel == UserNotificationChannel.Telegram
			&& subscription.Type == UserNotificationType.AuthorizationRequestReceived);
		if (!isSubscribed)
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
		await deliveryRepository.EnqueueAsync(
			new UserNotificationDelivery(
				Guid.NewGuid(),
				user.Id,
				UserNotificationChannel.Telegram,
				UserNotificationType.AuthorizationRequestReceived,
				JsonSerializer.Serialize(payload, jsonSerializerOptions),
				0,
				now,
				now.AddDays(1),
				null),
			cancellationToken);
	}

}
