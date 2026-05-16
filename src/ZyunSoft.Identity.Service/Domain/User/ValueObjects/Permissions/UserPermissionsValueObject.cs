using System.Globalization;

using ZyunSoft.Identity.Service.Domain.User.ValueObjects.Permissions.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.User.ValueObjects.Permissions;

/// <summary>
/// Права користувача у flags-форматі.
/// </summary>
public sealed record UserPermissionsValueObject
{
	/// <summary>
	/// Значення прав користувача.
	/// </summary>
	public UserPermissions Value { get; }

	/// <summary>
	/// Створює набір прав користувача.
	/// </summary>
	/// <param name="value">Значення доступів.</param>
	/// <exception cref="PermissionsInvalidException">Виникає, коли значення містить невідомі біти.</exception>
	public UserPermissionsValueObject(UserPermissions value = UserPermissions.None)
	{
		var rawValue = (long)value;
		if (rawValue < 0 || (value & ~UserPermissions.ManageProjects) != 0)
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
	public bool Has(UserPermissions permission)
	{
		if (permission == UserPermissions.None)
		{
			return Value == UserPermissions.None;
		}

		return (Value & permission) == permission;
	}

	/// <summary>
	/// Перевіряє право на керування проєктами.
	/// </summary>
	/// <returns>True, якщо доступ є.</returns>
	public bool CanManageProjects()
	{
		return Has(UserPermissions.ManageProjects);
	}
}
