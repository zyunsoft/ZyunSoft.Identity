namespace ZyunSoft.Identity.Service.Features.Session.Logout;

/// <summary>
/// Завершує активну сесію.
/// </summary>
public sealed class LogoutSession(SessionRepository sessionRepository)
{
	/// <summary>
	/// Видаляє сесію за ідентифікатором.
	/// </summary>
	/// <param name="sessionId">Ідентифікатор сесії.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання завершення сесії.</returns>
	public Task ExecuteAsync(SessionId sessionId, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(sessionId);

		return sessionRepository.DeleteAsync(sessionId, cancellationToken);
	}
}
