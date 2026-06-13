using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;

namespace ZyunSoft.Identity.Service.Contracts.Features.Auth.BySession;

/// <summary>
/// Вхідні дані для внутрішньої автентифікації проєкта через сесію.
/// </summary>
public sealed record AuthBySessionInput(
	Guid ProjectExternalId,
	SessionCredentialsDto SessionCredentials);
