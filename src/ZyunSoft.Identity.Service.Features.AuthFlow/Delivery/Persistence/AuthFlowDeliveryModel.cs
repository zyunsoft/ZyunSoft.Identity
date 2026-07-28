namespace ZyunSoft.Identity.Service.Features.AuthFlow.Delivery.Persistence;

internal sealed record AuthFlowDeliveryModel(
	Guid Id,
	Guid FlowId,
	long ProjectId,
	string EventType,
	string? State,
	int AttemptCount,
	DateTime NextAttemptAt,
	DateTime ExpiresAt,
	string? LastError);
