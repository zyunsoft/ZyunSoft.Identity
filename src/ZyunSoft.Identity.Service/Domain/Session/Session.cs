using ZyunSoft.Identity.Service.Domain.Session.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Fingerprint;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.SessionId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Domain.Session;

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
		Fingerprint fingerprint,
		DateTimeOffset? expiresAt = null,
		DateTimeOffset? createdAt = null)
	{
		DateTimeOffset actualCreatedAt = createdAt ?? DateTimeOffset.UtcNow;
		DateTimeOffset actualExpiresAt = expiresAt ?? actualCreatedAt.AddMonths(1);

		return new Session(
			SessionId.NewId(),
			new SessionData(userId, projectId, provider, fingerprint, actualCreatedAt, actualExpiresAt));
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
	public bool CanAuthenticateFor(ProjectId projectId, string fingerprint)
	{
		ArgumentNullException.ThrowIfNull(projectId);

		return Data.ProjectId.Value == projectId.Value
			&& Data.Fingerprint.Matches(fingerprint);
	}

	/// <summary>
	/// Оновлює термін дії сесії.
	/// </summary>
	public void Renew(DateTimeOffset expiresAt)
	{
		if (expiresAt <= Data.CreatedAt)
		{
			throw new SessionExpiresAtInvalidException();
		}

		Data.ExpiresAt = expiresAt;
	}

	/// <summary>
	/// Продовжує термін дії сесії на 1 місяць від поточного моменту.
	/// </summary>
	public void Renew()
	{
		Renew(DateTimeOffset.UtcNow.AddMonths(1));
	}
}
