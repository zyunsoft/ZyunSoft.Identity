using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectFingerprint;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectName;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.RequiredProviders;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Projects;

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
			new ProjectId(model.Id),
			new ProjectExternalId(model.ExternalId),
			new ProjectName(model.Name),
			new UserId(model.OwnerId),
			new ProjectFingerprint(model.Fingerprint),
			new RequiredProviders((Provider)model.RequiredProviders));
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
			project.Name.Value,
			project.Fingerprint.Value,
			(long)project.RequiredProviders.Value);
	}
}
