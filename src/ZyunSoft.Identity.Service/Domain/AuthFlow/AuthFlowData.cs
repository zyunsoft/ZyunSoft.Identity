using ZyunSoft.Identity.Service.Domain.AuthFlow.Enums;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Domain.AuthFlow.ValueObjects.Secret;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Domain.AuthFlow;

/// <summary>
/// Доменні дані auth flow.
/// </summary>
public sealed class AuthFlowData
{
	/// <summary>
	/// Ідентифікатор проєкта.
	/// </summary>
	public ProjectId ProjectId { get; }

	/// <summary>
	/// IP-адреса.
	/// </summary>
	public IpAddress IpAddress { get; }

	/// <summary>
	/// Тип auth flow.
	/// </summary>
	public AuthFlowType Type { get; internal set; }

	/// <summary>
	/// Статус auth flow.
	/// </summary>
	public AuthFlowStatus Status { get; internal set; }

	/// <summary>
	/// Секрет auth flow.
	/// </summary>
	public AuthFlowSecret Secret { get; }

	/// <summary>
	/// Ідентичність зовнішнього акаунта.
	/// </summary>
	public ProviderIdentity? ProviderIdentity { get; internal set; }

	/// <summary>
	/// Ідентифікатор користувача, якщо flow прив'язаний до user.
	/// </summary>
	public UserId? UserId { get; internal set; }

	/// <summary>
	/// Нікнейм, якщо flow реєстраційний.
	/// </summary>
	public Nickname? Nickname { get; internal set; }

	/// <summary>
	/// Дата створення.
	/// </summary>
	public DateTimeOffset CreatedAt { get; }

	/// <summary>
	/// Дата завершення дії.
	/// </summary>
	public DateTimeOffset ExpiresAt { get; internal set; }

	internal AuthFlowData(
		ProjectId projectId,
		IpAddress ipAddress,
		AuthFlowType type,
		AuthFlowStatus status,
		AuthFlowSecret secret,
		ProviderIdentity? providerIdentity,
		UserId? userId,
		Nickname? nickname,
		DateTimeOffset createdAt,
		DateTimeOffset expiresAt)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentNullException.ThrowIfNull(ipAddress);
		ArgumentNullException.ThrowIfNull(secret);

		if (expiresAt <= createdAt)
		{
			throw new AuthFlowExpiresAtInvalidException();
		}

		ProjectId = projectId;
		IpAddress = ipAddress;
		Type = type;
		Status = status;
		Secret = secret;
		ProviderIdentity = providerIdentity;
		UserId = userId;
		Nickname = nickname;
		CreatedAt = createdAt;
		ExpiresAt = expiresAt;
	}
}
