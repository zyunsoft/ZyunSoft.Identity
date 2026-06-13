using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

using ZyunSoft.Identity.Service.Presentation.Http.Services.ClientIpAddress;

namespace ZyunSoft.Identity.Service.Presentation.Http.Razor.Pages;

/// <summary>
/// Модель головної сторінки.
/// </summary>
[Authorize]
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
