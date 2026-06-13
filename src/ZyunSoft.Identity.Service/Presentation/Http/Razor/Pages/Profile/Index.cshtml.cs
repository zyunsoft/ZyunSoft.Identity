#pragma warning disable CS1591

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ZyunSoft.Identity.Service.Presentation.Http.Razor.Pages.Profile;

[Authorize]
public sealed class IndexModel : PageModel
{
	public void OnGet()
	{
	}
}

#pragma warning restore CS1591
