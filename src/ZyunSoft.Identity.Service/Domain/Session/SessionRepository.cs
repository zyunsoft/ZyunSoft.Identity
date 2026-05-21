using ZyunSoft.Identity.Service.Domain.Session.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ExternalId;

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
	/// <returns>Сесія.</returns>
	/// <exception cref="SessionNotFoundException">Виникає, коли сесію не знайдено.</exception>
	public abstract Task<SessionAggregate> GetByIdAsync(SessionIdVO id);

	/// <summary>
	/// Знаходить сесію за ідентифікатором.
	/// </summary>
	/// <param name="id">Ідентифікатор сесії.</param>
	/// <returns>Сесія або null.</returns>
	public async Task<SessionAggregate?> FindByIdAsync(SessionIdVO id)
	{
		try
		{
			return await GetByIdAsync(id);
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
	/// <returns>Завдання збереження.</returns>
	public abstract Task SaveAsync(SessionAggregate session);

	/// <summary>
	/// Продовжує сесію на дефолтний термін і зберігає зміни.
	/// </summary>
	/// <param name="session">Агрегат сесії.</param>
	/// <returns>Завдання продовження сесії.</returns>
	public async Task RenewAsync(SessionAggregate session)
	{
		ArgumentNullException.ThrowIfNull(session);

		session.Renew();
		await SaveAsync(session);
	}
}
