namespace ZyunSoft.Identity.Service.Features.AuthFlow.Delivery.Persistence;

internal sealed record AuthFlowDeliveryModel(
	Guid Id,
	Guid FlowId,
	long ProjectId,
	int AttemptCount,
	DateTime NextAttemptAt,
	DateTime ExpiresAt,
	string? LastError);
