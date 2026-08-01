namespace ZyunSoft.Identity.ApiClient.Contracts.Constants;

/// <summary>Числові значення провайдерів аутентифікації в контрактах Identity API.</summary>
public static class AuthenticationProviders
{
	/// <summary>Аутентифікація через Discord.</summary>
	public const long Discord = 1;

	/// <summary>Аутентифікація через Telegram.</summary>
	public const long Telegram = 2;

	/// <summary>Аутентифікація через Google.</summary>
	public const long Google = 4;
}
