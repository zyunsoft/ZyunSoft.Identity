using ZyunSoft.Identity.Service.Features.Session.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.SecretHash;

namespace ZyunSoft.Identity.Service.Features.Session;

/// <summary>
/// Агрегат сесії.
/// </summary>
public sealed class Session
{
	/// <summary>
	/// Ідентифікатор сесії.
	/// </summary>
	public SessionId Id { get; }

	/// <summary>
	/// Всі дані сесії.
	/// </summary>
	public SessionData Data { get; }

	internal Session(SessionId id, SessionData data)
	{
		ArgumentNullException.ThrowIfNull(id);
		ArgumentNullException.ThrowIfNull(data);

		Id = id;
		Data = data;
	}

	/// <summary>
	/// Створює нову сесію.
	/// </summary>
	public static Session Create(
		UserId userId,
		ProjectId projectId,
		Provider provider,
		IpAddress ipAddress,
		SecretHash secretHash,
		DateTimeOffset? expiresAt = null,
		DateTimeOffset? createdAt = null)
	{
		DateTimeOffset actualCreatedAt = createdAt ?? DateTimeOffset.UtcNow;
		DateTimeOffset actualExpiresAt = expiresAt ?? actualCreatedAt.AddMonths(1);

		return new Session(
			SessionId.NewId(),
			new SessionData(userId, projectId, provider, ipAddress, secretHash, actualCreatedAt, actualCreatedAt, actualExpiresAt));
	}

	/// <summary>
	/// Перевіряє, чи активна сесія.
	/// </summary>
	public bool IsActive(DateTimeOffset utcNow)
	{
		return utcNow < Data.ExpiresAt;
	}

	/// <summary>
	/// Перевіряє, чи можна використати сесію для автентифікації проєкта.
	/// </summary>
	public bool CanAuthenticateFor(ProjectId projectId, string secretHash)
	{
		ArgumentNullException.ThrowIfNull(projectId);

		return Data.ProjectId.Value == projectId.Value
			&& Data.SecretHash.Matches(secretHash);
	}

	/// <summary>Визначає, чи потрібно продовжити активну сесію.</summary>
	/// <param name="now">Поточний момент часу.</param>
	/// <param name="renewBeforeExpiration">Період до завершення, у якому дозволене продовження.</param>
	/// <param name="minimumRenewInterval">Мінімальна пауза між продовженнями.</param>
	/// <returns>Чи потрібно продовжити сесію.</returns>
	public bool ShouldRenew(
		DateTimeOffset now,
		TimeSpan renewBeforeExpiration,
		TimeSpan minimumRenewInterval)
	{
		if (renewBeforeExpiration <= TimeSpan.Zero || minimumRenewInterval < TimeSpan.Zero)
		{
			throw new ArgumentOutOfRangeException(nameof(renewBeforeExpiration));
		}

		return IsActive(now)
			&& Data.ExpiresAt - now <= renewBeforeExpiration
			&& now - Data.LastRenewedAt >= minimumRenewInterval;
	}

	/// <summary>
	/// Оновлює термін дії сесії.
	/// </summary>
	public void Renew(DateTimeOffset expiresAt, DateTimeOffset renewedAt)
	{
		if (renewedAt < Data.CreatedAt || expiresAt <= renewedAt)
		{
			throw new SessionExpiresAtInvalidException();
		}

		Data.LastRenewedAt = renewedAt;
		Data.ExpiresAt = expiresAt;
	}

	/// <summary>
	/// Продовжує термін дії сесії на 1 місяць від поточного моменту.
	/// </summary>
	public void Renew()
	{
		DateTimeOffset now = DateTimeOffset.UtcNow;
		Renew(now.AddMonths(1), now);
	}
}
