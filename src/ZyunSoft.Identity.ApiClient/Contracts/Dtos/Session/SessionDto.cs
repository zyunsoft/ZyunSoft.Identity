namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;

/// <summary>
/// Дані сесії.
/// </summary>
/// <param name="Id">Ідентифікатор сесії.</param>
/// <param name="UserId">Ідентифікатор користувача.</param>
/// <param name="ProjectId">Ідентифікатор проєкта.</param>
/// <param name="Provider">Провайдер сесії.</param>
/// <param name="Fingerprint">Фінгерпрінт сесії.</param>
/// <param name="CreatedAt">Дата створення сесії.</param>
/// <param name="ExpiresAt">Дата завершення дії сесії.</param>
public sealed record SessionDto(
	Guid Id,
	long UserId,
	long ProjectId,
	long Provider,
	string Fingerprint,
	DateTimeOffset CreatedAt,
	DateTimeOffset ExpiresAt);
