using Microsoft.Extensions.Localization;

using ZyunSoft.Identity.Service.Features.User.AccountDeletion.Exceptions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.Razor.Pages.Settings.Resources;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Razor.Mapping;

/// <summary>
/// Мапить доменні помилки видалення облікового запису у повідомлення для UI.
/// </summary>
internal static class UserAccountDeletionErrorMessageMapper
{
	/// <summary>
	/// Повертає локалізований текст для помилки видалення облікового запису.
	/// </summary>
	/// <param name="exception">Доменна помилка.</param>
	/// <param name="localizer">Локалізатор ресурсів налаштувань.</param>
	/// <returns>Текст помилки.</returns>
	/// <exception cref="DomainException">Виникає, коли mapper не підтримує тип винятку.</exception>
	internal static string Map(DomainException exception, IStringLocalizer<SettingsResource> localizer)
	{
		ArgumentNullException.ThrowIfNull(exception);
		ArgumentNullException.ThrowIfNull(localizer);

		return exception switch
		{
			UserDeletionConfirmationInvalidException => localizer["DeleteAccountConfirmationInvalid"].Value,
			UserOwnsProjectsException => localizer["DeleteAccountOwnProjects"].Value,
			TotpCodeInvalidException => localizer["TotpCodeInvalid"].Value,
			_ => throw exception
		};
	}
}
