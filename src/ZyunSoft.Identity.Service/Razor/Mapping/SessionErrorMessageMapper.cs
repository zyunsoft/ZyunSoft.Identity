using Microsoft.Extensions.Localization;

using ZyunSoft.Identity.Service.Features.Session.Exceptions;
using ZyunSoft.Identity.Service.Razor.Pages.Sessions.Resources;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Razor.Mapping;

/// <summary>
/// Мапить доменні помилки сесій у повідомлення для UI.
/// </summary>
internal static class SessionErrorMessageMapper
{
	/// <summary>
	/// Повертає локалізований текст для помилки сесії.
	/// </summary>
	/// <param name="exception">Доменна помилка.</param>
	/// <param name="localizer">Локалізатор ресурсів сторінки сесій.</param>
	/// <returns>Текст помилки.</returns>
	/// <exception cref="DomainException">Виникає, коли mapper не підтримує тип винятку.</exception>
	internal static string Map(DomainException exception, IStringLocalizer<SessionsResource> localizer)
	{
		ArgumentNullException.ThrowIfNull(exception);
		ArgumentNullException.ThrowIfNull(localizer);

		return exception switch
		{
			CurrentSessionDeletionNotAllowedException => localizer["CurrentSessionDeletionNotAllowed"].Value,
			SessionNotFoundException => localizer["SessionNotFound"].Value,
			_ => throw exception
		};
	}
}
