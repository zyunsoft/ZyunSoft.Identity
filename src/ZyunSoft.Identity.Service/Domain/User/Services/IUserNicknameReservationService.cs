using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;

namespace ZyunSoft.Identity.Service.Domain.User.Services;

/// <summary>
/// Сервіс резервації нікнеймів користувачів.
/// </summary>
public interface IUserNicknameReservationService
{
	/// <summary>
	/// Резервує нікнейм на заданий час.
	/// </summary>
	/// <param name="nickname">Нікнейм.</param>
	/// <param name="authFlowId">Ідентифікатор auth flow, який резервує нікнейм.</param>
	/// <param name="timeToLive">Час життя резервації.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>True, якщо резервацію створено.</returns>
	Task<bool> TryReserveAsync(
		NicknameVO nickname,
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
	Task<bool> RenewAsync(
		NicknameVO nickname,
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
	Task<bool> ReleaseAsync(
		NicknameVO nickname,
		Guid authFlowId,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Перевіряє, чи нікнейм зарезервований.
	/// </summary>
	/// <param name="nickname">Нікнейм.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>True, якщо нікнейм зарезервовано.</returns>
	Task<bool> IsReservedAsync(NicknameVO nickname, CancellationToken cancellationToken = default);
}
