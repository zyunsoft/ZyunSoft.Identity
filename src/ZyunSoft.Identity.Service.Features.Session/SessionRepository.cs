using ZyunSoft.Identity.Service.Features.Session.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.Session;

/// <summary>
/// Репозиторій для керування сесіями.
/// </summary>
public abstract class SessionRepository
{
	/// <summary>
	/// Отримує сесію за ідентифікатором.
	/// </summary>
	/// <param name="id">Ідентифікатор сесії.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Сесія.</returns>
	/// <exception cref="SessionNotFoundException">Виникає, коли сесію не знайдено.</exception>
	public async Task<Session> GetByIdAsync(SessionId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		return await FindByIdAsync(id, cancellationToken)
			?? throw new SessionNotFoundException();
	}

	/// <summary>
	/// Знаходить сесію за ідентифікатором.
	/// </summary>
	/// <param name="id">Ідентифікатор сесії.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Сесія або null.</returns>
	public abstract Task<Session?> FindByIdAsync(SessionId id, CancellationToken cancellationToken = default);

	/// <summary>
	/// Повертає всі активні сесії користувача.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Активні сесії користувача.</returns>
	public abstract Task<IReadOnlyCollection<Session>> FindActiveByUserIdAsync(
		UserId userId,
		CancellationToken cancellationToken = default);

	/// <summary>Повертає сторінку активних сесій користувача в одному проєкті.</summary>
	public abstract Task<CursorPage<Session, Guid>> FindActivePageByUserAndProjectAsync(
		UserId userId,
		ProjectId projectId,
		Guid? cursor,
		bool previous,
		int pageSize,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Повертає всі сесії користувача, зокрема прострочені.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Усі сесії користувача.</returns>
	public abstract Task<IReadOnlyCollection<Session>> FindByUserIdAsync(
		UserId userId,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Перевіряє наявність хоча б однієї активної сесії користувача в проєкті.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="projectId">Ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns><see langword="true"/>, якщо активна сесія існує.</returns>
	public abstract Task<bool> HasActiveForUserAndProjectAsync(
		UserId userId,
		ProjectId projectId,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Повертає ідентифікатори активних сесій, що належать указаному проєкту.
	/// </summary>
	/// <param name="ids">Ідентифікатори сесій для перевірки.</param>
	/// <param name="projectId">Ідентифікатор проєкта-власника.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Ідентифікатори сесій, які досі активні у проєкті.</returns>
	public abstract Task<IReadOnlySet<SessionId>> FindExistingActiveIdsByProjectIdAsync(
		IReadOnlyCollection<SessionId> ids,
		ProjectId projectId,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Рахує унікальних користувачів з активними сесіями для заданих проєктів.
	/// </summary>
	/// <param name="projectIds">Ідентифікатори проєктів.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Кількість активних користувачів за ідентифікатором проєкта.</returns>
	public abstract Task<IReadOnlyDictionary<ProjectId, int>> CountActiveUsersByProjectIdsAsync(
		IReadOnlyCollection<ProjectId> projectIds,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Зберігає агрегат сесії.
	/// </summary>
	/// <param name="session">Агрегат сесії.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Ідентифікатор збереженої сесії.</returns>
	public Task<SessionId> SaveAsync(Session session, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(session);

		return SaveAsync(session.Data, session.Id, cancellationToken);
	}

	/// <summary>
	/// Зберігає дані сесії.
	/// </summary>
	/// <param name="data">Дані сесії.</param>
	/// <param name="id">Ідентифікатор сесії, якщо він уже існує.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Ідентифікатор збереженої сесії.</returns>
	public abstract Task<SessionId> SaveAsync(
		SessionData data,
		SessionId? id = null,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Видаляє сесію.
	/// </summary>
	/// <param name="id">Ідентифікатор сесії.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання видалення.</returns>
	/// <remarks>
	/// Реалізація одночасно із видаленням створює outbox-подію завершення сесії.
	/// Тому всі сценарії відкликання сесій мають використовувати саме цей метод.
	/// </remarks>
	public abstract Task DeleteAsync(SessionId id, CancellationToken cancellationToken = default);

	/// <summary>Видаляє всі прострочені сесії.</summary>
	/// <param name="now">Поточний момент часу.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Завдання очищення.</returns>
	public abstract Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default);

	/// <summary>
	/// Продовжує сесію на дефолтний термін і зберігає зміни.
	/// </summary>
	/// <param name="session">Агрегат сесії.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Завдання продовження сесії.</returns>
	public async Task RenewAsync(Session session, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(session);

		session.Renew();
		_ = await SaveAsync(session, cancellationToken);
	}
}
