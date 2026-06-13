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
public sealed class SessionAggregate
{
	/// <summary>
	/// Ідентифікатор сесії.
	/// </summary>
	public SessionIdVO Id { get; }

	/// <summary>
	/// Ідентифікатор користувача.
	/// </summary>
	public UserIdVO UserId { get; }

	/// <summary>
	/// Ідентифікатор проєкта.
	/// </summary>
	public ProjectIdVO ProjectId { get; }

	/// <summary>
	/// Провайдер сесії.
	/// </summary>
	public Provider Provider { get; }

	/// <summary>
	/// Фінгерпрінт сесії.
	/// </summary>
	public FingerprintVO Fingerprint { get; private set; }

	/// <summary>
	/// Дата створення сесії.
	/// </summary>
	public DateTimeOffset CreatedAt { get; }

	/// <summary>
	/// Дата, до якої сесія активна.
	/// </summary>
	public DateTimeOffset ExpiresAt { get; private set; }

	internal SessionAggregate(
		SessionIdVO id,
		UserIdVO userId,
		ProjectIdVO projectId,
		Provider provider,
		FingerprintVO fingerprint,
		DateTimeOffset createdAt,
		DateTimeOffset expiresAt)
	{
		ArgumentNullException.ThrowIfNull(id);
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentNullException.ThrowIfNull(fingerprint);

		if (expiresAt <= createdAt)
		{
			throw new SessionExpiresAtInvalidException();
		}

		Id = id;
		UserId = userId;
		ProjectId = projectId;
		Provider = provider;
		Fingerprint = fingerprint;
		CreatedAt = createdAt;
		ExpiresAt = expiresAt;
	}

	/// <summary>
	/// Створює нову сесію.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="projectId">Ідентифікатор проєкта.</param>
	/// <param name="provider">Провайдер.</param>
	/// <param name="fingerprint">Фінгерпрінт сесії.</param>
	/// <param name="expiresAt">Час завершення дії сесії. Якщо не передано, використовується термін у 1 місяць.</param>
	/// <param name="createdAt">Час створення сесії.</param>
	/// <returns>Нова сесія.</returns>
	public static SessionAggregate Create(
		UserIdVO userId,
		ProjectIdVO projectId,
		Provider provider,
		FingerprintVO fingerprint,
		DateTimeOffset? expiresAt = null,
		DateTimeOffset? createdAt = null)
	{
		DateTimeOffset actualCreatedAt = createdAt ?? DateTimeOffset.UtcNow;
		DateTimeOffset actualExpiresAt = expiresAt ?? actualCreatedAt.AddMonths(1);

		return new SessionAggregate(
			SessionIdVO.NewId(),
			userId,
			projectId,
			provider,
			fingerprint,
			actualCreatedAt,
			actualExpiresAt);
	}

	/// <summary>
	/// Перевіряє, чи активна сесія.
	/// </summary>
	/// <param name="utcNow">Поточний час UTC.</param>
	/// <returns>True, якщо сесія ще активна.</returns>
	public bool IsActive(DateTimeOffset utcNow)
	{
		return utcNow < ExpiresAt;
	}

	/// <summary>
	/// Перевіряє, чи збігається фінгерпрінт.
	/// </summary>
	/// <param name="fingerprint">Рядкове значення фінгерпрінта.</param>
	/// <returns>True, якщо фінгерпрінт збігається.</returns>
	public bool MatchesFingerprint(string fingerprint)
	{
		return Fingerprint.Matches(fingerprint);
	}

	/// <summary>
	/// Перевіряє, чи можна використати сесію для автентифікації проєкта.
	/// </summary>
	/// <param name="projectId">Ідентифікатор проєкта.</param>
	/// <param name="fingerprint">Згенерований фінгерпрінт.</param>
	/// <returns>True, якщо сесія належить проєкту та фінгерпрінт збігається.</returns>
	public bool CanAuthenticateFor(ProjectIdVO projectId, string fingerprint)
	{
		ArgumentNullException.ThrowIfNull(projectId);

		return ProjectId.Value == projectId.Value
			&& Fingerprint.Matches(fingerprint);
	}

	/// <summary>
	/// Оновлює термін дії сесії.
	/// </summary>
	/// <param name="expiresAt">Новий час завершення дії сесії.</param>
	public void Renew(DateTimeOffset expiresAt)
	{
		if (expiresAt <= CreatedAt)
		{
			throw new SessionExpiresAtInvalidException();
		}

		ExpiresAt = expiresAt;
	}

	/// <summary>
	/// Продовжує термін дії сесії на 1 місяць від поточного моменту.
	/// </summary>
	public void Renew()
	{
		Renew(DateTimeOffset.UtcNow.AddMonths(1));
	}
}
