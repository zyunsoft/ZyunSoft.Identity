using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Project;

namespace ZyunSoft.Identity.Service.Contracts.Features.Auth.BySession;

/// <summary>
/// Результат внутрішньої автентифікації проєкта через сесію.
/// </summary>
public sealed record AuthBySessionResult(
	bool IsAuthenticated,
	ProjectDto? Project = null);
