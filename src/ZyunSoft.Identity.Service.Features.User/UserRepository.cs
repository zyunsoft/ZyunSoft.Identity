using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;

namespace ZyunSoft.Identity.Service.Features.User;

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
	public async Task<User> GetByIdAsync(UserId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		return await FindByIdAsync(id, cancellationToken)
			?? throw new UserNotFoundException();
	}

	/// <summary>
	/// Отримує користувача за зовнішнім UUID ідентифікатором.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач.</returns>
	/// <exception cref="UserNotFoundException">Виникає, коли користувача не знайдено.</exception>
	public async Task<User> GetByExternalIdAsync(
		UserExternalId externalId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(externalId);

		return await FindByExternalIdAsync(externalId, cancellationToken)
			?? throw new UserNotFoundException();
	}

	/// <summary>
	/// Отримує користувача за нікнеймом.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач.</returns>
	/// <exception cref="UserNotFoundException">Виникає, коли користувача не знайдено.</exception>
	public async Task<User> GetByNicknameAsync(
		Nickname nickname,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(nickname);

		return await FindByNicknameAsync(nickname, cancellationToken)
			?? throw new UserNotFoundException();
	}

	/// <summary>
	/// Перевіряє, чи існує користувач з таким нікнеймом.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>True, якщо користувач існує.</returns>
	public abstract Task<bool> ExistsByNicknameAsync(
		Nickname nickname,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Отримує користувача за зовнішнім акаунтом.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач.</returns>
	/// <exception cref="UserNotFoundException">Виникає, коли користувача не знайдено.</exception>
	public async Task<User> GetByProviderAsync(
		Provider provider,
		string providerId,
		CancellationToken cancellationToken = default)
	{
		return await FindByProviderAsync(provider, providerId, cancellationToken)
			?? throw new UserNotFoundException();
	}

	/// <summary>
	/// Знаходить користувача за внутрішнім ідентифікатором.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач або null.</returns>
	public abstract Task<User?> FindByIdAsync(UserId id, CancellationToken cancellationToken = default);

	/// <summary>
	/// Знаходить користувача за зовнішнім UUID ідентифікатором.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач або null.</returns>
	public abstract Task<User?> FindByExternalIdAsync(
		UserExternalId externalId,
		CancellationToken cancellationToken = default);

	/// <summary>Повертає UUID користувачів, що існують серед переданих ідентифікаторів.</summary>
	public abstract Task<IReadOnlySet<UserExternalId>> FindExistingExternalIdsAsync(
		IReadOnlyCollection<UserExternalId> externalIds,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Знаходить користувача за нікнеймом.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач або null.</returns>
	public abstract Task<User?> FindByNicknameAsync(
		Nickname nickname,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Знаходить користувача за зовнішнім акаунтом.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Користувач або null.</returns>
	public abstract Task<User?> FindByProviderAsync(
		Provider provider,
		string providerId,
		CancellationToken cancellationToken = default);

	/// <summary>Шукає користувачів за нікнеймом, UUID або ідентифікатором зовнішнього акаунта.</summary>
	public abstract Task<IReadOnlyCollection<User>> SearchAsync(
		string query,
		int limit,
		CancellationToken cancellationToken = default);

	/// <summary>Шукає сторінку користувачів за курсором внутрішнього ідентифікатора.</summary>
	public abstract Task<SharedKernel.Pagination.CursorPage<User>> SearchPageAsync(
		string query,
		long? cursor,
		bool previous,
		int pageSize,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Зберігає агрегат користувача.
	/// </summary>
	/// <param name="user">Агрегат користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Внутрішній ідентифікатор збереженого користувача.</returns>
	public Task<UserId> SaveAsync(User user, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(user);

		UserId? id = user.Id.IsNew ? null : user.Id;
		return SaveAsync(user.Data, id, cancellationToken);
	}

	/// <summary>
	/// Зберігає дані користувача.
	/// </summary>
	/// <param name="data">Дані користувача.</param>
	/// <param name="id">Внутрішній ідентифікатор користувача, якщо він уже існує.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Внутрішній ідентифікатор збереженого користувача.</returns>
	public abstract Task<UserId> SaveAsync(
		UserData data,
		UserId? id = null,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Видаляє користувача за внутрішнім ідентифікатором.
	/// </summary>
	/// <param name="id">Ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання видалення.</returns>
	public abstract Task DeleteAsync(UserId id, CancellationToken cancellationToken = default);
}
