using ZyunSoft.Identity.Service.Domain.Session.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Fingerprint;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Domain.Session;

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
	/// Фінгерпрінт сесії.
	/// </summary>
	public Fingerprint Fingerprint { get; internal set; }

	/// <summary>
	/// Дата створення сесії.
	/// </summary>
	public DateTimeOffset CreatedAt { get; }

	/// <summary>
	/// Дата, до якої сесія активна.
	/// </summary>
	public DateTimeOffset ExpiresAt { get; internal set; }

	internal SessionData(
		UserId userId,
		ProjectId projectId,
		Provider provider,
		Fingerprint fingerprint,
		DateTimeOffset createdAt,
		DateTimeOffset expiresAt)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentNullException.ThrowIfNull(fingerprint);

		if (expiresAt <= createdAt)
		{
			throw new SessionExpiresAtInvalidException();
		}

		UserId = userId;
		ProjectId = projectId;
		Provider = provider;
		Fingerprint = fingerprint;
		CreatedAt = createdAt;
		ExpiresAt = expiresAt;
	}
}
