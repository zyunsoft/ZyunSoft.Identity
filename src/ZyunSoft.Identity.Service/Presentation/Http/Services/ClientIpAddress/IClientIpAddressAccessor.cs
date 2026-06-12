namespace ZyunSoft.Identity.Service.Presentation.Http.Services.ClientIpAddress;

/// <summary>
/// Дає доступ до IP-адреси поточного клієнта.
/// </summary>
public interface IClientIpAddressAccessor
{
	/// <summary>
	/// Повертає IP-адресу поточного клієнта як рядок.
	/// </summary>
	/// <returns>IP-адреса або null, якщо її не вдалося визначити.</returns>
	string? GetCurrentIpAddress();
}
