using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.Session.ProjectAccess;

/// <summary>Зберігає історію доступу користувачів до проєктів.</summary>
public abstract class UserProjectAccessRepository
{
	/// <summary>Фіксує успішну автентифікацію користувача в проєкті.</summary>
	public abstract Task RecordAsync(
		UserId userId,
		ProjectId projectId,
		DateTimeOffset authenticatedAt,
		CancellationToken cancellationToken = default);

	/// <summary>Повертає проєкти, у яких користувач колись мав сесію.</summary>
	public abstract Task<IReadOnlyCollection<ProjectId>> FindProjectIdsByUserIdAsync(
		UserId userId,
		CancellationToken cancellationToken = default);
}
