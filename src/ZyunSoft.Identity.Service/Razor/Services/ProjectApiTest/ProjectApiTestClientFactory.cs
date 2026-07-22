using ZyunSoft.Identity.ApiClient;
using ZyunSoft.Identity.ApiClient.Configuration;

namespace ZyunSoft.Identity.Service.Razor.Services.ProjectApiTest;

/// <summary>
/// Створює API-клієнт для перевірки інтеграції конкретного проєкта з поточним сервісом.
/// </summary>
public sealed class ProjectApiTestClientFactory(
	IdentityClientFactory identityClientFactory,
	IHttpContextAccessor httpContextAccessor)
{
	/// <summary>
	/// Створює клієнт із реальними credentials проєкта.
	/// </summary>
	/// <param name="projectExternalId">Зовнішній UUID проєкта.</param>
	/// <param name="projectSecret">Секрет проєкта.</param>
	/// <returns>Налаштований API-клієнт.</returns>
	internal IdentityClient Create(Guid projectExternalId, string projectSecret)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(projectSecret);
		HttpRequest request = httpContextAccessor.HttpContext?.Request
			?? throw new InvalidOperationException("HTTP context is not available.");
		Uri baseAddress = new Uri($"{request.Scheme}://{request.Host}{request.PathBase}/", UriKind.Absolute);
		return identityClientFactory.Create(new IdentityClientOptions
		{
			BaseAddress = baseAddress,
			ProjectExternalId = projectExternalId,
			ProjectSecret = projectSecret
		});
	}
}
