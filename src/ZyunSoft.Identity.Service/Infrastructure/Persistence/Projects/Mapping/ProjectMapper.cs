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

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects.Mapping;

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
			new ProjectIdVO(model.Id),
			new ProjectExternalIdVO(model.ExternalId),
			new UserIdVO(model.OwnerId),
			new FingerprintVO(model.Fingerprint),
			new ProjectRequiredProvidersVO((Provider)model.RequiredProviders),
			ToAuthDeliveryEntity(model),
			model.Translations.Select(ProjectTranslationMapper.ToDomain));
	}

	/// <summary>
	/// Перетворює доменний агрегат у модель для збереження.
	/// </summary>
	/// <param name="project">Доменний агрегат проєкта.</param>
	/// <returns>Модель для БД.</returns>
	internal static ProjectModel ToModel(ProjectAggregate project)
	{
		ArgumentNullException.ThrowIfNull(project);

		return new ProjectModel
		{
			Id = project.Id.Value,
			ExternalId = project.ExternalId.Value,
			OwnerId = project.OwnerId.Value,
			Fingerprint = project.Fingerprint.Value,
			RequiredProviders = (long)project.RequiredProviders.Value,
			AuthDeliveryType = (long)project.AuthDelivery.Type,
			AuthDeliveryWebhookUrl = project.AuthDelivery.Webhook?.Url.ToString(),
			AuthDeliveryBrokerExchangeName = project.AuthDelivery.Broker?.ExchangeName,
			AuthDeliveryBrokerRoutingKey = project.AuthDelivery.Broker?.RoutingKey,
			Translations = [.. project.Translations.Select(ProjectTranslationMapper.ToModel)]
		};
	}

	private static ProjectAuthDeliveryEntity ToAuthDeliveryEntity(ProjectModel model)
	{
		return (ProjectAuthDeliveryType)model.AuthDeliveryType switch
		{
			ProjectAuthDeliveryType.Disabled => ProjectAuthDeliveryEntity.CreateDisabled(),
			ProjectAuthDeliveryType.Webhook => ProjectAuthDeliveryEntity.CreateWebhook(
				new ProjectAuthDeliveryWebhookVO(
					model.AuthDeliveryWebhookUrl ?? throw new ProjectAuthDeliveryInvalidStateException())),
			ProjectAuthDeliveryType.MessageBroker => ProjectAuthDeliveryEntity.CreateBroker(
				new ProjectAuthDeliveryBrokerVO(
					model.AuthDeliveryBrokerExchangeName ?? throw new ProjectAuthDeliveryInvalidStateException(),
					model.AuthDeliveryBrokerRoutingKey)),
			_ => throw new ProjectAuthDeliveryInvalidStateException()
		};
	}
}
