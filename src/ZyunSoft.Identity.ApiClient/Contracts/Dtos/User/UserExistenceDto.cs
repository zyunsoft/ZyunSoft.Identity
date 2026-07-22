namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;

/// <summary>Результат пакетної перевірки існування користувачів.</summary>
/// <param name="ExistingExternalIds">UUID користувачів, що досі існують в Identity.</param>
public sealed record UserExistenceDto(IReadOnlyCollection<Guid> ExistingExternalIds);
