using System.Globalization;
using System.Security.Claims;

using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;

/// <summary>
/// Розширення для отримання даних з claims поточного користувача.
/// </summary>
internal static class ClaimsPrincipalExtensions
{
	/// <summary>
	/// Повертає ідентифікатор автентифікованого користувача.
	/// </summary>
	/// <param name="principal">Поточний користувач.</param>
	/// <returns>Ідентифікатор користувача.</returns>
	internal static UserId GetRequiredUserId(this ClaimsPrincipal principal)
	{
		ArgumentNullException.ThrowIfNull(principal);

		var value = principal.FindFirstValue(AuthenticationClaimNames.UserId);
		if (!long.TryParse(value, CultureInfo.InvariantCulture, out var userId))
		{
			throw new InvalidOperationException("В автентифікованого користувача відсутній ідентифікатор.");
		}

		return new UserId(userId);
	}

	/// <summary>
	/// Повертає ідентифікатор поточної автентифікаційної сесії.
	/// </summary>
	/// <param name="principal">Поточний користувач.</param>
	/// <returns>Ідентифікатор сесії.</returns>
	internal static SessionId GetRequiredSessionId(this ClaimsPrincipal principal)
	{
		ArgumentNullException.ThrowIfNull(principal);

		var value = principal.FindFirstValue(AuthenticationClaimNames.SessionId);
		if (!Guid.TryParse(value, out Guid sessionId))
		{
			throw new InvalidOperationException("В автентифікованого користувача відсутній ідентифікатор сесії.");
		}

		return new SessionId(sessionId);
	}
}
