using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Steps;

/// <summary>Цільовий проєкт створив сесію та завершив авторизацію.</summary>
public sealed record ProjectConfirmationCompletedStep(UserId UserId, ProviderIdentity ProviderIdentity) : AuthFlowStep;
