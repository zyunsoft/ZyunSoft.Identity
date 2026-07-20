using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Steps;

/// <summary>
/// Підтверджений через Telegram QR результат автентифікації.
/// </summary>
public sealed record TelegramQrAuthenticationConfirmationStep(
	UserId UserId,
	ProviderIdentity ProviderIdentity) : AuthFlowStep;
