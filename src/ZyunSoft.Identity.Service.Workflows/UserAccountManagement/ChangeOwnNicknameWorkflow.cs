using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation.Exceptions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserNicknameDelivery;

namespace ZyunSoft.Identity.Service.Workflows.UserAccountManagement;

/// <summary>Змінює нікнейм поточного користувача після потрібного підтвердження TOTP.</summary>
public sealed class ChangeOwnNicknameWorkflow(
	UserRepository userRepository,
	UserNicknameReservation nicknameReservation,
	UserTotpAuthentication userTotpAuthentication,
	PostgreSqlTransaction transaction,
	EnqueueUserNicknameChangedDeliveriesWorkflow enqueueUserNicknameChangedDeliveriesWorkflow)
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

		_ = await transaction.ExecuteAsync(async token =>
		{
			User user = await userRepository.GetByIdAsync(userId, token);
			await userTotpAuthentication.VerifyForAuthenticationAsync(userId, totpCode, token);
			if (user.Data.Nickname == nickname)
			{
				return true;
			}

			if (await nicknameReservation.IsTakenAsync(nickname, token))
			{
				throw new UserNicknameTakenException();
			}

			Nickname previousNickname = user.Data.Nickname;
			user.Data.ChangeNickname(nickname);
			_ = await userRepository.SaveAsync(user, token);
			await enqueueUserNicknameChangedDeliveriesWorkflow.ExecuteAsync(user, previousNickname, token);
			return true;
		}, cancellationToken);
	}
}
