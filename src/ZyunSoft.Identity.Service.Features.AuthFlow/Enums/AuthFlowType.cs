namespace ZyunSoft.Identity.Service.Features.AuthFlow.Enums;

/// <summary>
/// Тип auth flow.
/// </summary>
public enum AuthFlowType : long
{
	/// <summary>
	/// Аутентифікація.
	/// </summary>
	Authentication = 1,

	/// <summary>
	/// Реєстрація.
	/// </summary>
	Registration = 2,

	/// <summary>
	/// Додавання провайдера.
	/// </summary>
	AddProvider = 3
}
