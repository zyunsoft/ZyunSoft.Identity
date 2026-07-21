using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Features.User.Notifications.Payloads;

/// <summary>Дані сповіщення про створення сесії.</summary>
public sealed record SessionCreatedNotificationPayload(
	Guid SessionId,
	string ProjectName,
	Provider Provider,
	string IpAddress,
	DateTimeOffset CreatedAt);
