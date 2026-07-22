namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos;

/// <summary>Машиночитана помилка, яку повертає Identity API.</summary>
/// <param name="Code">Стабільний код помилки.</param>
public sealed record IdentityApiErrorDto(string Code);
