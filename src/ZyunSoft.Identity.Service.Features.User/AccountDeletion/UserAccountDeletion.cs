using ZyunSoft.Identity.Service.Features.User.AccountDeletion.Exceptions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;

namespace ZyunSoft.Identity.Service.Features.User.AccountDeletion;

/// <summary>
/// Виконує незворотне видалення облікового запису користувача.
/// </summary>
public sealed class UserAccountDeletion(
	UserRepository userRepository,
	UserTotpAuthentication userTotpAuthentication)
{
	/// <summary>
	/// Перевіряє підтвердження та видаляє обліковий запис.
	/// </summary>
	/// <param name="user">Користувач, який видаляє свій обліковий запис.</param>
	/// <param name="confirmationNickname">Ім'я користувача для підтвердження.</param>
	/// <param name="totpCode">Код TOTP, якщо двоетапну перевірку увімкнено.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання видалення.</returns>
	/// <exception cref="UserDeletionConfirmationInvalidException">Виникає, коли ім'я користувача не збігається.</exception>
	public async Task DeleteAsync(
		User user,
		string? confirmationNickname,
		string? totpCode,
		CancellationToken cancellationToken = default)
	{
		await ValidateAsync(user, confirmationNickname, totpCode, cancellationToken);
		await userRepository.DeleteAsync(user.Id, cancellationToken);
	}

	/// <summary>Перевіряє підтвердження видалення без зміни стану.</summary>
	public async Task ValidateAsync(
		User user,
		string? confirmationNickname,
		string? totpCode,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(user);

		if (!string.Equals(user.Data.Nickname.Value, confirmationNickname?.Trim().ToLowerInvariant(), StringComparison.Ordinal))
		{
			throw new UserDeletionConfirmationInvalidException();
		}

		await userTotpAuthentication.VerifyForAuthenticationAsync(user.Id, totpCode, cancellationToken);
	}
}
