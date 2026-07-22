namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;

/// <summary>Запит на створення адресного запиту авторизації за нікнеймом.</summary>
/// <param name="Nickname">Нікнейм користувача, який має підтвердити авторизацію.</param>
/// <param name="ClientIpAddress">IP-адреса браузера або клієнта, з якого ініційовано запит.</param>
public sealed record StartUserAuthorizationRequestDto(string? Nickname, string? ClientIpAddress);
