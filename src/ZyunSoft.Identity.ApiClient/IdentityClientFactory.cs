using ZyunSoft.Identity.ApiClient.Configuration;

namespace ZyunSoft.Identity.ApiClient;

/// <summary>
/// Створює типізовані клієнти Identity для конкретних credentials проєкта.
/// </summary>
public sealed class IdentityClientFactory(IHttpClientFactory httpClientFactory)
{
	internal const string HttpClientName = "ZyunSoft.Identity.ApiClient";

	/// <summary>
	/// Створює клієнт для вказаного проєкта.
	/// </summary>
	/// <param name="options">Налаштування підключення до Identity.</param>
	/// <returns>Налаштований API-клієнт.</returns>
	public IdentityClient Create(IdentityClientOptions options)
	{
		ArgumentNullException.ThrowIfNull(options);
		IdentityClientOptionsValidator.Validate(options);

		HttpClient httpClient = httpClientFactory.CreateClient(HttpClientName);
		httpClient.BaseAddress = options.BaseAddress;
		return new IdentityClient(httpClient, options.ProjectExternalId, options.ProjectSecret!);
	}
}
