using Microsoft.Extensions.Localization;

using ZyunSoft.Identity.Service.Features.User.AccountDeletion.Exceptions;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount.Telegram.Exceptions;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation.Exceptions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.Razor.Pages.Users.Resources;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname.Exceptions;

namespace ZyunSoft.Identity.Service.Razor.Mapping;

/// <summary>
/// Мапить доменні помилки сторінки керування користувачем у повідомлення для UI.
/// </summary>
internal static class UserEditErrorMessageMapper
{
	/// <summary>
	/// Повертає локалізований текст для відомої помилки сторінки редагування користувача.
	/// </summary>
	/// <param name="exception">Доменний виняток.</param>
	/// <param name="localizer">Локалізатор ресурсів користувачів.</param>
	/// <returns>Текст помилки.</returns>
	/// <exception cref="DomainException">Виникає, коли тип винятку не підтримано.</exception>
	internal static string Map(DomainException exception, IStringLocalizer<UsersResource> localizer)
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
			TotpCodeInvalidException => localizer["TotpCodeInvalid"].Value,
			UserProviderAlreadyLinkedException => localizer["ProviderAlreadyLinked"].Value,
			UserProviderNotLinkedException => localizer["ProviderNotLinked"].Value,
			UserLastProviderRemovalException => localizer["ProviderLastRemoval"].Value,
			TelegramChatIdInvalidException => localizer["TelegramChatIdInvalid"].Value,
			UserDeletionConfirmationInvalidException => localizer["DeleteAccountConfirmationInvalid"].Value,
			UserOwnsProjectsException => localizer["DeleteAccountOwnProjects"].Value,
			UserServiceAccountProtectedException => localizer["ServiceUserProtected"].Value,
			_ => throw exception
		};
	}
}
