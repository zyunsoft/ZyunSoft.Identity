namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects.Models;

/// <summary>
/// Модель проєкта для persistence-рівня.
/// </summary>
internal sealed record ProjectModel : ProjectDataModel
{
	public long Id { get; init; }
}
