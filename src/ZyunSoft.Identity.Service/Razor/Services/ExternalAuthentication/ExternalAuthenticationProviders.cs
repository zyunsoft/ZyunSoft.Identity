using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication;

/// <summary>
/// Надає OAuth-адаптери за типом зовнішнього провайдера.
/// </summary>
public sealed class ExternalAuthenticationProviders
{
	private readonly IReadOnlyDictionary<Provider, ExternalAuthenticationProvider> providers;

	/// <summary>
	/// Створює набір OAuth-адаптерів.
	/// </summary>
	/// <param name="providers">Зареєстровані адаптери.</param>
	internal ExternalAuthenticationProviders(IEnumerable<ExternalAuthenticationProvider> providers)
	{
		ArgumentNullException.ThrowIfNull(providers);
		this.providers = providers.ToDictionary(provider => provider.Provider);
	}

	/// <summary>
	/// Повертає адаптер указаного провайдера.
	/// </summary>
	/// <param name="provider">Потрібний провайдер.</param>
	/// <returns>Адаптер провайдера.</returns>
	internal ExternalAuthenticationProvider Get(Provider provider)
	{
		return providers.GetValueOrDefault(provider)
			?? throw new ArgumentOutOfRangeException(nameof(provider), provider, "External authentication provider is not registered.");
	}

	/// <summary>
	/// Визначає, чи провайдер налаштований для використання.
	/// </summary>
	/// <param name="provider">Провайдер для перевірки.</param>
	/// <returns><see langword="true"/>, якщо провайдер доступний.</returns>
	internal bool IsConfigured(Provider provider)
	{
		return providers.GetValueOrDefault(provider)?.IsConfigured == true;
	}
}
