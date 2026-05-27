namespace ZyunSoft.Identity.Service.Domain.User.ValueObjects.Permissions.Enums;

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
}
