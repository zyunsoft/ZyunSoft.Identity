using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery;
using ZyunSoft.Identity.Service.Domain.Project.Entities.Translation;
using ZyunSoft.Identity.Service.Domain.Project.Entities.Translation.Exceptions;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Description;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Name;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.RequiredProviders;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Fingerprint;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Domain.Project;

/// <summary>
/// Доменні дані проєкта.
/// </summary>
public sealed class ProjectData
{
	/// <summary>
	/// Зовнішній UUID ідентифікатор проєкта.
	/// </summary>
	public ProjectExternalId ExternalId { get; }

	/// <summary>
	/// Ідентифікатор власника проєкта.
	/// </summary>
	public UserId OwnerId { get; internal set; }

	/// <summary>
	/// Фінгерпрінт проєкта.
	/// </summary>
	public Fingerprint Fingerprint { get; internal set; }

	/// <summary>
	/// Обов'язкові провайдери для проєкта.
	/// </summary>
	public ProjectRequiredProviders RequiredProviders { get; internal set; }

	/// <summary>
	/// Налаштування доставки результатів авторизації для проєкта.
	/// </summary>
	public ProjectAuthDelivery AuthDelivery { get; internal set; }

	/// <summary>
	/// Локалізовані тексти проєкта.
	/// </summary>
	public IReadOnlyCollection<ProjectTranslation> Translations => TranslationsMutable.Values;
	internal Dictionary<Language, ProjectTranslation> TranslationsMutable { get; }

	internal ProjectData(
		ProjectExternalId externalId,
		UserId ownerId,
		Fingerprint fingerprint,
		ProjectRequiredProviders requiredProviders,
		ProjectAuthDelivery authDelivery,
		IEnumerable<ProjectTranslation> translations)
	{
		ArgumentNullException.ThrowIfNull(externalId);
		ArgumentNullException.ThrowIfNull(ownerId);
		ArgumentNullException.ThrowIfNull(fingerprint);
		ArgumentNullException.ThrowIfNull(requiredProviders);
		ArgumentNullException.ThrowIfNull(authDelivery);
		ArgumentNullException.ThrowIfNull(translations);

		TranslationsMutable = [];

		foreach (ProjectTranslation translation in translations)
		{
			ArgumentNullException.ThrowIfNull(translation);

			if (!TranslationsMutable.TryAdd(translation.Language, translation))
			{
				throw new ProjectTranslationDuplicateException(translation.Language);
			}
		}

		if (TranslationsMutable.Count == 0)
		{
			throw new ProjectTranslationRequiredException();
		}

		ExternalId = externalId;
		OwnerId = ownerId;
		Fingerprint = fingerprint;
		RequiredProviders = requiredProviders;
		AuthDelivery = authDelivery;
	}

	internal ProjectTranslation GetRequiredTranslation(Language language)
	{
		return TranslationsMutable.TryGetValue(language, out ProjectTranslation? translation)
			? translation
			: throw new ProjectTranslationNotFoundException(language);
	}

	/// <summary>
	/// Отримує назву проєкта для мови.
	/// </summary>
	public ProjectName GetName(Language language)
	{
		return GetRequiredTranslation(language).Name;
	}

	/// <summary>
	/// Отримує опис проєкта для мови.
	/// </summary>
	public ProjectDescription GetDescription(Language language)
	{
		return GetRequiredTranslation(language).Description;
	}

	/// <summary>
	/// Встановлює переклад проєкта.
	/// </summary>
	public void SetTranslation(Language language, ProjectName name, ProjectDescription description)
	{
		ArgumentNullException.ThrowIfNull(name);
		ArgumentNullException.ThrowIfNull(description);

		if (TranslationsMutable.TryGetValue(language, out ProjectTranslation? translation))
		{
			translation.Rename(name);
			translation.ChangeDescription(description);
			return;
		}

		TranslationsMutable.Add(language, ProjectTranslation.Create(language, name, description));
	}

	/// <summary>
	/// Змінює власника проєкта.
	/// </summary>
	public void ChangeOwner(UserId ownerId)
	{
		ArgumentNullException.ThrowIfNull(ownerId);
		OwnerId = ownerId;
	}

	/// <summary>
	/// Оновлює фінгерпрінт проєкта.
	/// </summary>
	public void UpdateFingerprint(Fingerprint fingerprint)
	{
		ArgumentNullException.ThrowIfNull(fingerprint);
		Fingerprint = fingerprint;
	}

	/// <summary>
	/// Оновлює обов'язкові провайдери для проєкта.
	/// </summary>
	public void UpdateRequiredProviders(ProjectRequiredProviders requiredProviders)
	{
		ArgumentNullException.ThrowIfNull(requiredProviders);
		RequiredProviders = requiredProviders;
	}
}
