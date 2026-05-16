using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ExternalId;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Fingerprint;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Id;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Name;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.RequiredProviders;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.Id;

namespace ZyunSoft.Identity.Service.Domain.Project;

/// <summary>
/// Агрегат проєкта.
/// </summary>
public sealed class ProjectAggregate
{
	/// <summary>
	/// Внутрішній ідентифікатор проєкта.
	/// </summary>
	public ProjectIdVO Id { get; }

	/// <summary>
	/// Зовнішній UUID ідентифікатор проєкта.
	/// </summary>
	public ProjectExternalIdVO ExternalId { get; }

	/// <summary>
	/// Назва проєкта.
	/// </summary>
	public ProjectNameVO Name { get; private set; }

	/// <summary>
	/// Ідентифікатор власника проєкта.
	/// </summary>
	public UserIdVO OwnerId { get; private set; }

	/// <summary>
	/// Фінгерпрінт проєкта.
	/// </summary>
	public ProjectFingerprintVO Fingerprint { get; private set; }

	/// <summary>
	/// Обов'язкові провайдери для проєкта.
	/// </summary>
	public RequiredProvidersVO RequiredProviders { get; private set; }

	internal ProjectAggregate(
		ProjectIdVO id,
		ProjectExternalIdVO externalId,
		ProjectNameVO name,
		UserIdVO ownerId,
		ProjectFingerprintVO fingerprint,
		RequiredProvidersVO requiredProviders)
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
	ProjectNameVO name,
	UserIdVO ownerId,
	ProjectFingerprintVO fingerprint,
	RequiredProvidersVO requiredProviders)
	{
		return new ProjectAggregate(
			id: new ProjectIdVO(),
			ProjectExternalIdVO.NewId(),
			name,
			ownerId,
			fingerprint,
			requiredProviders);
	}

	/// <summary>
	/// Змінює назву проєкта.
	/// </summary>
	/// <param name="name">Нова назва проєкта.</param>
	public void Rename(ProjectNameVO name)
	{
		ArgumentNullException.ThrowIfNull(name);
		Name = name;
	}

	/// <summary>
	/// Змінює власника проєкта.
	/// </summary>
	/// <param name="ownerId">Новий власник проєкта.</param>
	public void ChangeOwner(UserIdVO ownerId)
	{
		ArgumentNullException.ThrowIfNull(ownerId);
		OwnerId = ownerId;
	}

	/// <summary>
	/// Оновлює фінгерпрінт проєкта.
	/// </summary>
	/// <param name="fingerprint">Новий фінгерпрінт проєкта.</param>
	public void UpdateFingerprint(ProjectFingerprintVO fingerprint)
	{
		ArgumentNullException.ThrowIfNull(fingerprint);
		Fingerprint = fingerprint;
	}

	/// <summary>
	/// Оновлює обов'язкові провайдери для проєкта.
	/// </summary>
	/// <param name="requiredProviders">Новий набір обов'язкових провайдерів.</param>
	public void UpdateRequiredProviders(RequiredProvidersVO requiredProviders)
	{
		ArgumentNullException.ThrowIfNull(requiredProviders);
		RequiredProviders = requiredProviders;
	}
}
