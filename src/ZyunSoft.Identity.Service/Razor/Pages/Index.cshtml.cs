using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Services.ClientIpAddress;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;

namespace ZyunSoft.Identity.Service.Razor.Pages;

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
