using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;
using ZyunSoft.Identity.Service.Domain.User.Exceptions;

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
	public abstract Task<UserAggregate> GetByIdAsync(UserIdVO id);

	/// <summary>
	/// Отримує користувача за зовнішнім UUID ідентифікатором.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор користувача.</param>
	/// <returns>Користувач.</returns>
	/// <exception cref="UserNotFoundException">Виникає, коли користувача не знайдено.</exception>
	public abstract Task<UserAggregate> GetByExternalIdAsync(UserExternalIdVO externalId);

	/// <summary>
	/// Отримує користувача за нікнеймом.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <returns>Користувач.</returns>
	/// <exception cref="UserNotFoundException">Виникає, коли користувача не знайдено.</exception>
	public abstract Task<UserAggregate> GetByNicknameAsync(NicknameVO nickname);

	/// <summary>
	/// Перевіряє, чи існує користувач з таким нікнеймом.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <returns>True, якщо користувач існує.</returns>
	public abstract Task<bool> ExistsByNicknameAsync(NicknameVO nickname);

	/// <summary>
	/// Отримує користувача за зовнішнім акаунтом.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <returns>Користувач.</returns>
	/// <exception cref="UserNotFoundException">Виникає, коли користувача не знайдено.</exception>
	public abstract Task<UserAggregate> GetByProviderAsync(Provider provider, string providerId);

	/// <summary>
	/// Знаходить користувача за внутрішнім ідентифікатором.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор користувача.</param>
	/// <returns>Користувач або null.</returns>
	public async Task<UserAggregate?> FindByIdAsync(UserIdVO id)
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
	public async Task<UserAggregate?> FindByExternalIdAsync(UserExternalIdVO externalId)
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
	public async Task<UserAggregate?> FindByNicknameAsync(NicknameVO nickname)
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
	/// Знаходить користувача за зовнішнім акаунтом.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <returns>Користувач або null.</returns>
	public async Task<UserAggregate?> FindByProviderAsync(Provider provider, string providerId)
	{
		try
		{
			return await GetByProviderAsync(provider, providerId);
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
