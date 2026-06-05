using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery;
using ZyunSoft.Identity.Service.Domain.Project.Entities.Translation;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Description;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Name;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.RequiredProviders;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Fingerprint;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Projects;

/// <summary>
/// Мапер між persistence DTO та доменним агрегатом проєкта.
/// </summary>
internal static class ProjectMapper
{
	/// <summary>
	/// Перетворює модель з БД у доменний агрегат.
	/// </summary>
	/// <param name="model">Модель з БД.</param>
	/// <returns>Доменний агрегат проєкта.</returns>
	internal static ProjectAggregate ToDomain(ProjectModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return new ProjectAggregate(
			new ProjectIdVO(model.Id),
			new ProjectExternalIdVO(model.ExternalId),
			new UserIdVO(model.OwnerId),
			new FingerprintVO(model.Fingerprint),
			new ProjectRequiredProvidersVO((Provider)model.RequiredProviders),
			ProjectAuthDeliveryEntity.CreateDisabled(),
			[
				ProjectTranslationEntity.Create(
					Language.Ukrainian,
					new ProjectNameVO(model.Name),
					new ProjectDescriptionVO(model.Description))
			]);
	}

	/// <summary>
	/// Перетворює доменний агрегат у модель для збереження.
	/// </summary>
	/// <param name="project">Доменний агрегат проєкта.</param>
	/// <returns>Модель для БД.</returns>
	internal static ProjectModel ToModel(ProjectAggregate project)
	{
		ArgumentNullException.ThrowIfNull(project);

		return new ProjectModel(
			project.Id.Value,
			project.ExternalId.Value,
			project.OwnerId.Value,
			project.GetName(Language.Ukrainian).Value,
			project.GetDescription(Language.Ukrainian).Value,
			project.Fingerprint.Value,
			(long)project.RequiredProviders.Value);
	}
}
