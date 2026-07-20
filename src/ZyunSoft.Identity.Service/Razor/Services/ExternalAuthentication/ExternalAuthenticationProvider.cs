using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication;

/// <summary>
/// Адаптер зовнішнього OAuth-провайдера.
/// </summary>
internal abstract class ExternalAuthenticationProvider
{
	/// <summary>
	/// Провайдер, який реалізує адаптер.
	/// </summary>
	public abstract Provider Provider { get; }

	/// <summary>
	/// Чи налаштований провайдер для використання.
	/// </summary>
	public abstract bool IsConfigured { get; }

	/// <summary>
	/// Створює URL переходу до провайдера.
	/// </summary>
	/// <param name="request">Захищені параметри OAuth-переходу.</param>
	/// <param name="callbackUri">Публічний URL повернення з OAuth.</param>
	/// <returns>Абсолютний URL авторизації.</returns>
	public abstract Uri CreateAuthorizationUri(ExternalAuthenticationRequest request, Uri callbackUri);

	/// <summary>
	/// Обмінює код авторизації на перевірену зовнішню ідентичність.
	/// </summary>
	/// <param name="code">Одноразовий код від провайдера.</param>
	/// <param name="codeVerifier">PKCE verifier, що відповідає початковому запиту.</param>
	/// <param name="callbackUri">Публічний URL повернення з OAuth.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Ідентичність користувача у провайдера.</returns>
	public abstract Task<ProviderIdentity> GetProviderIdentityAsync(
		string code,
		string codeVerifier,
		Uri callbackUri,
		CancellationToken cancellationToken = default);
}
