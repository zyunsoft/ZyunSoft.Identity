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
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач.</returns>
	/// <exception cref="UserNotFoundException">Виникає, коли користувача не знайдено.</exception>
	public abstract Task<UserAggregate> GetByIdAsync(UserIdVO id, CancellationToken cancellationToken = default);

	/// <summary>
	/// Отримує користувача за зовнішнім UUID ідентифікатором.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач.</returns>
	/// <exception cref="UserNotFoundException">Виникає, коли користувача не знайдено.</exception>
	public abstract Task<UserAggregate> GetByExternalIdAsync(
		UserExternalIdVO externalId,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Отримує користувача за нікнеймом.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач.</returns>
	/// <exception cref="UserNotFoundException">Виникає, коли користувача не знайдено.</exception>
	public abstract Task<UserAggregate> GetByNicknameAsync(
		NicknameVO nickname,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Перевіряє, чи існує користувач з таким нікнеймом.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>True, якщо користувач існує.</returns>
	public abstract Task<bool> ExistsByNicknameAsync(
		NicknameVO nickname,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Отримує користувача за зовнішнім акаунтом.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач.</returns>
	/// <exception cref="UserNotFoundException">Виникає, коли користувача не знайдено.</exception>
	public abstract Task<UserAggregate> GetByProviderAsync(
		Provider provider,
		string providerId,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Знаходить користувача за внутрішнім ідентифікатором.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач або null.</returns>
	public async Task<UserAggregate?> FindByIdAsync(UserIdVO id, CancellationToken cancellationToken = default)
	{
		try
		{
			return await GetByIdAsync(id, cancellationToken);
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
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач або null.</returns>
	public async Task<UserAggregate?> FindByExternalIdAsync(
		UserExternalIdVO externalId,
		CancellationToken cancellationToken = default)
	{
		try
		{
			return await GetByExternalIdAsync(externalId, cancellationToken);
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
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач або null.</returns>
	public async Task<UserAggregate?> FindByNicknameAsync(
		NicknameVO nickname,
		CancellationToken cancellationToken = default)
	{
		try
		{
			return await GetByNicknameAsync(nickname, cancellationToken);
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
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач або null.</returns>
	public async Task<UserAggregate?> FindByProviderAsync(
		Provider provider,
		string providerId,
		CancellationToken cancellationToken = default)
	{
		try
		{
			return await GetByProviderAsync(provider, providerId, cancellationToken);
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
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання збереження користувача.</returns>
	public abstract Task SaveAsync(UserAggregate user, CancellationToken cancellationToken = default);
}
