using ZyunSoft.Identity.Service.Domain.AuthFlow;

namespace ZyunSoft.Identity.Service.Application.Features.Auth.Services;

/// <summary>
/// Сервіс авторизації через Discord.
/// </summary>
public interface IDiscordAuthService
{
	/// <summary>
	/// Будує URL для переходу в Discord OAuth.
	/// </summary>
	string BuildAuthorizeUrl(AuthFlow authFlow);

	/// <summary>
	/// Дістає ідентифікатор користувача Discord.
	/// </summary>
	Task<string> GetProviderUserIdAsync(AuthFlow authFlow, string code, CancellationToken cancellationToken);
}
