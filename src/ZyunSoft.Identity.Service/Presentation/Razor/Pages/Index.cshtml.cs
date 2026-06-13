using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

using ZyunSoft.Identity.Service.Infrastructure.Services.ClientIpAddress;
using ZyunSoft.Identity.Service.Presentation.Razor.Constants;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Pages;

/// <summary>
/// Модель головної сторінки.
/// </summary>
[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme)]
public sealed class IndexModel(IClientIpAddressAccessor clientIpAddressAccessor) : PageModel
{
	/// <summary>
	/// IP-адреса поточного клієнта.
	/// </summary>
	public string? ClientIpAddress { get; private set; }

	/// <summary>
	/// Обробляє GET-запит головної сторінки.
	/// </summary>
	public void OnGet()
	{
		ClientIpAddress = clientIpAddressAccessor.GetCurrentIpAddress();
	}
}
