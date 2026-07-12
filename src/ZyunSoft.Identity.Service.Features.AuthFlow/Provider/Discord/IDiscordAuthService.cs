namespace ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Discord;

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
