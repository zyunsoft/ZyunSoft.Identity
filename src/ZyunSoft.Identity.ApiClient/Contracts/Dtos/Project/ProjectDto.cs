namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.Project;

/// <summary>
/// Дані проєкта.
/// </summary>
/// <param name="Id">Внутрішній ідентифікатор проєкта.</param>
/// <param name="ExternalId">Зовнішній UUID ідентифікатор проєкта.</param>
/// <param name="OwnerId">Внутрішній ідентифікатор користувача-власника проєкта.</param>
/// <param name="Name">Назва проєкта.</param>
/// <param name="Description">Опис проєкта.</param>
/// <param name="RequiredProviders">Обов'язкові провайдери аутентифікації у числовому flags-форматі.</param>
public sealed record ProjectDto(long Id, Guid ExternalId, long OwnerId, string Name, string Description, long RequiredProviders);
