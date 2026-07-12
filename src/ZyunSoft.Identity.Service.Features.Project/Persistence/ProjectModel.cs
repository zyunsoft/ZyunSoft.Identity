namespace ZyunSoft.Identity.Service.Features.Project.Persistence;

/// <summary>
/// Модель проєкта для persistence-рівня.
/// </summary>
internal sealed record ProjectModel : ProjectDataModel
{
	public long Id { get; init; }
}
