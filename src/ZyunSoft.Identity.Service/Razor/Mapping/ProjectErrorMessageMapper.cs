using Microsoft.Extensions.Localization;

using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Broker.Exceptions;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Redirect.Exceptions;
using ZyunSoft.Identity.Service.Features.Project.Description.Exceptions;
using ZyunSoft.Identity.Service.Features.Project.Exceptions;
using ZyunSoft.Identity.Service.Features.Project.Name.Exceptions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.Razor.Pages.Projects.Resources;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Razor.Mapping;

/// <summary>
/// Мапить доменні помилки проєкта в локалізовані повідомлення UI.
/// </summary>
internal static class ProjectErrorMessageMapper
{
	/// <summary>
	/// Повертає локалізований текст відомої доменної помилки.
	/// </summary>
	/// <param name="exception">Доменний виняток проєкта.</param>
	/// <param name="localizer">Локалізатор сторінок проєкта.</param>
	/// <returns>Текст помилки.</returns>
	/// <exception cref="DomainException">Виникає, коли тип винятку не підтримано.</exception>
	internal static string Map(DomainException exception, IStringLocalizer<ProjectsResource> localizer)
	{
		ArgumentNullException.ThrowIfNull(exception);
		ArgumentNullException.ThrowIfNull(localizer);

		return exception switch
		{
			ProjectNameEmptyException => localizer["ProjectNameEmpty"].Value,
			ProjectNameTooLongException nameTooLongException => localizer["ProjectNameTooLong", nameTooLongException.MaxLength].Value,
			ProjectDescriptionTooLongException descriptionTooLongException => localizer["ProjectDescriptionTooLong", descriptionTooLongException.MaxLength].Value,
			ProjectAuthCompletionRedirectUrlInvalidException => localizer["RedirectUrlInvalid"].Value,
			ProjectAuthCompletionSessionTerminationCallbackUrlInvalidException => localizer["SessionTerminationCallbackUrlInvalid"].Value,
			ProjectAuthCompletionBrokerExchangeNameEmptyException => localizer["ExchangeNameEmpty"].Value,
			ProjectSecretInvalidException => localizer["ProjectSecretInvalid"].Value,
			TotpCodeInvalidException => localizer["TotpCodeInvalid"].Value,
			_ => throw exception
		};
	}
}
