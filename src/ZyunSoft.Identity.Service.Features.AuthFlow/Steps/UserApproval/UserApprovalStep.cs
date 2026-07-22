using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Steps.UserApproval;

/// <summary>
/// Очікування рішення конкретного користувача щодо авторизації у проєкті.
/// </summary>
public sealed record UserApprovalStep(UserId UserId) : AuthFlowStep;
