using Microsoft.Extensions.Localization;

using ZyunSoft.Identity.Service.Features.User.NicknameReservation.Exceptions;
using ZyunSoft.Identity.Service.Razor.Pages.Auth.Resources;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname.Exceptions;

namespace ZyunSoft.Identity.Service.Razor.Mapping;

/// <summary>
/// Мапить помилки нікнейма у повідомлення для UI.
/// </summary>
internal static class NicknameErrorMessageMapper
{
	/// <summary>
	/// Повертає повідомлення для помилки нікнейма.
	/// </summary>
	/// <param name="exception">Доменний виняток нікнейма.</param>
	/// <param name="localizer">Локалізатор повідомлень авторизації.</param>
	/// <returns>Текст помилки.</returns>
	/// <exception cref="DomainException">Виникає, коли mapper не підтримує тип винятку.</exception>
	internal static string Map(DomainException exception, IStringLocalizer<AuthResource> localizer)
	{
		ArgumentNullException.ThrowIfNull(exception);
		ArgumentNullException.ThrowIfNull(localizer);

		return exception switch
		{
			UserNicknameTakenException => localizer["NicknameTaken"].Value,
			NicknameEmptyException => localizer["NicknameEmpty"].Value,
			NicknameTooShortException => localizer["NicknameTooShort"].Value,
			NicknameTooLongException => localizer["NicknameTooLong"].Value,
			NicknameInvalidCharactersException => localizer["NicknameInvalidCharacters"].Value,
			_ => throw exception
		};
	}
}
