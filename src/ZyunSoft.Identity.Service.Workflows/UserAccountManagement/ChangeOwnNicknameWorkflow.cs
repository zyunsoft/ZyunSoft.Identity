using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation.Exceptions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;

namespace ZyunSoft.Identity.Service.Workflows.UserAccountManagement;

/// <summary>Змінює нікнейм поточного користувача після потрібного підтвердження TOTP.</summary>
public sealed class ChangeOwnNicknameWorkflow(
	UserRepository userRepository,
	UserNicknameReservation nicknameReservation,
	UserTotpAuthentication userTotpAuthentication)
{
	/// <summary>Змінює нікнейм.</summary>
	public async Task ExecuteAsync(
		UserId userId,
		Nickname nickname,
		string? totpCode,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(nickname);

		User user = await userRepository.GetByIdAsync(userId, cancellationToken);
		await userTotpAuthentication.VerifyForAuthenticationAsync(userId, totpCode, cancellationToken);
		if (user.Data.Nickname == nickname)
		{
			return;
		}

		if (await nicknameReservation.IsTakenAsync(nickname, cancellationToken))
		{
			throw new UserNicknameTakenException();
		}

		user.Data.ChangeNickname(nickname);
		_ = await userRepository.SaveAsync(user, cancellationToken);
	}
}
