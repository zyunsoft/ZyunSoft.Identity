using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Features.User.Notifications.Payloads;

/// <summary>Дані сповіщення про зміну способу входу.</summary>
public sealed record ProviderChangedNotificationPayload(
	Provider Provider,
	UserNotificationType Type,
	DateTimeOffset OccurredAt,
	string? ProviderId = null);
