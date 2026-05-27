namespace ZyunSoft.Identity.ApiClient.Contracts.Features.AuthFlow.Upsert;

/// <summary>
/// Вхідні дані для upsert auth flow додавання провайдера.
/// </summary>
/// <param name="ProjectId">Ідентифікатор проєкта.</param>
/// <param name="IpAddress">IP-адреса клієнта.</param>
/// <param name="UserId">Ідентифікатор користувача.</param>
/// <param name="Provider">Провайдер.</param>
/// <param name="ProviderId">Ідентифікатор користувача у провайдера.</param>
public sealed record AuthFlowUpsertAddProviderInput(
	long ProjectId,
	string IpAddress,
	long UserId,
	long Provider,
	string ProviderId);
