using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.User;

namespace ZyunSoft.Identity.Service.Application.Features.User.Services;

/// <summary>
/// Базовий сервіс резервації нікнеймів користувачів.
/// </summary>
public abstract class UserNicknameReservationService(UserRepository userRepository)
{
	/// <summary>
	/// Резервує нікнейм на заданий час.
	/// </summary>
	/// <param name="nickname">Нікнейм.</param>
	/// <param name="authFlowId">Ідентифікатор auth flow, який резервує нікнейм.</param>
	/// <param name="timeToLive">Час життя резервації.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>True, якщо резервацію створено.</returns>
	public abstract Task<bool> TryReserveAsync(
		Nickname nickname,
		Guid authFlowId,
		TimeSpan timeToLive,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Продовжує резервацію нікнейма, якщо вона належить вказаному auth flow.
	/// </summary>
	/// <param name="nickname">Нікнейм.</param>
	/// <param name="authFlowId">Ідентифікатор auth flow.</param>
	/// <param name="timeToLive">Новий час життя резервації.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>True, якщо резервацію продовжено.</returns>
	public abstract Task<bool> RenewAsync(
		Nickname nickname,
		Guid authFlowId,
		TimeSpan timeToLive,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Знімає резервацію нікнейма, якщо вона належить вказаному auth flow.
	/// </summary>
	/// <param name="nickname">Нікнейм.</param>
	/// <param name="authFlowId">Ідентифікатор auth flow.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>True, якщо резервацію знято.</returns>
	public abstract Task<bool> ReleaseAsync(
		Nickname nickname,
		Guid authFlowId,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Перевіряє, чи нікнейм зарезервований.
	/// </summary>
	/// <param name="nickname">Нікнейм.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>True, якщо нікнейм зарезервовано.</returns>
	public abstract Task<bool> IsReservedAsync(Nickname nickname, CancellationToken cancellationToken = default);

	/// <summary>
	/// Перевіряє, чи нікнейм уже зайнятий користувачем або зарезервований.
	/// </summary>
	/// <param name="nickname">Нікнейм.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>True, якщо нікнейм зайнятий.</returns>
	public async Task<bool> IsTakenAsync(Nickname nickname, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(nickname);
		cancellationToken.ThrowIfCancellationRequested();

		Task<bool> existsTask = userRepository.ExistsByNicknameAsync(nickname, cancellationToken);
		Task<bool> reservedTask = IsReservedAsync(nickname, cancellationToken);

		_ = await Task.WhenAll(existsTask, reservedTask);
		return existsTask.Result || reservedTask.Result;
	}
}
