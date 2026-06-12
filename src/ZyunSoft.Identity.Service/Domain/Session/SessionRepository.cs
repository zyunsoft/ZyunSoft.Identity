using ZyunSoft.Identity.Service.Domain.Session.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.SessionId;

namespace ZyunSoft.Identity.Service.Domain.Session;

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
	public abstract Task<SessionAggregate> GetByIdAsync(SessionIdVO id, CancellationToken cancellationToken = default);

	/// <summary>
	/// Знаходить сесію за ідентифікатором.
	/// </summary>
	/// <param name="id">Ідентифікатор сесії.</param>
	/// <returns>Сесія або null.</returns>
	public async Task<SessionAggregate?> FindByIdAsync(SessionIdVO id, CancellationToken cancellationToken = default)
	{
		try
		{
			return await GetByIdAsync(id, cancellationToken);
		}
		catch (SessionNotFoundException)
		{
			return null;
		}
	}

	/// <summary>
	/// Зберігає сесію.
	/// </summary>
	/// <param name="session">Агрегат сесії.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання збереження.</returns>
	public abstract Task SaveAsync(SessionAggregate session, CancellationToken cancellationToken = default);

	/// <summary>
	/// Продовжує сесію на дефолтний термін і зберігає зміни.
	/// </summary>
	/// <param name="session">Агрегат сесії.</param>
	/// <returns>Завдання продовження сесії.</returns>
	public async Task RenewAsync(SessionAggregate session, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(session);

		session.Renew();
		await SaveAsync(session, cancellationToken);
	}
}
