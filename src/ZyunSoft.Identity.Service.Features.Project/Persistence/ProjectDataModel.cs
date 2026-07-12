using ZyunSoft.Identity.Service.Features.Project.Translation.Persistence;

namespace ZyunSoft.Identity.Service.Features.Project.Persistence;

/// <summary>
/// Модель проєкта з даними для persistence-рівня.
/// </summary>
internal record ProjectDataModel
{
	public Guid ExternalId { get; init; }

	public long OwnerId { get; init; }

	public string SecretHash { get; init; } = string.Empty;

	public long RequiredProviders { get; init; }

	public long AuthDeliveryType { get; init; }

	public string? AuthDeliveryWebhookUrl { get; init; }

	public string? AuthDeliveryBrokerExchangeName { get; init; }

	public string? AuthDeliveryBrokerRoutingKey { get; init; }

	public IReadOnlyCollection<ProjectTranslationModel> Translations { get; init; } = [];
}
