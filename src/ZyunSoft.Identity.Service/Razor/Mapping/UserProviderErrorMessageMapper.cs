using Microsoft.Extensions.Localization;

using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount.Telegram.Exceptions;
using ZyunSoft.Identity.Service.Razor.Pages.Settings.Resources;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Razor.Mapping;

/// <summary>
/// Мапить доменні помилки способів входу у повідомлення для UI.
/// </summary>
internal static class UserProviderErrorMessageMapper
{
	/// <summary>
	/// Повертає локалізований текст для помилки способу входу.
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
			UserLastProviderRemovalException => localizer["ProviderLastRemoval"].Value,
			UserProviderNotLinkedException => localizer["ProviderNotLinked"].Value,
			TelegramChatIdInvalidException => localizer["TelegramChatIdInvalid"].Value,
			_ => throw exception
		};
	}
}
