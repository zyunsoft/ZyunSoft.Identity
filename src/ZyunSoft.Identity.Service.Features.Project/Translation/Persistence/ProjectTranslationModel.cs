using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Features.Project.Translation.Persistence;

/// <summary>
/// Модель перекладу проєкта для persistence-рівня.
/// </summary>
internal sealed record ProjectTranslationModel
{
	public long ProjectId { get; init; }

	public Language Language { get; init; }

	public string Name { get; init; } = string.Empty;

	public string Description { get; init; } = string.Empty;
}
