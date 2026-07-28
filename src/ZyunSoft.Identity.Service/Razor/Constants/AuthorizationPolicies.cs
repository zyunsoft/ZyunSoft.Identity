namespace ZyunSoft.Identity.Service.Razor.Constants;

/// <summary>
/// Назви authorization policies Razor-застосунку.
/// </summary>
internal static class AuthorizationPolicies
{
	/// <summary>Доступ до керування власними проєктами.</summary>
	internal const string ManageProjects = "manage_projects";

	/// <summary>Доступ до керування користувачами.</summary>
	internal const string ManageUsers = "manage_users";
}
