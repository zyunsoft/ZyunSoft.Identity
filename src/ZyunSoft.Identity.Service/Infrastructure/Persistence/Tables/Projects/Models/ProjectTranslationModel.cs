using ZyunSoft.Identity.Service.Domain.Shared.Enums;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Projects.Models;

/// <summary>
/// Модель перекладу проєкта для persistence-рівня.
/// </summary>
internal sealed record ProjectTranslationModel
{
	public Language Language { get; init; }

	public string Name { get; init; } = string.Empty;

	public string Description { get; init; } = string.Empty;
}
