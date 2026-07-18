using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Steps;

/// <summary>
/// Очікування підтвердження результату реєстрації.
/// </summary>
public sealed record RegistrationConfirmationStep(
	UserId UserId,
	Nickname Nickname,
	ProviderIdentity ProviderIdentity) : AuthFlowStep;
