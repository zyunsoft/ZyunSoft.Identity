using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.Session.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Workflows.SessionManagement;

/// <summary>
/// Координує перегляд та відкликання сесій користувача.
/// </summary>
public sealed class SessionManagementWorkflow(
	SessionRepository sessionRepository,
	ProjectRepository projectRepository)
{
	/// <summary>Повертає сторінку активних сесій користувача для вказаного проєкта.</summary>
	public Task<CursorPage<Session, Guid>> GetPageAsync(
		UserId userId,
		ProjectId projectId,
		Guid? cursor,
		bool previous,
		int pageSize,
		CancellationToken cancellationToken = default)
	{
		return sessionRepository.FindActivePageByUserAndProjectAsync(
			userId,
			projectId,
			cursor,
			previous,
			pageSize,
			cancellationToken);
	}

	/// <summary>
	/// Повертає активні сесії користувача, згруповані за проєктами.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="projectId">Необов'язковий фільтр за проєктом.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Групи активних сесій.</returns>
	public async Task<IReadOnlyCollection<UserSessionProjectGroup>> GetAsync(
		UserId userId,
		ProjectId? projectId = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);

		IReadOnlyCollection<Session> sessions = await sessionRepository.FindActiveByUserIdAsync(userId, cancellationToken);
		IEnumerable<IGrouping<ProjectId, Session>> groups = sessions
			.Where(session => projectId is null || session.Data.ProjectId == projectId)
			.GroupBy(session => session.Data.ProjectId);

		Task<UserSessionProjectGroup?>[] loadingGroups = [.. groups.Select(group => CreateGroupAsync(group, cancellationToken))];
		UserSessionProjectGroup?[] loadedGroups = await Task.WhenAll(loadingGroups);
		return [.. loadedGroups
			.Where(static group => group is not null)
			.Select(static group => group!)];
	}

	/// <summary>
	/// Видаляє активну сесію користувача, крім поточної.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="sessionId">Ідентифікатор сесії для видалення.</param>
	/// <param name="currentSessionId">Ідентифікатор сесії, з якої виконано запит.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Завдання видалення.</returns>
	/// <exception cref="CurrentSessionDeletionNotAllowedException">Виникає при спробі видалити поточну сесію.</exception>
	public async Task DeleteAsync(
		UserId userId,
		SessionId sessionId,
		SessionId currentSessionId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(sessionId);
		ArgumentNullException.ThrowIfNull(currentSessionId);

		if (sessionId == currentSessionId)
		{
			throw new CurrentSessionDeletionNotAllowedException();
		}

		Session session = await sessionRepository.GetByIdAsync(sessionId, cancellationToken);
		if (session.Data.UserId != userId)
		{
			throw new SessionNotFoundException();
		}

		await sessionRepository.DeleteAsync(session.Id, cancellationToken);
	}

	/// <summary>
	/// Завершує всі інші активні сесії користувача, за потреби лише в одному проєкті.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="currentSessionId">Ідентифікатор поточної сесії, яку не можна завершувати.</param>
	/// <param name="projectId">Необов'язкове обмеження одним проєктом.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Кількість завершених сесій.</returns>
	public async Task<int> DeleteOthersAsync(
		UserId userId,
		SessionId currentSessionId,
		ProjectId? projectId = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(currentSessionId);

		IReadOnlyCollection<Session> sessions = await sessionRepository.FindActiveByUserIdAsync(userId, cancellationToken);
		Session[] sessionsToDelete = [.. sessions.Where(session =>
			session.Id != currentSessionId &&
			(projectId is null || session.Data.ProjectId == projectId))];

		foreach (Session session in sessionsToDelete)
		{
			await sessionRepository.DeleteAsync(session.Id, cancellationToken);
		}

		return sessionsToDelete.Length;
	}

	private async Task<UserSessionProjectGroup?> CreateGroupAsync(
		IGrouping<ProjectId, Session> group,
		CancellationToken cancellationToken)
	{
		Project? project = await projectRepository.FindByIdAsync(group.Key, cancellationToken);
		return project is null ? null : new UserSessionProjectGroup(project, [.. group]);
	}
}

/// <summary>
/// Активні сесії користувача для одного проєкта.
/// </summary>
/// <param name="Project">Проєкт, для якого створено сесії.</param>
/// <param name="Sessions">Активні сесії проєкта.</param>
public sealed record UserSessionProjectGroup(Project Project, IReadOnlyCollection<Session> Sessions);
