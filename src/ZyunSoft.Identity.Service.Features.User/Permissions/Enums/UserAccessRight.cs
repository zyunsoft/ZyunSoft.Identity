namespace ZyunSoft.Identity.Service.Features.User.Permissions.Enums;

/// <summary>
/// Права користувача до проєктів.
/// </summary>
[Flags]
public enum UserAccessRight : long
{
	/// <summary>
	/// Без доступу.
	/// </summary>
	None = 0,
	/// <summary>
	/// Право керування проєктами.
	/// </summary>
	ManageProjects = 1 << 0,
	/// <summary>
	/// Право керування користувачами.
	/// </summary>
	ManageUsers = 1 << 1,
}
