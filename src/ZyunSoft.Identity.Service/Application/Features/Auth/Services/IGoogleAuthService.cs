using ZyunSoft.Identity.Service.Domain.AuthFlow;

namespace ZyunSoft.Identity.Service.Application.Features.Auth.Services;

/// <summary>
/// Сервіс авторизації через Google.
/// </summary>
public interface IGoogleAuthService
{
	/// <summary>
	/// Будує URL для переходу в Google OAuth.
	/// </summary>
	string BuildAuthorizeUrl(AuthFlow authFlow);

	/// <summary>
	/// Дістає ідентифікатор користувача Google.
	/// </summary>
	Task<string> GetProviderUserIdAsync(AuthFlow authFlow, string code, CancellationToken cancellationToken);
}
