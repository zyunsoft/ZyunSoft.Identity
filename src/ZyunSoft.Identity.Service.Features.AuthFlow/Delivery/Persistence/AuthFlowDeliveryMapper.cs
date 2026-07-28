using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Delivery.Persistence;

internal static class AuthFlowDeliveryMapper
{
	internal static AuthFlowDeliveryModel ToModel(AuthFlowDelivery delivery)
	{
		return new(
			delivery.Id,
			delivery.FlowId.Value,
			delivery.ProjectId.Value,
			delivery.EventType,
			delivery.State,
			delivery.AttemptCount,
			delivery.NextAttemptAt.UtcDateTime,
			delivery.ExpiresAt.UtcDateTime,
			delivery.LastError);
	}

	internal static AuthFlowDelivery ToDomain(AuthFlowDeliveryModel model)
	{
		return new(
			model.Id,
			new AuthFlowId(model.FlowId),
			new ProjectId(model.ProjectId),
			model.EventType,
			model.State,
			model.AttemptCount,
			new DateTimeOffset(DateTime.SpecifyKind(model.NextAttemptAt, DateTimeKind.Utc)),
			new DateTimeOffset(DateTime.SpecifyKind(model.ExpiresAt, DateTimeKind.Utc)),
			model.LastError);
	}
}
