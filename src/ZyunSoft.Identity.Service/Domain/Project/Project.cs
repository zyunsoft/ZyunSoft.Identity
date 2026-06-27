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

namespace ZyunSoft.Identity.Service.Domain.Project;

/// <summary>
/// Агрегат проєкта.
/// </summary>
public sealed class Project
{
	/// <summary>
	/// Внутрішній ідентифікатор проєкта.
	/// </summary>
	public ProjectId Id { get; }

	/// <summary>
	/// Вся змінна інформація проєкта.
	/// </summary>
	public ProjectData Data { get; }

	internal Project(ProjectId id, ProjectData data)
	{
		ArgumentNullException.ThrowIfNull(id);
		ArgumentNullException.ThrowIfNull(data);

		Id = id;
		Data = data;
	}

	/// <summary>
	/// Створює новий проєкт.
	/// </summary>
	/// <param name="language">Мова першого перекладу.</param>
	/// <param name="name">Назва проєкта для першого перекладу.</param>
	/// <param name="description">Опис проєкта для першого перекладу.</param>
	/// <param name="ownerId">Ідентифікатор власника проєкта.</param>
	/// <param name="fingerprint">Фінгерпрінт проєкта.</param>
	/// <param name="requiredProviders">Обов'язкові провайдери для проєкта.</param>
	/// <param name="authDelivery">Налаштування доставки результатів авторизації для проєкта.</param>
	/// <returns>Новий агрегат проєкта.</returns>
	public static Project Create(
		Language language,
		ProjectName name,
		ProjectDescription description,
		UserId ownerId,
		Fingerprint fingerprint,
		ProjectRequiredProviders requiredProviders,
		ProjectAuthDelivery? authDelivery = null)
	{
		return new Project(
			new ProjectId(0),
			new ProjectData(
				ProjectExternalId.NewId(),
				ownerId,
				fingerprint,
				requiredProviders,
				authDelivery ?? ProjectAuthDelivery.CreateDisabled(),
				[ProjectTranslation.Create(language, name, description)]));
	}
}
