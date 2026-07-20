using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication;

/// <summary>
/// Дані одноразового повернення з зовнішнього провайдера автентифікації.
/// </summary>
internal sealed record ExternalAuthenticationState(
	Guid FlowId,
	Provider Provider,
	string CodeVerifier);
