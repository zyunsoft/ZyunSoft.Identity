using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Steps;

/// <summary>
/// Очікування підтвердження результату автентифікації.
/// </summary>
public sealed record AuthenticationConfirmationStep(
	UserId UserId,
	ProviderIdentity ProviderIdentity) : AuthFlowStep;
