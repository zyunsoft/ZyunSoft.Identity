namespace ZyunSoft.Identity.Service.Contracts.Features.Project.ByExternalId;

/// <summary>
/// Вхідні дані для отримання проєкта за зовнішнім UUID ідентифікатором.
/// </summary>
/// <param name="ExternalId">Зовнішній UUID ідентифікатор проєкта.</param>
public sealed record GetProjectByExternalIdInput(Guid ExternalId);
