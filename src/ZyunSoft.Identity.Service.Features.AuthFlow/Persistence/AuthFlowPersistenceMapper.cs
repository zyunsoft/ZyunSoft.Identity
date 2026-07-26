using System.Net;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Persistence;

/// <summary>Перетворює між рядком PostgreSQL та моделлю auth flow.</summary>
internal static class AuthFlowPersistenceMapper
{
	internal static AuthFlowDataModel ToDataModel(AuthFlowModel model)
	{
		ArgumentNullException.ThrowIfNull(model);
		return new AuthFlowDataModel(
			model.Id,
			model.ProjectId,
			model.TargetUserId,
			model.IpAddress.ToString(),
			model.State,
			model.Secret,
			model.CreatedAt.UtcDateTime,
			model.ExpiresAt.UtcDateTime,
			model.StepType,
			model.StepData);
	}

	internal static AuthFlowModel ToModel(AuthFlowDataModel model)
	{
		ArgumentNullException.ThrowIfNull(model);
		return new AuthFlowModel
		{
			Id = model.Id,
			ProjectId = model.ProjectId,
			TargetUserId = model.TargetUserId,
			IpAddress = IPAddress.Parse(model.IpAddress),
			State = model.State,
			Secret = model.Secret,
			CreatedAt = new DateTimeOffset(DateTime.SpecifyKind(model.CreatedAt, DateTimeKind.Utc)),
			ExpiresAt = new DateTimeOffset(DateTime.SpecifyKind(model.ExpiresAt, DateTimeKind.Utc)),
			StepType = model.StepType,
			StepData = model.StepData
		};
	}
}
