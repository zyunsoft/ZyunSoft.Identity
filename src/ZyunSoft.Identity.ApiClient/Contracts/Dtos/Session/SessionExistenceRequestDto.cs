namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;

/// <summary>Запит пакетної перевірки активності сесій у проєкті.</summary>
/// <param name="SessionIds">Ідентифікатори локально збережених сесій.</param>
public sealed record SessionExistenceRequestDto(IReadOnlyCollection<Guid> SessionIds);
