namespace ZyunSoft.Identity.ApiClient.Contracts.Constants;

/// <summary>
/// Заголовки автентифікації сесії в Identity API.
/// </summary>
public static class SessionAuthenticationHeaderNames
{
	/// <summary>
	/// Одноразовий секрет сесії.
	/// </summary>
	public const string SessionSecret = "X-Zyun-Identity-Session-Secret";
}
