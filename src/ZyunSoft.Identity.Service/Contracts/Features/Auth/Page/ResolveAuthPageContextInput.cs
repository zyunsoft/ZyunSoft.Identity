namespace ZyunSoft.Identity.Service.Contracts.Features.Auth.Page;

/// <summary>
/// Вхідні дані для резолву контексту auth-сторінки.
/// </summary>
/// <param name="AuthFlowId">Ідентифікатор auth flow з route, якщо він переданий.</param>
/// <param name="ProjectExternalId">Зовнішній UUID ідентифікатор проєкта.</param>
/// <param name="ClientIpAddress">IP-адреса клієнта.</param>
/// <param name="CanCreateMissingAuthFlow">Чи можна створювати новий flow, якщо запитаний не знайдено.</param>
public sealed record ResolveAuthPageContextInput(
	Guid? AuthFlowId,
	Guid ProjectExternalId,
	string? ClientIpAddress,
	bool CanCreateMissingAuthFlow);
