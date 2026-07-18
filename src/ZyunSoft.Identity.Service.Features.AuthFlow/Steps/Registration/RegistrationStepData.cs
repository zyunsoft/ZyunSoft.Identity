using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Steps.Registration;

/// <summary>
/// Дані кроку реєстрації.
/// </summary>
public sealed record RegistrationStepData(Nickname Nickname);
