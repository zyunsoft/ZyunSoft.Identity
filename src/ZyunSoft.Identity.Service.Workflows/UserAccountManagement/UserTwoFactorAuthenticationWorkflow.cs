using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserTwoFactorDelivery;

namespace ZyunSoft.Identity.Service.Workflows.UserAccountManagement;

/// <summary>Змінює стан 2FA та атомарно створює події для проєктів користувача.</summary>
public sealed class UserTwoFactorAuthenticationWorkflow(
	UserTotpAuthentication userTotpAuthentication,
	PostgreSqlTransaction transaction,
	EnqueueUserTwoFactorAuthenticationChangedDeliveriesWorkflow enqueueDeliveries)
{
	/// <summary>Увімкнює 2FA і створює події для проєктів користувача.</summary>
	public async Task EnableAsync(UserId userId, string secret, TotpCode code, CancellationToken cancellationToken = default)
	{
		_ = await transaction.ExecuteAsync(async token =>
		{
			User user = await userTotpAuthentication.EnableAsync(userId, secret, code, token);
			await enqueueDeliveries.ExecuteAsync(user, true, token);
			return true;
		}, cancellationToken);
	}

	/// <summary>Вимикає 2FA і створює події для проєктів користувача.</summary>
	public async Task DisableAsync(UserId userId, TotpCode code, CancellationToken cancellationToken = default)
	{
		_ = await transaction.ExecuteAsync(async token =>
		{
			User user = await userTotpAuthentication.DisableAsync(userId, code, token);
			await enqueueDeliveries.ExecuteAsync(user, false, token);
			return true;
		}, cancellationToken);
	}
}
