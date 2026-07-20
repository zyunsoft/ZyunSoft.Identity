using SessionAggregate = ZyunSoft.Identity.Service.Features.Session.Session;

namespace ZyunSoft.Identity.Service.Features.Session.Renewal;

/// <summary>Продовжує активну сесію за sliding expiration.</summary>
public sealed class RenewSession(SessionRepository sessionRepository)
{
	private static readonly TimeSpan RenewBeforeExpiration = TimeSpan.FromDays(7);
	private static readonly TimeSpan MinimumRenewInterval = TimeSpan.FromDays(1);

	/// <summary>Продовжує сесію, якщо вона достатньо близька до завершення.</summary>
	/// <param name="session">Успішно автентифікована сесія.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Чи було продовжено сесію.</returns>
	public async Task<bool> ExecuteAsync(SessionAggregate session, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(session);

		DateTimeOffset now = DateTimeOffset.UtcNow;
		if (!session.ShouldRenew(now, RenewBeforeExpiration, MinimumRenewInterval))
		{
			return false;
		}

		session.Renew(now.AddMonths(1), now);
		_ = await sessionRepository.SaveAsync(session, cancellationToken);
		return true;
	}
}
