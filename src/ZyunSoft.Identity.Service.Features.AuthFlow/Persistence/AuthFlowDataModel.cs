namespace ZyunSoft.Identity.Service.Features.AuthFlow.Persistence;

/// <summary>Рядок таблиці auth flow.</summary>
internal sealed record AuthFlowDataModel(
	Guid Id,
	long ProjectId,
	long? TargetUserId,
	string IpAddress,
	string State,
	string Secret,
	DateTime CreatedAt,
	DateTime ExpiresAt,
	string StepType,
	string StepData);
