using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Redirect.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Redirect;

/// <summary>
/// Налаштування браузерного callback після авторизації.
/// </summary>
public sealed record ProjectAuthCompletionRedirect
{
	/// <summary>
	/// Цільовий callback URL.
	/// </summary>
	public Uri Url { get; }

	/// <summary>
	/// Цільовий callback URL для фонових інтеграційних подій.
	/// </summary>
	public Uri? EventCallbackUrl { get; }

	/// <summary>
	/// Створює налаштування callback.
	/// </summary>
	/// <param name="url">Цільовий URL.</param>
	/// <param name="eventCallbackUrl">Цільовий URL для фонових інтеграційних подій.</param>
	/// <exception cref="ProjectAuthCompletionRedirectUrlInvalidException">Виникає, коли URL некоректний.</exception>
	/// <exception cref="ProjectAuthCompletionEventCallbackUrlInvalidException">Виникає, коли URL фонових подій некоректний.</exception>
	public ProjectAuthCompletionRedirect(string url, string? eventCallbackUrl = null)
	{
		Url = ParseRequiredHttpUrl(url);
		EventCallbackUrl = ParseOptionalHttpUrl(eventCallbackUrl);
	}

	/// <summary>
	/// Повертає рядкове представлення callback URL.
	/// </summary>
	public override string ToString()
	{
		return Url.ToString();
	}

	private static Uri ParseRequiredHttpUrl(string url)
	{
		if (!TryCreateHttpUrl(url, out Uri? uri))
		{
			throw new ProjectAuthCompletionRedirectUrlInvalidException();
		}

		return uri ?? throw new ProjectAuthCompletionRedirectUrlInvalidException();
	}

	private static Uri? ParseOptionalHttpUrl(string? url)
	{
		if (string.IsNullOrWhiteSpace(url))
		{
			return null;
		}

		if (!TryCreateHttpUrl(url, out Uri? uri))
		{
			throw new ProjectAuthCompletionEventCallbackUrlInvalidException();
		}

		return uri ?? throw new ProjectAuthCompletionEventCallbackUrlInvalidException();
	}

	private static bool TryCreateHttpUrl(string url, out Uri? uri)
	{
		if (Uri.TryCreate(url, UriKind.Absolute, out uri) &&
			(uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
		{
			return true;
		}

		uri = null;
		return false;
	}
}
