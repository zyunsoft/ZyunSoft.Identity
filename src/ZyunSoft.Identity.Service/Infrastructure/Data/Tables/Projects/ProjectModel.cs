namespace ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Projects;

/// <summary>
/// Модель проєкта для persistence-рівня.
/// </summary>
internal sealed record ProjectModel(
	long Id,
	Guid ExternalId,
	long OwnerId,
	string Name,
	string Description,
	string Fingerprint,
	long RequiredProviders);
