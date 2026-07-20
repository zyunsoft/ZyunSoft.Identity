namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;

/// <summary>Запит на створення auth flow для браузерного клієнта.</summary>
/// <param name="ClientIpAddress">IP-адреса браузерного клієнта.</param>
public sealed record StartAuthFlowRequestDto(string ClientIpAddress);
