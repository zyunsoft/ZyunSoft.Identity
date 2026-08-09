using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;

/// <summary>
/// Керує підключенням та перевіркою TOTP користувача.
/// </summary>
public sealed class UserTotpAuthentication(
	UserRepository userRepository,
	TotpAuthentication totpAuthentication)
{
	/// <summary>
	/// Створює дані для підключення TOTP.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Секрет і otpauth-посилання.</returns>
	/// <exception cref="TotpAlreadyEnabledException">Виникає, коли TOTP уже увімкнено.</exception>
	public async Task<TotpSetup> BeginSetupAsync(UserId userId, CancellationToken cancellationToken = default)
	{
		User user = await userRepository.GetByIdAsync(userId, cancellationToken);
		if (user.Data.HasTotp)
		{
			throw new TotpAlreadyEnabledException();
		}

		return TotpAuthentication.CreateSetup(user.Data.Nickname.Value);
	}

	/// <summary>
	/// Відтворює otpauth-посилання для ще не підтвердженого секрету TOTP.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="secret">Незахищений секрет TOTP у Base32.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Посилання для застосунку-автентифікатора.</returns>
	public async Task<Uri> RestoreSetupUriAsync(
		UserId userId,
		string secret,
		CancellationToken cancellationToken = default)
	{
		User user = await userRepository.GetByIdAsync(userId, cancellationToken);
		if (user.Data.HasTotp)
		{
			throw new TotpAlreadyEnabledException();
		}

		return TotpAuthentication.CreateSetupUri(user.Data.Nickname.Value, secret);
	}

	/// <summary>
	/// Перевіряє та зберігає новий TOTP-секрет.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="secret">Незахищений секрет TOTP у Base32.</param>
	/// <param name="code">Код з застосунку-автентифікатора.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Завдання ввімкнення TOTP.</returns>
	public async Task<User> EnableAsync(
		UserId userId,
		string secret,
		TotpCode code,
		CancellationToken cancellationToken = default)
	{
		User user = await userRepository.GetByIdAsync(userId, cancellationToken);
		if (user.Data.HasTotp)
		{
			throw new TotpAlreadyEnabledException();
		}

		TotpAuthentication.Verify(secret, code);
		user.EnableTotp(totpAuthentication.ProtectSecret(secret));
		_ = await userRepository.SaveAsync(user, cancellationToken);
		return user;
	}

	/// <summary>
	/// Перевіряє TOTP-код користувача, якщо двофакторну перевірку увімкнено.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="code">Код з застосунку-автентифікатора.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Завдання перевірки.</returns>
	public async Task VerifyForAuthenticationAsync(
		UserId userId,
		string? code,
		CancellationToken cancellationToken = default)
	{
		User user = await userRepository.GetByIdAsync(userId, cancellationToken);
		if (user.Data.HasTotp)
		{
			totpAuthentication.VerifyProtected(user.GetRequiredProtectedTotpSecret(), new TotpCode(code ?? string.Empty));
		}
	}

	/// <summary>
	/// Вимикає TOTP після перевірки поточного коду.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="code">Код з застосунку-автентифікатора.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Завдання вимкнення TOTP.</returns>
	public async Task<User> DisableAsync(
		UserId userId,
		TotpCode code,
		CancellationToken cancellationToken = default)
	{
		User user = await userRepository.GetByIdAsync(userId, cancellationToken);
		var protectedSecret = user.GetRequiredProtectedTotpSecret();
		totpAuthentication.VerifyProtected(protectedSecret, code);
		user.DisableTotp();
		_ = await userRepository.SaveAsync(user, cancellationToken);
		return user;
	}

	/// <summary>
	/// Визначає, чи потрібен TOTP-код для користувача.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Чи увімкнено TOTP.</returns>
	public async Task<bool> IsEnabledAsync(UserId userId, CancellationToken cancellationToken = default)
	{
		User user = await userRepository.GetByIdAsync(userId, cancellationToken);
		return user.Data.HasTotp;
	}
}
