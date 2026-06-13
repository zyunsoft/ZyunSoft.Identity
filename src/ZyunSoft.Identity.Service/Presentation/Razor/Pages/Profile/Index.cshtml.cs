#pragma warning disable CS1591

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

using ZyunSoft.Identity.Service.Presentation.Razor.Constants;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Pages.Profile;

[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme)]
public sealed class IndexModel : PageModel
{
	public void OnGet()
	{
	}
}

#pragma warning restore CS1591
