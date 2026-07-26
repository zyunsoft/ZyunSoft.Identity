namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;

/// <summary>Дані для одноразового відкриття auth flow у браузері.</summary>
/// <param name="FlowId">Ідентифікатор auth flow.</param>
/// <param name="Secret">Одноразовий секрет для прив'язки flow до браузера.</param>
/// <param name="AuthorizationUrl">Абсолютна адреса для відкриття flow у браузері.</param>
/// <param name="State">Стан, який цільовий проєкт передав для callback.</param>
public sealed record AuthFlowStartDto(Guid FlowId, string Secret, string? AuthorizationUrl = null, string? State = null)
{
	/// <summary>Готове значення для кодування у QR-коді та сканування в Telegram Mini App.</summary>
	public string QrCode => AuthFlowQrCode.Create(this);
}
