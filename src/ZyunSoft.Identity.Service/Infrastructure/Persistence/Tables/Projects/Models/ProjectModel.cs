namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Projects.Models;

/// <summary>
/// Модель проєкта для persistence-рівня.
/// </summary>
internal sealed record ProjectModel
{
	public long Id { get; init; }

	public Guid ExternalId { get; init; }

	public long OwnerId { get; init; }

	public string Fingerprint { get; init; } = string.Empty;

	public long RequiredProviders { get; init; }

	public long AuthDeliveryType { get; init; }

	public string? AuthDeliveryWebhookUrl { get; init; }

	public string? AuthDeliveryBrokerTarget { get; init; }

	public string? AuthDeliveryBrokerRoutingKey { get; init; }

	public IReadOnlyCollection<ProjectTranslationModel> Translations { get; init; } = [];
}
