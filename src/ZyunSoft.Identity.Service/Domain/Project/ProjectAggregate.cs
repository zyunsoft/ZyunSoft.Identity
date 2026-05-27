using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery;
using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Broker;
using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Webhook;
using ZyunSoft.Identity.Service.Domain.Project.Entities.Translation;
using ZyunSoft.Identity.Service.Domain.Project.Entities.Translation.Exceptions;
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
public sealed class ProjectAggregate
{
	private readonly List<ProjectTranslationEntity> _translations;

	/// <summary>
	/// Внутрішній ідентифікатор проєкта.
	/// </summary>
	public ProjectIdVO Id { get; }

	/// <summary>
	/// Зовнішній UUID ідентифікатор проєкта.
	/// </summary>
	public ProjectExternalIdVO ExternalId { get; }

	/// <summary>
	/// Ідентифікатор власника проєкта.
	/// </summary>
	public UserIdVO OwnerId { get; private set; }

	/// <summary>
	/// Фінгерпрінт проєкта.
	/// </summary>
	public FingerprintVO Fingerprint { get; private set; }

	/// <summary>
	/// Обов'язкові провайдери для проєкта.
	/// </summary>
	public ProjectRequiredProvidersVO RequiredProviders { get; private set; }

	/// <summary>
	/// Налаштування доставки результатів авторизації для проєкта.
	/// </summary>
	public ProjectAuthDeliveryEntity AuthDelivery { get; private set; }

	/// <summary>
	/// Локалізовані тексти проєкта.
	/// </summary>
	public IReadOnlyCollection<ProjectTranslationEntity> Translations => _translations;

	internal ProjectAggregate(
		ProjectIdVO id,
		ProjectExternalIdVO externalId,
		UserIdVO ownerId,
		FingerprintVO fingerprint,
		ProjectRequiredProvidersVO requiredProviders,
		ProjectAuthDeliveryEntity authDelivery,
		IEnumerable<ProjectTranslationEntity> translations)
	{
		ArgumentNullException.ThrowIfNull(id);
		ArgumentNullException.ThrowIfNull(externalId);
		ArgumentNullException.ThrowIfNull(ownerId);
		ArgumentNullException.ThrowIfNull(fingerprint);
		ArgumentNullException.ThrowIfNull(requiredProviders);
		ArgumentNullException.ThrowIfNull(authDelivery);
		ArgumentNullException.ThrowIfNull(translations);

		_translations = [.. translations];
		if (_translations.Count == 0)
		{
			throw new ProjectTranslationRequiredException();
		}

		IGrouping<Language, ProjectTranslationEntity>? duplicatedTranslationGroup = _translations
			.GroupBy(translation => translation.Language)
			.FirstOrDefault(group => group.Count() > 1);

		if (duplicatedTranslationGroup is not null)
		{
			throw new ProjectTranslationDuplicateException(duplicatedTranslationGroup.Key);
		}

		Id = id;
		ExternalId = externalId;
		OwnerId = ownerId;
		Fingerprint = fingerprint;
		RequiredProviders = requiredProviders;
		AuthDelivery = authDelivery;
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
	public static ProjectAggregate Create(
		Language language,
		ProjectNameVO name,
		ProjectDescriptionVO description,
		UserIdVO ownerId,
		FingerprintVO fingerprint,
		ProjectRequiredProvidersVO requiredProviders,
		ProjectAuthDeliveryEntity? authDelivery = null)
	{
		return new ProjectAggregate(
			id: new ProjectIdVO(),
			ProjectExternalIdVO.NewId(),
			ownerId,
			fingerprint,
			requiredProviders,
			authDelivery ?? ProjectAuthDeliveryEntity.CreateDisabled(),
			[ProjectTranslationEntity.Create(language, name, description)]);
	}

	/// <summary>
	/// Отримує назву проєкта для мови.
	/// </summary>
	/// <param name="language">Мова перекладу.</param>
	/// <returns>Назва проєкта.</returns>
	public ProjectNameVO GetName(Language language)
	{
		return GetRequiredTranslation(language).Name;
	}

	/// <summary>
	/// Отримує опис проєкта для мови.
	/// </summary>
	/// <param name="language">Мова перекладу.</param>
	/// <returns>Опис проєкта.</returns>
	public ProjectDescriptionVO GetDescription(Language language)
	{
		return GetRequiredTranslation(language).Description;
	}

	/// <summary>
	/// Встановлює переклад проєкта.
	/// </summary>
	/// <param name="language">Мова перекладу.</param>
	/// <param name="name">Локалізована назва.</param>
	/// <param name="description">Локалізований опис.</param>
	public void SetTranslation(Language language, ProjectNameVO name, ProjectDescriptionVO description)
	{
		ArgumentNullException.ThrowIfNull(name);
		ArgumentNullException.ThrowIfNull(description);

		ProjectTranslationEntity? translation = FindTranslation(language);
		if (translation is null)
		{
			_translations.Add(ProjectTranslationEntity.Create(language, name, description));
			return;
		}

		translation.Rename(name);
		translation.ChangeDescription(description);
	}

	private ProjectTranslationEntity GetRequiredTranslation(Language language)
	{
		return FindTranslation(language) ?? throw new ProjectTranslationNotFoundException(language);
	}

	private ProjectTranslationEntity? FindTranslation(Language language)
	{
		return _translations.FirstOrDefault(translation => translation.Language == language);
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
	public void UpdateFingerprint(FingerprintVO fingerprint)
	{
		ArgumentNullException.ThrowIfNull(fingerprint);
		Fingerprint = fingerprint;
	}

	/// <summary>
	/// Оновлює обов'язкові провайдери для проєкта.
	/// </summary>
	/// <param name="requiredProviders">Новий набір обов'язкових провайдерів.</param>
	public void UpdateRequiredProviders(ProjectRequiredProvidersVO requiredProviders)
	{
		ArgumentNullException.ThrowIfNull(requiredProviders);
		RequiredProviders = requiredProviders;
	}

	/// <summary>
	/// Налаштовує доставку результатів авторизації через webhook.
	/// </summary>
	/// <param name="webhook">Webhook-налаштування.</param>
	public void ConfigureAuthDeliveryWebhook(ProjectAuthDeliveryWebhookVO webhook)
	{
		ArgumentNullException.ThrowIfNull(webhook);
		AuthDelivery.ConfigureWebhook(webhook);
	}

	/// <summary>
	/// Налаштовує доставку результатів авторизації через брокер повідомлень.
	/// </summary>
	/// <param name="broker">Налаштування брокера повідомлень.</param>
	public void ConfigureAuthDeliveryBroker(ProjectAuthDeliveryBrokerVO broker)
	{
		ArgumentNullException.ThrowIfNull(broker);
		AuthDelivery.ConfigureBroker(broker);
	}

	/// <summary>
	/// Вимикає доставку результатів авторизації.
	/// </summary>
	public void DisableAuthDelivery()
	{
		AuthDelivery.Disable();
	}
}
