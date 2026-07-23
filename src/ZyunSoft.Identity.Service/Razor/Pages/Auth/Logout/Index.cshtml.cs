using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.Session.Logout;
using ZyunSoft.Identity.Service.Razor.Constants;

namespace ZyunSoft.Identity.Service.Razor.Pages.Auth.Logout;

/// <summary>
/// Завершує поточну сесію користувача.
/// </summary>
[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme)]
public sealed class IndexModel(LogoutSession logoutSession) : PageModel
{
	/// <summary>Не дозволяє виконувати logout через GET-запит.</summary>
	/// <returns>Перенаправлення на сторінку авторизації.</returns>
	public IActionResult OnGet()
	{
		return RedirectToPage("/Auth/Index");
	}

	/// <summary>
	/// Завершує сесію та очищає auth cookies.
	/// </summary>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Перенаправлення на сторінку авторизації.</returns>
	public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
	{
		if (Request.Cookies.TryGetValue(AuthenticationCookieNames.Session, out var sessionCookieValue)
			&& SessionCookie.TryParse(sessionCookieValue, out Guid sessionId, out _))
		{
			await logoutSession.ExecuteAsync(new SessionId(sessionId), cancellationToken);
		}

		CookieOptions options = new()
		{
			HttpOnly = true,
			IsEssential = true,
			Path = "/",
			SameSite = SameSiteMode.Lax,
			Secure = true
		};

		Response.Cookies.Delete(AuthenticationCookieNames.Session, options);

		return RedirectToPage("/Auth/Index");
	}
}
