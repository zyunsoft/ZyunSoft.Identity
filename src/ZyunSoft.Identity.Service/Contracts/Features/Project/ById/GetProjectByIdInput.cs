namespace ZyunSoft.Identity.Service.Contracts.Features.Project.ById;

/// <summary>
/// Вхідні дані для отримання проєкта за внутрішнім ідентифікатором.
/// </summary>
/// <param name="Id">Внутрішній ідентифікатор проєкта.</param>
public sealed record GetProjectByIdInput(long Id);
