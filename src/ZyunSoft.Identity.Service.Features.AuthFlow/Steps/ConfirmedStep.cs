using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Steps;

/// <summary>
/// Flow підтверджено.
/// </summary>
public sealed record ConfirmedStep(
	UserId UserId,
	ProviderIdentity ProviderIdentity) : AuthFlowStep;
