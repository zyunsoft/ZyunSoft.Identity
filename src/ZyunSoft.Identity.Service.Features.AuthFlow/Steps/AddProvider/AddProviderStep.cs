namespace ZyunSoft.Identity.Service.Features.AuthFlow.Steps.AddProvider;

/// <summary>
/// Очікування вибору провайдера для додавання до користувача.
/// </summary>
public sealed record AddProviderStep(AddProviderStepData Data) : AuthFlowStep;
