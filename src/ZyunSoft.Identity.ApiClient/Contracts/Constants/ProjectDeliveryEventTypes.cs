namespace ZyunSoft.Identity.ApiClient.Contracts.Constants;

/// <summary>Типи інтеграційних подій, які Identity доставляє проєктам.</summary>
public static class ProjectDeliveryEventTypes
{
	/// <summary>Auth flow підтверджено й він готовий до обміну на сесію.</summary>
	public const string AuthFlowConfirmed = "auth-flow.confirmed";

	/// <summary>Сесію проєкта завершено.</summary>
	public const string SessionTerminated = "session.terminated";
}
