using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.User.Exceptions;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.UserExternalId;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Domain.User;

/// <summary>
/// Репозиторій для керування користувачами.
/// </summary>
public abstract class UserRepository
{
	/// <summary>
	/// Отримує користувача за внутрішнім ідентифікатором.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор користувача.</param>
	/// <returns>Користувач.</returns>
	/// <exception cref="UserNotFoundException">Виникає, коли користувача не знайдено.</exception>
	public abstract Task<UserAggregate> GetByIdAsync(UserId id);

	/// <summary>
	/// Отримує користувача за зовнішнім UUID ідентифікатором.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор користувача.</param>
	/// <returns>Користувач.</returns>
	/// <exception cref="UserNotFoundException">Виникає, коли користувача не знайдено.</exception>
	public abstract Task<UserAggregate> GetByExternalIdAsync(UserExternalId externalId);

	/// <summary>
	/// Отримує користувача за нікнеймом.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <returns>Користувач.</returns>
	/// <exception cref="UserNotFoundException">Виникає, коли користувача не знайдено.</exception>
	public abstract Task<UserAggregate> GetByNicknameAsync(NicknameValueObject nickname);

	/// <summary>
	/// Знаходить користувача за внутрішнім ідентифікатором.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор користувача.</param>
	/// <returns>Користувач або null.</returns>
	public async Task<UserAggregate?> FindByIdAsync(UserId id)
	{
		try
		{
			return await GetByIdAsync(id);
		}
		catch (UserNotFoundException)
		{
			return null;
		}
	}

	/// <summary>
	/// Знаходить користувача за зовнішнім UUID ідентифікатором.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор користувача.</param>
	/// <returns>Користувач або null.</returns>
	public async Task<UserAggregate?> FindByExternalIdAsync(UserExternalId externalId)
	{
		try
		{
			return await GetByExternalIdAsync(externalId);
		}
		catch (UserNotFoundException)
		{
			return null;
		}
	}

	/// <summary>
	/// Знаходить користувача за нікнеймом.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <returns>Користувач або null.</returns>
	public async Task<UserAggregate?> FindByNicknameAsync(NicknameValueObject nickname)
	{
		try
		{
			return await GetByNicknameAsync(nickname);
		}
		catch (UserNotFoundException)
		{
			return null;
		}
	}

	/// <summary>
	/// Зберігає користувача у репозиторії.
	/// </summary>
	/// <param name="user">Агрегат користувача.</param>
	/// <returns>Завдання збереження користувача.</returns>
	public abstract Task SaveAsync(UserAggregate user);
}
