namespace ZyunSoft.Identity.Service.Features.User.Notifications.Payloads;

/// <summary>Дані сповіщення про адресний запит на авторизацію.</summary>
public sealed record AuthorizationRequestReceivedNotificationPayload(
	Guid FlowId,
	string ProjectName,
	string? ProjectDescription,
	string IpAddress,
	DateTimeOffset CreatedAt);
