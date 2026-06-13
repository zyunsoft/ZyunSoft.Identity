namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;

/// <summary>
/// Креденшали сесії для внутрішніх сценаріїв сервісу.
/// </summary>
public sealed record SessionCredentialsDto(
	Guid Id,
	string Secret);
