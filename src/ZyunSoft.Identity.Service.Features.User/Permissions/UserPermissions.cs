using System.Globalization;

using ZyunSoft.Identity.Service.Features.User.Permissions.Enums;
using ZyunSoft.Identity.Service.Features.User.Permissions.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Helpers;

namespace ZyunSoft.Identity.Service.Features.User.Permissions;

/// <summary>
/// Права користувача у flags-форматі.
/// </summary>
public sealed record UserPermissions
{
	/// <summary>
	/// Значення прав користувача.
	/// </summary>
	public UserAccessRight Value { get; }

	/// <summary>
	/// Створює набір прав користувача.
	/// </summary>
	/// <param name="value">Значення доступів.</param>
	/// <exception cref="PermissionsInvalidException">Виникає, коли значення містить невідомі біти.</exception>
	public UserPermissions(UserAccessRight value = UserAccessRight.None)
	{
		if (!FlagsHelper.HasOnlyKnownBits(value, UserAccessRight.ManageProjects | UserAccessRight.ManageUsers))
		{
			throw new PermissionsInvalidException();
		}

		Value = value;
	}

	/// <summary>
	/// Повертає рядкове представлення прав.
	/// </summary>
	/// <returns>Рядкове представлення прав.</returns>
	public override string ToString()
	{
		return ((long)Value).ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// Перевіряє наявність права.
	/// </summary>
	/// <param name="permission">Потрібне право.</param>
	/// <returns>True, якщо право є.</returns>
	public bool Has(UserAccessRight permission)
	{
		if (permission == UserAccessRight.None)
		{
			return Value == UserAccessRight.None;
		}

		return FlagsHelper.Contains(Value, permission);
	}

	/// <summary>
	/// Перевіряє право на керування проєктами.
	/// </summary>
	/// <returns>True, якщо доступ є.</returns>
	public bool CanManageProjects()
	{
		return Has(UserAccessRight.ManageProjects);
	}

	/// <summary>
	/// Перевіряє право на керування користувачами.
	/// </summary>
	/// <returns>True, якщо доступ є.</returns>
	public bool CanManageUsers()
	{
		return Has(UserAccessRight.ManageUsers);
	}
}
