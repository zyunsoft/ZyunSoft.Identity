using ZyunSoft.Identity.Service.Features.Project.AuthCompletion;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Broker;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Enums;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Exceptions;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Redirect;
using ZyunSoft.Identity.Service.Features.Project.RequiredProviders;
using ZyunSoft.Identity.Service.Features.Project.Translation.Persistence;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.SecretHash;

namespace ZyunSoft.Identity.Service.Features.Project.Persistence;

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
				new SecretHash(model.SecretHash),
				new ProjectRequiredProviders((Provider)model.RequiredProviders),
				ToAuthCompletion(model),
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
			SecretHash = data.SecretHash.Value,
			RequiredProviders = (long)data.RequiredProviders.Value,
			AuthCompletionType = (long)data.AuthCompletion.Type,
			AuthCompletionRedirectUrl = data.AuthCompletion.Redirect?.Url.ToString(),
			AuthCompletionSessionTerminationCallbackUrl = data.AuthCompletion.Redirect?.SessionTerminationCallbackUrl?.ToString(),
			AuthCompletionBrokerExchangeName = data.AuthCompletion.Broker?.ExchangeName,
			AuthCompletionBrokerRoutingKey = data.AuthCompletion.Broker?.RoutingKey,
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
			SecretHash = model.SecretHash,
			RequiredProviders = model.RequiredProviders,
			AuthCompletionType = model.AuthCompletionType,
			AuthCompletionRedirectUrl = model.AuthCompletionRedirectUrl,
			AuthCompletionSessionTerminationCallbackUrl = model.AuthCompletionSessionTerminationCallbackUrl,
			AuthCompletionBrokerExchangeName = model.AuthCompletionBrokerExchangeName,
			AuthCompletionBrokerRoutingKey = model.AuthCompletionBrokerRoutingKey,
			Translations = model.Translations
		};
	}

	private static ProjectAuthCompletion ToAuthCompletion(ProjectModel model)
	{
		return (ProjectAuthCompletionType)model.AuthCompletionType switch
		{
			ProjectAuthCompletionType.Disabled => ProjectAuthCompletion.CreateDisabled(),
			ProjectAuthCompletionType.Redirect => ProjectAuthCompletion.CreateRedirect(
				new ProjectAuthCompletionRedirect(
					model.AuthCompletionRedirectUrl ?? throw new ProjectAuthCompletionInvalidStateException(),
					model.AuthCompletionSessionTerminationCallbackUrl)),
			ProjectAuthCompletionType.MessageBroker => ProjectAuthCompletion.CreateBroker(
				new ProjectAuthCompletionBroker(
					model.AuthCompletionBrokerExchangeName ?? throw new ProjectAuthCompletionInvalidStateException(),
					model.AuthCompletionBrokerRoutingKey)),
			_ => throw new ProjectAuthCompletionInvalidStateException()
		};
	}
}
