using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery;
using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Broker;
using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Webhook;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Name;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.RequiredProviders;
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
	public FingerprintVO Fingerprint { get; private set; }

	/// <summary>
	/// Обов'язкові провайдери для проєкта.
	/// </summary>
	public ProjectRequiredProvidersVO RequiredProviders { get; private set; }

	/// <summary>
	/// Налаштування доставки результатів авторизації для проєкта.
	/// </summary>
	public ProjectAuthDeliveryEntity AuthDelivery { get; private set; }

	internal ProjectAggregate(
		ProjectIdVO id,
		ProjectExternalIdVO externalId,
		ProjectNameVO name,
		UserIdVO ownerId,
		FingerprintVO fingerprint,
		ProjectRequiredProvidersVO requiredProviders,
		ProjectAuthDeliveryEntity authDelivery)
	{
		ArgumentNullException.ThrowIfNull(id);
		ArgumentNullException.ThrowIfNull(externalId);
		ArgumentNullException.ThrowIfNull(name);
		ArgumentNullException.ThrowIfNull(ownerId);
		ArgumentNullException.ThrowIfNull(fingerprint);
		ArgumentNullException.ThrowIfNull(requiredProviders);
		ArgumentNullException.ThrowIfNull(authDelivery);

		Id = id;
		ExternalId = externalId;
		Name = name;
		OwnerId = ownerId;
		Fingerprint = fingerprint;
		RequiredProviders = requiredProviders;
		AuthDelivery = authDelivery;
	}

	/// <summary>
	/// Створює новий проєкт.
	/// </summary>
	/// <param name="name">Назва проєкта.</param>
	/// <param name="ownerId">Ідентифікатор власника проєкта.</param>
	/// <param name="fingerprint">Фінгерпрінт проєкта.</param>
	/// <param name="requiredProviders">Обов'язкові провайдери для проєкта.</param>
	/// <param name="authDelivery">Налаштування доставки результатів авторизації для проєкта.</param>
	/// <returns>Новий агрегат проєкта.</returns>
	public static ProjectAggregate Create(
		ProjectNameVO name,
		UserIdVO ownerId,
		FingerprintVO fingerprint,
		ProjectRequiredProvidersVO requiredProviders,
		ProjectAuthDeliveryEntity? authDelivery = null)
	{
		return new ProjectAggregate(
			id: new ProjectIdVO(),
			ProjectExternalIdVO.NewId(),
			name,
			ownerId,
			fingerprint,
			requiredProviders,
			authDelivery ?? ProjectAuthDeliveryEntity.CreateDisabled());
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
