using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Services;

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
