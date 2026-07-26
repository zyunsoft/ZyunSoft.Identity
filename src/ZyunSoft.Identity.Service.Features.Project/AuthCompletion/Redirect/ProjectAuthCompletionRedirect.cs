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
	/// Створює налаштування callback.
	/// </summary>
	/// <param name="url">Цільовий URL.</param>
	/// <exception cref="ProjectAuthCompletionRedirectUrlInvalidException">Виникає, коли URL некоректний.</exception>
	public ProjectAuthCompletionRedirect(string url)
	{
		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) ||
			(uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
		{
			throw new ProjectAuthCompletionRedirectUrlInvalidException();
		}

		Url = uri;
	}

	/// <summary>
	/// Повертає рядкове представлення callback URL.
	/// </summary>
	public override string ToString()
	{
		return Url.ToString();
	}
}
