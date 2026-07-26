using ZyunSoft.Identity.Service.Features.Project.AuthCompletion;
using ZyunSoft.Identity.Service.Features.Project.Description;
using ZyunSoft.Identity.Service.Features.Project.Name;
using ZyunSoft.Identity.Service.Features.Project.RequiredProviders;
using ZyunSoft.Identity.Service.Features.Project.Translation;
using ZyunSoft.Identity.Service.Features.Project.Translation.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.SecretHash;

namespace ZyunSoft.Identity.Service.Features.Project;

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
	/// Хеш секрету проєкта.
	/// </summary>
	public SecretHash SecretHash { get; internal set; }

	/// <summary>
	/// Обов'язкові провайдери для проєкта.
	/// </summary>
	public ProjectRequiredProviders RequiredProviders { get; internal set; }

	/// <summary>
	/// Налаштування завершення успішної авторизації для проєкта.
	/// </summary>
	public ProjectAuthCompletion AuthCompletion { get; internal set; }

	/// <summary>
	/// Локалізовані тексти проєкта.
	/// </summary>
	public IReadOnlyCollection<ProjectTranslation> Translations => TranslationsMutable.Values;
	internal Dictionary<Language, ProjectTranslation> TranslationsMutable { get; }

	internal ProjectData(
		ProjectExternalId externalId,
		UserId ownerId,
		SecretHash secretHash,
		ProjectRequiredProviders requiredProviders,
		ProjectAuthCompletion authCompletion,
		IEnumerable<ProjectTranslation> translations)
	{
		ArgumentNullException.ThrowIfNull(externalId);
		ArgumentNullException.ThrowIfNull(ownerId);
		ArgumentNullException.ThrowIfNull(secretHash);
		ArgumentNullException.ThrowIfNull(requiredProviders);
		ArgumentNullException.ThrowIfNull(authCompletion);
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
		SecretHash = secretHash;
		RequiredProviders = requiredProviders;
		AuthCompletion = authCompletion;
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
	/// Видаляє переклад проєкта.
	/// </summary>
	/// <param name="language">Мова перекладу.</param>
	/// <returns>True, якщо переклад існував і був видалений.</returns>
	/// <exception cref="ProjectTranslationRequiredException">Виникає, коли намагаються видалити останній переклад.</exception>
	public bool RemoveTranslation(Language language)
	{
		if (!TranslationsMutable.ContainsKey(language))
		{
			return false;
		}

		if (TranslationsMutable.Count == 1)
		{
			throw new ProjectTranslationRequiredException();
		}

		return TranslationsMutable.Remove(language);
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
	/// Оновлює хеш секрету проєкта.
	/// </summary>
	public void UpdateSecretHash(SecretHash secretHash)
	{
		ArgumentNullException.ThrowIfNull(secretHash);
		SecretHash = secretHash;
	}

	/// <summary>
	/// Оновлює обов'язкові провайдери для проєкта.
	/// </summary>
	public void UpdateRequiredProviders(ProjectRequiredProviders requiredProviders)
	{
		ArgumentNullException.ThrowIfNull(requiredProviders);
		RequiredProviders = requiredProviders;
	}

	/// <summary>
	/// Оновлює налаштування завершення авторизації.
	/// </summary>
	/// <param name="authCompletion">Нові налаштування завершення.</param>
	public void UpdateAuthCompletion(ProjectAuthCompletion authCompletion)
	{
		ArgumentNullException.ThrowIfNull(authCompletion);
		AuthCompletion = authCompletion;
	}
}
