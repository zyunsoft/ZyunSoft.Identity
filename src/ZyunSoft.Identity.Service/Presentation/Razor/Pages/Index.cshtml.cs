using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Presentation.Razor.Constants;
using ZyunSoft.Identity.Service.Presentation.Razor.Services;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Pages;

/// <summary>
/// Модель головної сторінки.
/// </summary>
[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme)]
public sealed class IndexModel(IClientIpAddressService clientIpAddressService) : PageModel
{
	/// <summary>
	/// IP-адреса поточного клієнта.
	/// </summary>
	public IpAddress ClientIpAddress { get; private set; } = new(System.Net.IPAddress.Loopback);

	/// <summary>
	/// Обробляє GET-запит головної сторінки.
	/// </summary>
	public void OnGet()
	{
		ClientIpAddress = clientIpAddressService.GetCurrentIpAddress();
	}
}
