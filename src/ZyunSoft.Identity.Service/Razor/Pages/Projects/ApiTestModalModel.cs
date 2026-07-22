using ZyunSoft.Identity.Service.Features.Project;

namespace ZyunSoft.Identity.Service.Razor.Pages.Projects;

/// <summary>
/// Дані модального вікна перевірки API конкретного проєкта.
/// </summary>
public sealed record ApiTestModalModel(
	Project Project,
	bool IsOpen,
	string? ErrorMessage,
	string? ProjectSecret,
	string? SessionId,
	string? SessionSecret);
