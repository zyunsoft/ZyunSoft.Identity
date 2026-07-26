using ZyunSoft.Identity.Service.Features.Project.AuthCompletion;
using ZyunSoft.Identity.Service.Features.Project.Description;
using ZyunSoft.Identity.Service.Features.Project.Name;
using ZyunSoft.Identity.Service.Features.Project.RequiredProviders;
using ZyunSoft.Identity.Service.Features.Project.Translation;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.SecretHash;

namespace ZyunSoft.Identity.Service.Features.Project;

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
	/// <param name="secretHash">Хеш секрету проєкта.</param>
	/// <param name="requiredProviders">Обов'язкові провайдери для проєкта.</param>
	/// <param name="authCompletion">Налаштування завершення авторизації для проєкта.</param>
	/// <returns>Новий агрегат проєкта.</returns>
	public static Project Create(
		Language language,
		ProjectName name,
		ProjectDescription description,
		UserId ownerId,
		SecretHash secretHash,
		ProjectRequiredProviders requiredProviders,
		ProjectAuthCompletion? authCompletion = null)
	{
		return new Project(
			new ProjectId(0),
			new ProjectData(
				ProjectExternalId.NewId(),
				ownerId,
				secretHash,
				requiredProviders,
				authCompletion ?? ProjectAuthCompletion.CreateDisabled(),
				[ProjectTranslation.Create(language, name, description)]));
	}
}
