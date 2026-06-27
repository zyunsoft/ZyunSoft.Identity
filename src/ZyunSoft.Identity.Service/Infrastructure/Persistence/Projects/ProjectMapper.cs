using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery;
using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.Enums;
using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.Exceptions;
using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Broker;
using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Webhook;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.RequiredProviders;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Fingerprint;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects.Models;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects.Stores.Translation;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects;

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
	internal static Project ToDomain(ProjectModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return new Project(
			new ProjectId(model.Id),
			new ProjectData(
				new ProjectExternalId(model.ExternalId),
				new UserId(model.OwnerId),
				new Fingerprint(model.Fingerprint),
				new ProjectRequiredProviders((Provider)model.RequiredProviders),
				ToAuthDelivery(model),
				model.Translations.Select(ProjectTranslationMapper.ToDomain)));
	}

	/// <summary>
	/// Перетворює доменний агрегат у модель для вставки.
	/// </summary>
	/// <param name="data">Дані проєкта.</param>
	/// <returns>Модель для вставки.</returns>
	internal static ProjectDataModel ToDataModel(ProjectData data)
	{
		ArgumentNullException.ThrowIfNull(data);

		return new ProjectDataModel
		{
			ExternalId = data.ExternalId.Value,
			OwnerId = data.OwnerId.Value,
			Fingerprint = data.Fingerprint.Value,
			RequiredProviders = (long)data.RequiredProviders.Value,
			AuthDeliveryType = (long)data.AuthDelivery.Type,
			AuthDeliveryWebhookUrl = data.AuthDelivery.Webhook?.Url.ToString(),
			AuthDeliveryBrokerExchangeName = data.AuthDelivery.Broker?.ExchangeName,
			AuthDeliveryBrokerRoutingKey = data.AuthDelivery.Broker?.RoutingKey,
			Translations = [.. data.Translations.Select(ProjectTranslationMapper.ToModel)]
		};
	}

	internal static ProjectModel ToModel(ProjectDataModel model, long id)
	{
		ArgumentNullException.ThrowIfNull(model);

		return new ProjectModel
		{
			Id = id,
			ExternalId = model.ExternalId,
			OwnerId = model.OwnerId,
			Fingerprint = model.Fingerprint,
			RequiredProviders = model.RequiredProviders,
			AuthDeliveryType = model.AuthDeliveryType,
			AuthDeliveryWebhookUrl = model.AuthDeliveryWebhookUrl,
			AuthDeliveryBrokerExchangeName = model.AuthDeliveryBrokerExchangeName,
			AuthDeliveryBrokerRoutingKey = model.AuthDeliveryBrokerRoutingKey,
			Translations = model.Translations
		};
	}

	private static ProjectAuthDelivery ToAuthDelivery(ProjectModel model)
	{
		return (ProjectAuthDeliveryType)model.AuthDeliveryType switch
		{
			ProjectAuthDeliveryType.Disabled => ProjectAuthDelivery.CreateDisabled(),
			ProjectAuthDeliveryType.Webhook => ProjectAuthDelivery.CreateWebhook(
				new ProjectAuthDeliveryWebhook(
					model.AuthDeliveryWebhookUrl ?? throw new ProjectAuthDeliveryInvalidStateException())),
			ProjectAuthDeliveryType.MessageBroker => ProjectAuthDelivery.CreateBroker(
				new ProjectAuthDeliveryBroker(
					model.AuthDeliveryBrokerExchangeName ?? throw new ProjectAuthDeliveryInvalidStateException(),
					model.AuthDeliveryBrokerRoutingKey)),
			_ => throw new ProjectAuthDeliveryInvalidStateException()
		};
	}
}
