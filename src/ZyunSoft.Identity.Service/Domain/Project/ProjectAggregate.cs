using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectFingerprint;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectName;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.RequiredProviders;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Domain.Project;

/// <summary>
/// Агрегат проєкта.
/// </summary>
public sealed class ProjectAggregate
{
	/// <summary>
	/// Внутрішній ідентифікатор проєкта.
	/// </summary>
	public ProjectId Id { get; }

	/// <summary>
	/// Зовнішній UUID ідентифікатор проєкта.
	/// </summary>
	public ProjectExternalId ExternalId { get; }

	/// <summary>
	/// Назва проєкта.
	/// </summary>
	public ProjectName Name { get; private set; }

	/// <summary>
	/// Ідентифікатор власника проєкта.
	/// </summary>
	public UserId OwnerId { get; private set; }

	/// <summary>
	/// Фінгерпрінт проєкта.
	/// </summary>
	public ProjectFingerprint Fingerprint { get; private set; }

	/// <summary>
	/// Обов'язкові провайдери для проєкта.
	/// </summary>
	public RequiredProviders RequiredProviders { get; private set; }

	internal ProjectAggregate(
		ProjectId id,
		ProjectExternalId externalId,
		ProjectName name,
		UserId ownerId,
		ProjectFingerprint fingerprint,
		RequiredProviders requiredProviders)
	{
		ArgumentNullException.ThrowIfNull(id);
		ArgumentNullException.ThrowIfNull(externalId);
		ArgumentNullException.ThrowIfNull(name);
		ArgumentNullException.ThrowIfNull(ownerId);
		ArgumentNullException.ThrowIfNull(fingerprint);
		ArgumentNullException.ThrowIfNull(requiredProviders);

		Id = id;
		ExternalId = externalId;
		Name = name;
		OwnerId = ownerId;
		Fingerprint = fingerprint;
		RequiredProviders = requiredProviders;
	}

	/// <summary>
	/// Створює новий проєкт.
	/// </summary>
	/// <param name="name">Назва проєкта.</param>
	/// <param name="ownerId">Ідентифікатор власника проєкта.</param>
	/// <param name="fingerprint">Фінгерпрінт проєкта.</param>
	/// <param name="requiredProviders">Обов'язкові провайдери для проєкта.</param>
	/// <returns>Новий агрегат проєкта.</returns>
	public static ProjectAggregate Create(
		ProjectName name,
		UserId ownerId,
		ProjectFingerprint fingerprint,
		RequiredProviders requiredProviders)
	{
		return new ProjectAggregate(
			id: new ProjectId(),
			ProjectExternalId.NewId(),
			name,
			ownerId,
			fingerprint,
			requiredProviders);
	}

	/// <summary>
	/// Змінює назву проєкта.
	/// </summary>
	/// <param name="name">Нова назва проєкта.</param>
	public void Rename(ProjectName name)
	{
		ArgumentNullException.ThrowIfNull(name);
		Name = name;
	}

	/// <summary>
	/// Змінює власника проєкта.
	/// </summary>
	/// <param name="ownerId">Новий власник проєкта.</param>
	public void ChangeOwner(UserId ownerId)
	{
		ArgumentNullException.ThrowIfNull(ownerId);
		OwnerId = ownerId;
	}

	/// <summary>
	/// Оновлює фінгерпрінт проєкта.
	/// </summary>
	/// <param name="fingerprint">Новий фінгерпрінт проєкта.</param>
	public void UpdateFingerprint(ProjectFingerprint fingerprint)
	{
		ArgumentNullException.ThrowIfNull(fingerprint);
		Fingerprint = fingerprint;
	}

	/// <summary>
	/// Оновлює обов'язкові провайдери для проєкта.
	/// </summary>
	/// <param name="requiredProviders">Новий набір обов'язкових провайдерів.</param>
	public void UpdateRequiredProviders(RequiredProviders requiredProviders)
	{
		ArgumentNullException.ThrowIfNull(requiredProviders);
		RequiredProviders = requiredProviders;
	}
}
