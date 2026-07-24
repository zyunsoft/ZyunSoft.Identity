namespace ZyunSoft.Identity.ApiClient.Contracts.Constants;

/// <summary>
/// Заголовки автентифікації цільового проєкта в Identity API.
/// </summary>
public static class ProjectAuthenticationHeaderNames
{
	/// <summary>Зовнішній ідентифікатор проєкта.</summary>
	public const string ProjectExternalId = "X-Zyun-Identity-Project-Id";

	/// <summary>Секрет проєкта.</summary>
	public const string ProjectSecret = "X-Zyun-Identity-Project-Secret";
}
