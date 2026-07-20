using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Steps;

/// <summary>
/// Очікування підтвердження результату авторизації цільовим проєктом.
/// </summary>
public sealed record ProjectConfirmationPendingStep(
	UserId UserId,
	ProviderIdentity ProviderIdentity) : AuthFlowStep;
