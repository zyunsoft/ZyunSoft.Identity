using System.Net;

using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;

/// <summary>
/// Значення IP-адреси.
/// </summary>
public sealed record IpAddressVO
{
	/// <summary>
	/// Нормалізоване значення IP-адреси.
	/// </summary>
	public IPAddress Address { get; }

	/// <summary>
	/// Створює IP-адресу з валідацією.
	/// </summary>
	/// <param name="value">Рядкове значення IP-адреси.</param>
	/// <exception cref="IpAddressEmptyException">Виникає, коли IP-адреса порожня.</exception>
	/// <exception cref="IpAddressInvalidException">Виникає, коли IP-адреса має некоректний формат.</exception>
	public IpAddressVO(string value)
		: this(Parse(value))
	{
	}

	/// <summary>
	/// Створює IP-адресу з уже розпарсеного значення.
	/// </summary>
	/// <param name="value">IP-адреса.</param>
	public IpAddressVO(IPAddress value)
	{
		ArgumentNullException.ThrowIfNull(value);
		Address = value;
	}

	/// <summary>
	/// Повертає рядкове представлення IP-адреси.
	/// </summary>
	/// <returns>Рядкове представлення IP-адреси.</returns>
	public override string ToString()
	{
		return Address.ToString();
	}

	private static IPAddress Parse(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new IpAddressEmptyException();
		}

		if (!IPAddress.TryParse(value.Trim(), out IPAddress? ipAddress))
		{
			throw new IpAddressInvalidException();
		}

		return ipAddress;
	}
}
