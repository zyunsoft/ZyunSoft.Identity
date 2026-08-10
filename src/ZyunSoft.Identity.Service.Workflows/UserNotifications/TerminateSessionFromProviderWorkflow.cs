using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Workflows.UserNotifications;

/// <summary>Завершує власну сесію після підтвердження через прив'язаний провайдер.</summary>
public sealed class TerminateSessionFromProviderWorkflow(
	UserRepository userRepository,
	SessionRepository sessionRepository)
{
	/// <summary>Перевіряє, чи може зовнішній провайдер завершити сесію користувача.</summary>
	public async Task<bool> CanExecuteAsync(
		Provider provider,
		string providerId,
		SessionId sessionId,
		CancellationToken cancellationToken = default)
	{
		return await FindOwnedSessionAsync(provider, providerId, sessionId, cancellationToken) is not null;
	}

	/// <summary>Завершує сесію через зовнішній провайдер.</summary>
	public async Task<bool> ExecuteAsync(
		Provider provider,
		string providerId,
		SessionId sessionId,
		CancellationToken cancellationToken = default)
	{
		Session? session = await FindOwnedSessionAsync(provider, providerId, sessionId, cancellationToken);
		if (session is null)
		{
			return false;
		}

		await sessionRepository.DeleteAsync(session.Id, cancellationToken);
		return true;
	}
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

	/// <summary>Повертає кількість активних сесій користувача, прив'язаного до Telegram.</summary>
	public async Task<int> GetActiveSessionCountAsync(
		long telegramUserId,
		CancellationToken cancellationToken = default)
	{
		User? user = await FindUserAsync(telegramUserId, cancellationToken);
		if (user is null)
		{
			return 0;
		}

		IReadOnlyCollection<Session> sessions = await sessionRepository.FindActiveByUserIdAsync(user.Id, cancellationToken);
		return sessions.Count;
	}

	/// <summary>Завершує всі активні сесії користувача, прив'язаного до Telegram.</summary>
	public async Task<IReadOnlyCollection<SessionId>> ExecuteAllAsync(
		long telegramUserId,
		CancellationToken cancellationToken = default)
	{
		User? user = await FindUserAsync(telegramUserId, cancellationToken);
		if (user is null)
		{
			return [];
		}

		IReadOnlyCollection<Session> sessions = await sessionRepository.FindActiveByUserIdAsync(user.Id, cancellationToken);
		foreach (Session session in sessions)
		{
			await sessionRepository.DeleteAsync(session.Id, cancellationToken);
		}

		return [.. sessions.Select(static session => session.Id)];
	}

	/// <summary>Повертає кількість активних сесій користувача за будь-яким провайдером.</summary>
	public async Task<int> GetActiveSessionCountAsync(
		Provider provider,
		string providerId,
		CancellationToken cancellationToken = default)
	{
		User? user = await userRepository.FindByProviderAsync(provider, providerId, cancellationToken);
		if (user is null)
		{
			return 0;
		}

		return (await sessionRepository.FindActiveByUserIdAsync(user.Id, cancellationToken)).Count;
	}

	/// <summary>Завершує всі активні сесії користувача за будь-яким провайдером.</summary>
	public async Task<IReadOnlyCollection<SessionId>> ExecuteAllAsync(
		Provider provider,
		string providerId,
		CancellationToken cancellationToken = default)
	{
		User? user = await userRepository.FindByProviderAsync(provider, providerId, cancellationToken);
		if (user is null)
		{
			return [];
		}

		IReadOnlyCollection<Session> sessions = await sessionRepository.FindActiveByUserIdAsync(user.Id, cancellationToken);
		foreach (Session session in sessions)
		{
			await sessionRepository.DeleteAsync(session.Id, cancellationToken);
		}

		return [.. sessions.Select(static session => session.Id)];
	}

	private async Task<Session?> FindOwnedSessionAsync(
		long telegramUserId,
		SessionId sessionId,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(sessionId);
		User? user = await FindUserAsync(telegramUserId, cancellationToken);
		if (user is null)
		{
			return null;
		}

		Session? session = await sessionRepository.FindByIdAsync(sessionId, cancellationToken);
		return session?.Data.UserId == user.Id ? session : null;
	}

	private async Task<Session?> FindOwnedSessionAsync(
		Provider provider,
		string providerId,
		SessionId sessionId,
		CancellationToken cancellationToken)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
		ArgumentNullException.ThrowIfNull(sessionId);
		User? user = await userRepository.FindByProviderAsync(provider, providerId, cancellationToken);
		if (user is null)
		{
			return null;
		}

		Session? session = await sessionRepository.FindByIdAsync(sessionId, cancellationToken);
		return session?.Data.UserId == user.Id ? session : null;
	}

	private Task<User?> FindUserAsync(long telegramUserId, CancellationToken cancellationToken)
	{
		return userRepository.FindByProviderAsync(
			Provider.Telegram,
			telegramUserId.ToString(System.Globalization.CultureInfo.InvariantCulture),
			cancellationToken);
	}
}
