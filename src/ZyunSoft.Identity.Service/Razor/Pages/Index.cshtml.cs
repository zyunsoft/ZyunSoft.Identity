using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.Razor.Services.ClientIpAddress;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;

namespace ZyunSoft.Identity.Service.Razor.Pages;

/// <summary>
/// Модель головної сторінки.
/// </summary>
[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme)]
public sealed class IndexModel(
	ClientIpAddressService clientIpAddressService,
	UserRepository userRepository,
	SessionRepository sessionRepository) : PageModel
{
	/// <summary>
	/// Ім'я користувача.
	/// </summary>
	public string Nickname { get; private set; } = string.Empty;

	/// <summary>
	/// Чи увімкнено двоетапну перевірку.
	/// </summary>
	public bool HasTotp { get; private set; }

	/// <summary>
	/// Кількість підключених зовнішніх акаунтів.
	/// </summary>
	public int ExternalAccountCount { get; private set; }

	/// <summary>
	/// Кількість активних сесій.
	/// </summary>
	public int ActiveSessionCount { get; private set; }

	/// <summary>
	/// Провайдер поточної сесії.
	/// </summary>
	public Provider CurrentSessionProvider { get; private set; }

	/// <summary>
	/// Час завершення поточної сесії.
	/// </summary>
	public DateTimeOffset CurrentSessionExpiresAt { get; private set; }

	/// <summary>
	/// Час створення облікового запису.
	/// </summary>
	public DateTimeOffset CreatedAt { get; private set; }

	/// <summary>
	/// IP-адреса поточного клієнта.
	/// </summary>
	public IpAddress ClientIpAddress { get; private set; } = new(System.Net.IPAddress.Loopback);

	/// <summary>
	/// Обробляє GET-запит головної сторінки.
	/// </summary>
	public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
	{
		User user = await userRepository.GetByIdAsync(User.GetRequiredUserId(), cancellationToken);
		IReadOnlyCollection<Session> activeSessions = await sessionRepository.FindActiveByUserIdAsync(
			user.Id,
			cancellationToken);
		Session? currentSession = activeSessions.FirstOrDefault(session => session.Id == User.GetRequiredSessionId());
		if (currentSession is null)
		{
			SessionAuthenticationCookie.Delete(Response);
			return RedirectToPage("/Auth/Index");
		}

		Nickname = user.Data.Nickname.Value;
		HasTotp = user.Data.HasTotp;
		ExternalAccountCount = user.Data.ExternalAccounts.Count;
		ActiveSessionCount = activeSessions.Count;
		CurrentSessionProvider = currentSession.Data.Provider;
		CurrentSessionExpiresAt = currentSession.Data.ExpiresAt;
		CreatedAt = user.Data.CreatedAt;
		ClientIpAddress = clientIpAddressService.GetCurrentIpAddress();
		return Page();
	}
}
