using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Workflows.UserNotifications;

/// <summary>Завершує власну сесію після підтвердження через прив'язаний Telegram.</summary>
public sealed class TerminateSessionFromTelegramWorkflow(
	UserRepository userRepository,
	SessionRepository sessionRepository)
{
	/// <summary>Перевіряє, чи існує сесія, яку цей Telegram-користувач може завершити.</summary>
	public async Task<bool> CanExecuteAsync(
		long telegramUserId,
		SessionId sessionId,
		CancellationToken cancellationToken = default)
	{
		return await FindOwnedSessionAsync(telegramUserId, sessionId, cancellationToken) is not null;
	}

	/// <summary>Завершує сесію, якщо Telegram належить її користувачу.</summary>
	public async Task<bool> ExecuteAsync(
		long telegramUserId,
		SessionId sessionId,
		CancellationToken cancellationToken = default)
	{
		Session? session = await FindOwnedSessionAsync(telegramUserId, sessionId, cancellationToken);
		if (session is null)
		{
			return false;
		}

		await sessionRepository.DeleteAsync(session.Id, cancellationToken);
		return true;
	}

	private async Task<Session?> FindOwnedSessionAsync(
		long telegramUserId,
		SessionId sessionId,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(sessionId);
		User? user = await userRepository.FindByProviderAsync(
			Provider.Telegram,
			telegramUserId.ToString(System.Globalization.CultureInfo.InvariantCulture),
			cancellationToken);
		if (user is null)
		{
			return null;
		}

		Session? session = await sessionRepository.FindByIdAsync(sessionId, cancellationToken);
		return session?.Data.UserId == user.Id ? session : null;
	}
}
