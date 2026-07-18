using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Steps.AddProvider;

/// <summary>
/// Дані кроку додавання провайдера.
/// </summary>
public sealed record AddProviderStepData(UserId UserId);
