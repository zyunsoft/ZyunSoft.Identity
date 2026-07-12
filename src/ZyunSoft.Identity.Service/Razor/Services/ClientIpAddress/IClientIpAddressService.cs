using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;

namespace ZyunSoft.Identity.Service.Razor.Services.ClientIpAddress;

/// <summary>
/// Дає доступ до IP-адреси поточного клієнта.
/// </summary>
public interface IClientIpAddressService
{
	/// <summary>
	/// Повертає IP-адресу поточного клієнта.
	/// </summary>
	/// <returns>IP-адреса поточного клієнта.</returns>
	IpAddress GetCurrentIpAddress();
}
