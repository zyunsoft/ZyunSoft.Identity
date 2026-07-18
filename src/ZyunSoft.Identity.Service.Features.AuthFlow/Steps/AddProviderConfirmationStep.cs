using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Steps;

/// <summary>
/// Очікування підтвердження результату додавання провайдера.
/// </summary>
public sealed record AddProviderConfirmationStep(
	UserId UserId,
	ProviderIdentity ProviderIdentity) : AuthFlowStep;
