using Microsoft.Extensions.Localization;

using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Razor.Pages.Auth.Resources;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Razor.Mapping;

/// <summary>
/// Перетворює доменні помилки зовнішньої автентифікації на повідомлення інтерфейсу.
/// </summary>
internal static class ExternalAuthenticationErrorMessageMapper
{
	/// <summary>
	/// Повертає повідомлення для відомої доменної помилки.
	/// </summary>
	/// <param name="exception">Доменна помилка.</param>
	/// <param name="localizer">Локалізатор повідомлень авторизації.</param>
	/// <returns>Повідомлення для користувача.</returns>
	public static string Map(DomainException exception, IStringLocalizer<AuthResource> localizer)
	{
		ArgumentNullException.ThrowIfNull(exception);
		ArgumentNullException.ThrowIfNull(localizer);

		return exception switch
		{
			AuthFlowTargetUserMismatchException => localizer["UserAuthorizationRequestTargetAuthenticationRequired"].Value,
			UserProviderNotLinkedException => localizer["ProviderNotLinked"].Value,
			UserProviderAlreadyLinkedException => localizer["ProviderAlreadyLinked"].Value,
			_ => throw exception
		};
	}
}
