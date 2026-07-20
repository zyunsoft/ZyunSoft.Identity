namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;

/// <summary>
/// Запит на перевірку TOTP-коду для сесії.
/// </summary>
/// <param name="Code">Шестизначний код із застосунку-автентифікатора.</param>
public sealed record VerifySessionTwoFactorAuthenticationRequestDto(string? Code);
