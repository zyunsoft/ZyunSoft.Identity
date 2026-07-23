namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;

/// <summary>Результат пакетної перевірки активності сесій у проєкті.</summary>
/// <param name="ExistingSessionIds">Ідентифікатори активних сесій поточного проєкта.</param>
public sealed record SessionExistenceDto(IReadOnlyCollection<Guid> ExistingSessionIds);
