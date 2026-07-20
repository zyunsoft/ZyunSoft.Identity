using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Platform.Cryptography.Hashing;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

using SessionAggregate = ZyunSoft.Identity.Service.Features.Session.Session;

namespace ZyunSoft.Identity.Service.Http.Authentication.Session;
/// <summary>
/// Автентифікує сесію для API-запитів цільового проєкта.
/// </summary>
public sealed class SessionAuthenticator(
	SessionRepository sessionRepository,
	ISecretHasher secretHasher)
{
	/// <summary>
	/// Повертає активну сесію, якщо вона належить проєкту та має чинний секрет.
	/// </summary>
	/// <param name="sessionId">Ідентифікатор сесії.</param>
	/// <param name="projectId">Ідентифікатор автентифікованого проєкта.</param>
	/// <param name="secret">Незахищений секрет сесії.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Автентифікована сесія або <see langword="null"/>.</returns>
	public async Task<SessionAggregate?> AuthenticateAsync(
		Guid sessionId,
		ProjectId projectId,
		string? secret,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		if (string.IsNullOrWhiteSpace(secret))
		{
			return null;
		}

		SessionAggregate? session = await sessionRepository.FindByIdAsync(new SessionId(sessionId), cancellationToken);
		if (session is null || !session.IsActive(DateTimeOffset.UtcNow))
		{
			return null;
		}

		return session.CanAuthenticateFor(projectId, secretHasher.Hash(secret)) ? session : null;
	}
}
