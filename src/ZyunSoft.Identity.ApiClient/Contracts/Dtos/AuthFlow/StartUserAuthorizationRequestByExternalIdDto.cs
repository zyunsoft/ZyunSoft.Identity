namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;

/// <summary>Запит на створення адресного запиту авторизації за UUID користувача.</summary>
/// <param name="UserExternalId">Зовнішній UUID користувача, який має підтвердити авторизацію.</param>
/// <param name="ClientIpAddress">IP-адреса браузера або клієнта, з якого ініційовано запит.</param>
/// <param name="State">Непрозорий стан, який буде повернено в callback.</param>
public sealed record StartUserAuthorizationRequestByExternalIdDto(Guid UserExternalId, string? ClientIpAddress, string State);
