namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;

/// <summary>Запит пакетної перевірки існування користувачів.</summary>
/// <param name="ExternalIds">Зовнішні UUID користувачів.</param>
public sealed record UserExistenceRequestDto(IReadOnlyCollection<Guid> ExternalIds);
