namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;

/// <summary>
/// Стан двоетапної перевірки для користувача, якому належить сесія.
/// </summary>
/// <param name="IsEnabled">Чи увімкнена двоетапна перевірка.</param>
public sealed record SessionTwoFactorAuthenticationStatusDto(bool IsEnabled);
