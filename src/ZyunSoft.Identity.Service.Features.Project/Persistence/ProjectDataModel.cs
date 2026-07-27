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

	public long AuthCompletionType { get; init; }

	public string? AuthCompletionRedirectUrl { get; init; }

	public string? AuthCompletionSessionTerminationCallbackUrl { get; init; }

	public string? AuthCompletionBrokerExchangeName { get; init; }

	public string? AuthCompletionBrokerRoutingKey { get; init; }

	public IReadOnlyCollection<ProjectTranslationModel> Translations { get; init; } = [];
}
