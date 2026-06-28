using ZyunSoft.Identity.Service.Domain.AuthFlow;

namespace ZyunSoft.Identity.Service.Application.Features.Auth.Services;

/// <summary>
/// Сервіс авторизації через Telegram.
/// </summary>
public interface ITelegramAuthService
{
	/// <summary>
	/// Будує URL для переходу в Telegram OAuth.
	/// </summary>
	string BuildAuthorizeUrl(AuthFlow authFlow);

	/// <summary>
	/// Дістає ідентифікатор користувача Telegram.
	/// </summary>
	Task<string> GetProviderUserIdAsync(AuthFlow authFlow, string code, CancellationToken cancellationToken);
}
