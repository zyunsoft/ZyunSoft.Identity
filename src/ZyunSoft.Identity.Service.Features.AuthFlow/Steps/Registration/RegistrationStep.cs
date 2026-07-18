namespace ZyunSoft.Identity.Service.Features.AuthFlow.Steps.Registration;

/// <summary>
/// Очікування вибору провайдера для реєстрації.
/// </summary>
public sealed record RegistrationStep(RegistrationStepData Data) : AuthFlowStep;
