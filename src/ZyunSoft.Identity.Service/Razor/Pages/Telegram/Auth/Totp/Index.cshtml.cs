using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ZyunSoft.Identity.Service.Razor.Pages.Telegram.Auth.Totp;

/// <summary>Web App для приватного введення коду TOTP у Telegram.</summary>
[AllowAnonymous]
public sealed class IndexModel : PageModel
{
	/// <summary>Ідентифікатор auth flow.</summary>
	[BindProperty(SupportsGet = true)]
	public Guid FlowId { get; private set; }

	/// <summary>Перевіряє наявність ідентифікатора в запиті.</summary>
	public IActionResult OnGet(Guid flowId)
	{
		if (flowId == Guid.Empty)
		{
			return BadRequest("Некоректний ідентифікатор запиту.");
		}

		FlowId = flowId;
		return Page();
	}
}
