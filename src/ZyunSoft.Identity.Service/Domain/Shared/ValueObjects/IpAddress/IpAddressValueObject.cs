using System.Net;

using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;

/// <summary>
/// Значення IP-адреси.
/// </summary>
public sealed record IpAddressValueObject
{
	/// <summary>
	/// Нормалізоване рядкове значення IP-адреси.
	/// </summary>
	public string Value { get; }

	/// <summary>
	/// Створює IP-адресу з валідацією.
	/// </summary>
	/// <param name="value">Рядкове значення IP-адреси.</param>
	/// <exception cref="IpAddressEmptyException">Виникає, коли IP-адреса порожня.</exception>
	/// <exception cref="IpAddressInvalidException">Виникає, коли IP-адреса має некоректний формат.</exception>
	public IpAddressValueObject(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new IpAddressEmptyException();
		}

		if (!IPAddress.TryParse(value.Trim(), out IPAddress? ipAddress))
		{
			throw new IpAddressInvalidException();
		}

		Value = ipAddress.ToString();
	}

	/// <summary>
	/// Повертає рядкове представлення IP-адреси.
	/// </summary>
	/// <returns>Рядкове представлення IP-адреси.</returns>
	public override string ToString()
	{
		return Value;
	}
}
