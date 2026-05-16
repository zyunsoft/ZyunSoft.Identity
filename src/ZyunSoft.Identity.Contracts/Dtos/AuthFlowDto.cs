namespace ZyunSoft.Identity.Contracts.Dtos;

/// <summary>
/// Дані auth flow.
/// </summary>
/// <param name="Id">Ідентифікатор auth flow.</param>
/// <param name="ProjectId">Ідентифікатор проєкта.</param>
/// <param name="IpAddress">IP-адреса.</param>
/// <param name="Type">Тип auth flow.</param>
/// <param name="Status">Статус auth flow.</param>
/// <param name="Secret">Секрет auth flow.</param>
/// <param name="UserId">Ідентифікатор користувача, якщо flow прив'язаний до user.</param>
/// <param name="Nickname">Нікнейм, якщо flow реєстраційний.</param>
/// <param name="Provider">Провайдер, якщо flow працює через зовнішній акаунт.</param>
/// <param name="ProviderId">Ідентифікатор зовнішнього акаунта у провайдера.</param>
/// <param name="CreatedAt">Дата створення.</param>
/// <param name="ExpiresAt">Дата завершення дії.</param>
public sealed record AuthFlowDto(
	Guid Id,
	long ProjectId,
	string IpAddress,
	long Type,
	long Status,
	string Secret,
	long? UserId,
	string? Nickname,
	long? Provider,
	string? ProviderId,
	DateTimeOffset CreatedAt,
	DateTimeOffset ExpiresAt);
