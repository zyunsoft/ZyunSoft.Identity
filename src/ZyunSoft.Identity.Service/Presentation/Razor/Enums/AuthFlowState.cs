namespace ZyunSoft.Identity.Service.Presentation.Razor.Enums;

/// <summary>
/// Стан auth flow.
/// </summary>
public enum AuthFlowState
{
	/// <summary>Стан авторизації.</summary>
	Authentication,
	/// <summary>Стан підтвердження.</summary>
	Confirm,
	/// <summary>Стан успішного підтвердження.</summary>
	Confirmed,
	/// <summary>Стан скасування.</summary>
	Cancelled,
	/// <summary>Стан реєстрації.</summary>
	Registration,
	/// <summary>Стан прив'язки провайдера.</summary>
	LinkRequired,
	/// <summary>Стан, коли flow не знайдено.</summary>
	Missing
}
