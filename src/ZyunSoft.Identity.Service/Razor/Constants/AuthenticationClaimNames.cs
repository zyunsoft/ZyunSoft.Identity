namespace ZyunSoft.Identity.Service.Razor.Constants;

/// <summary>
/// Назви claims автентифікованого користувача.
/// </summary>
internal static class AuthenticationClaimNames
{
	/// <summary>Ідентифікатор поточної сесії.</summary>
	internal const string SessionId = "session_id";

	/// <summary>Ідентифікатор поточного користувача.</summary>
	internal const string UserId = "user_id";

	/// <summary>Право керувати власними проєктами.</summary>
	internal const string ManageProjects = "manage_projects";

	/// <summary>Право керувати користувачами.</summary>
	internal const string ManageUsers = "manage_users";
}
