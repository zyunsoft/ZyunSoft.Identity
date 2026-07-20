using ZyunSoft.Identity.Service.Features.Session.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.SecretHash;

namespace ZyunSoft.Identity.Service.Features.Session;

/// <summary>
/// Доменні дані сесії.
/// </summary>
public sealed class SessionData
{
	/// <summary>
	/// Ідентифікатор користувача.
	/// </summary>
	public UserId UserId { get; }

	/// <summary>
	/// Ідентифікатор проєкта.
	/// </summary>
	public ProjectId ProjectId { get; }

	/// <summary>
	/// Провайдер сесії.
	/// </summary>
	public Provider Provider { get; }

	/// <summary>
	/// IP-адреса, з якої створено сесію.
	/// </summary>
	public IpAddress IpAddress { get; }

	/// <summary>
	/// Хеш секрету сесії.
	/// </summary>
	public SecretHash SecretHash { get; internal set; }

	/// <summary>
	/// Дата створення сесії.
	/// </summary>
	public DateTimeOffset CreatedAt { get; }

	/// <summary>
	/// Час останнього продовження сесії.
	/// </summary>
	public DateTimeOffset LastRenewedAt { get; internal set; }

	/// <summary>
	/// Дата, до якої сесія активна.
	/// </summary>
	public DateTimeOffset ExpiresAt { get; internal set; }

	internal SessionData(
		UserId userId,
		ProjectId projectId,
		Provider provider,
		IpAddress ipAddress,
		SecretHash secretHash,
		DateTimeOffset createdAt,
		DateTimeOffset lastRenewedAt,
		DateTimeOffset expiresAt)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentNullException.ThrowIfNull(ipAddress);
		ArgumentNullException.ThrowIfNull(secretHash);

		if (lastRenewedAt < createdAt || expiresAt <= lastRenewedAt)
		{
			throw new SessionExpiresAtInvalidException();
		}

		UserId = userId;
		ProjectId = projectId;
		Provider = provider;
		IpAddress = ipAddress;
		SecretHash = secretHash;
		CreatedAt = createdAt;
		LastRenewedAt = lastRenewedAt;
		ExpiresAt = expiresAt;
	}
}
