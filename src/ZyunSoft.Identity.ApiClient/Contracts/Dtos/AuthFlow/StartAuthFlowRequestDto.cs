namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;

/// <summary>Запит на створення auth flow для браузерного клієнта.</summary>
/// <param name="ClientIpAddress">IP-адреса браузерного клієнта.</param>
/// <param name="State">Непрозорий стан, який буде повернено в callback.</param>
public sealed record StartAuthFlowRequestDto(string ClientIpAddress, string State);
