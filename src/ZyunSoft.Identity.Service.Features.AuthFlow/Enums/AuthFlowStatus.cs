namespace ZyunSoft.Identity.Service.Features.AuthFlow.Enums;

/// <summary>
/// Статус auth flow.
/// </summary>
public enum AuthFlowStatus : long
{
	/// <summary>
	/// Очікує завершення.
	/// </summary>
	Pending = 1,

	/// <summary>
	/// Успішно завершено.
	/// </summary>
	Succeeded = 2,

	/// <summary>
	/// Підтверджено.
	/// </summary>
	Confirmed = 3,

	/// <summary>
	/// Завершено з помилкою.
	/// </summary>
	Failed = 4,

	/// <summary>
	/// Скасовано.
	/// </summary>
	Cancelled = 5,

	/// <summary>
	/// Прострочено.
	/// </summary>
	Expired = 6
}
