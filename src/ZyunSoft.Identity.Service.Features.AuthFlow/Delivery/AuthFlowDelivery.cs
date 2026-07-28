using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Delivery;

/// <summary>Запис outbox доставки auth flow.</summary>
public sealed record AuthFlowDelivery(
	Guid Id,
	AuthFlowId FlowId,
	ProjectId ProjectId,
	string EventType,
	string? State,
	int AttemptCount,
	DateTimeOffset NextAttemptAt,
	DateTimeOffset ExpiresAt,
	string? LastError);
