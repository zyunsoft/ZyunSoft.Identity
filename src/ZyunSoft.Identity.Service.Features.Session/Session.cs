using ZyunSoft.Identity.Service.Features.Session.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.SecretHash;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.UserId;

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
		SecretHash secretHash,
		DateTimeOffset? expiresAt = null,
		DateTimeOffset? createdAt = null)
	{
		DateTimeOffset actualCreatedAt = createdAt ?? DateTimeOffset.UtcNow;
		DateTimeOffset actualExpiresAt = expiresAt ?? actualCreatedAt.AddMonths(1);

		return new Session(
			SessionId.NewId(),
			new SessionData(userId, projectId, provider, secretHash, actualCreatedAt, actualExpiresAt));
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
