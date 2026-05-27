using ZyunSoft.Identity.Service.Domain.AuthFlow.Enums;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Domain.AuthFlow.ValueObjects.Secret;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.AuthFlowId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Domain.AuthFlow;

/// <summary>
/// Агрегат auth flow.
/// </summary>
public sealed class AuthFlowAggregate
{
	private const int InitialLifetimeMinutes = 15;
	private const int MaxLifetimeMinutes = 30;

	/// <summary>
	/// Ідентифікатор auth flow.
	/// </summary>
	public AuthFlowIdVO Id { get; }

	/// <summary>
	/// Ідентифікатор проєкта.
	/// </summary>
	public ProjectIdVO ProjectId { get; }

	/// <summary>
	/// IP-адреса.
	/// </summary>
	public IpAddressVO IpAddress { get; }

	/// <summary>
	/// Тип auth flow.
	/// </summary>
	public AuthFlowType Type { get; private set; }

	/// <summary>
	/// Статус auth flow.
	/// </summary>
	public AuthFlowStatus Status { get; private set; }

	/// <summary>
	/// Секрет auth flow.
	/// </summary>
	public AuthFlowSecretVO Secret { get; }

	/// <summary>
	/// Ідентичність зовнішнього акаунта.
	/// </summary>
	public ProviderIdentityVO? ProviderIdentity { get; private set; }

	/// <summary>
	/// Ідентифікатор користувача, якщо flow прив'язаний до user.
	/// </summary>
	public UserIdVO? UserId { get; private set; }

	/// <summary>
	/// Нікнейм, якщо flow реєстраційний.
	/// </summary>
	public NicknameVO? Nickname { get; private set; }

	/// <summary>
	/// Дата створення.
	/// </summary>
	public DateTimeOffset CreatedAt { get; }

	/// <summary>
	/// Дата завершення дії.
	/// </summary>
	public DateTimeOffset ExpiresAt { get; private set; }

	internal AuthFlowAggregate(
		AuthFlowIdVO id,
		ProjectIdVO projectId,
		IpAddressVO ipAddress,
		AuthFlowType type,
		AuthFlowStatus status,
		AuthFlowSecretVO secret,
		ProviderIdentityVO? providerIdentity,
		UserIdVO? userId,
		NicknameVO? nickname,
		DateTimeOffset createdAt,
		DateTimeOffset expiresAt)
	{
		ArgumentNullException.ThrowIfNull(id);
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentNullException.ThrowIfNull(ipAddress);
		ArgumentNullException.ThrowIfNull(secret);

		if (expiresAt <= createdAt)
		{
			throw new AuthFlowExpiresAtInvalidException();
		}

		Id = id;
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

	/// <summary>
	/// Створює auth flow аутентифікації.
	/// </summary>
	public static AuthFlowAggregate CreateAuthentication(
		ProjectIdVO projectId,
		IpAddressVO ipAddress,
		ProviderIdentityVO? providerIdentity = null)
	{
		DateTimeOffset createdAt = DateTimeOffset.UtcNow;

		return new AuthFlowAggregate(
			AuthFlowIdVO.NewId(),
			projectId,
			ipAddress,
			AuthFlowType.Authentication,
			AuthFlowStatus.Pending,
			AuthFlowSecretVO.NewSecret(),
			providerIdentity,
			null,
			null,
			createdAt,
			createdAt.AddMinutes(InitialLifetimeMinutes));
	}

	/// <summary>
	/// Створює auth flow реєстрації.
	/// </summary>
	public static AuthFlowAggregate CreateRegistration(
		ProjectIdVO projectId,
		IpAddressVO ipAddress,
		NicknameVO nickname,
		ProviderIdentityVO? providerIdentity = null)
	{
		ArgumentNullException.ThrowIfNull(nickname);

		DateTimeOffset createdAt = DateTimeOffset.UtcNow;

		return new AuthFlowAggregate(
			AuthFlowIdVO.NewId(),
			projectId,
			ipAddress,
			AuthFlowType.Registration,
			AuthFlowStatus.Pending,
			AuthFlowSecretVO.NewSecret(),
			providerIdentity,
			null,
			nickname,
			createdAt,
			createdAt.AddMinutes(InitialLifetimeMinutes));
	}

	/// <summary>
	/// Створює auth flow додавання провайдера.
	/// </summary>
	public static AuthFlowAggregate CreateAddProvider(
		ProjectIdVO projectId,
		IpAddressVO ipAddress,
		UserIdVO userId,
		ProviderIdentityVO? providerIdentity = null)
	{
		ArgumentNullException.ThrowIfNull(userId);

		DateTimeOffset createdAt = DateTimeOffset.UtcNow;

		return new AuthFlowAggregate(
			AuthFlowIdVO.NewId(),
			projectId,
			ipAddress,
			AuthFlowType.AddProvider,
			AuthFlowStatus.Pending,
			AuthFlowSecretVO.NewSecret(),
			providerIdentity,
			userId,
			null,
			createdAt,
			createdAt.AddMinutes(InitialLifetimeMinutes));
	}

	/// <summary>
	/// Перевіряє секрет.
	/// </summary>
	public bool MatchesSecret(string secret)
	{
		return Secret.Matches(secret);
	}

	/// <summary>
	/// Прив'язує provider identity.
	/// </summary>
	public void AttachProviderIdentity(ProviderIdentityVO identity)
	{
		ArgumentNullException.ThrowIfNull(identity);
		ProviderIdentity = identity;
	}

	/// <summary>
	/// Перемикає flow в режим аутентифікації.
	/// </summary>
	public void PrepareAuthentication()
	{
		Type = AuthFlowType.Authentication;
		Status = AuthFlowStatus.Pending;
		ProviderIdentity = null;
		UserId = null;
		Nickname = null;
	}

	/// <summary>
	/// Перемикає flow в режим реєстрації.
	/// </summary>
	public void PrepareRegistration(NicknameVO nickname)
	{
		ArgumentNullException.ThrowIfNull(nickname);

		Type = AuthFlowType.Registration;
		Status = AuthFlowStatus.Pending;
		ProviderIdentity = null;
		UserId = null;
		Nickname = nickname;
	}

	/// <summary>
	/// Перемикає flow в режим додавання провайдера.
	/// </summary>
	public void PrepareAddProvider(UserIdVO userId, ProviderIdentityVO providerIdentity)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(providerIdentity);

		Type = AuthFlowType.AddProvider;
		Status = AuthFlowStatus.Pending;
		ProviderIdentity = providerIdentity;
		UserId = userId;
		Nickname = null;
	}

	/// <summary>
	/// Завершує auth flow успішно.
	/// </summary>
	public void Succeed()
	{
		Status = AuthFlowStatus.Succeeded;
	}

	/// <summary>
	/// Позначає auth flow як помилковий.
	/// </summary>
	public void Fail()
	{
		Status = AuthFlowStatus.Failed;
	}

	/// <summary>
	/// Скасовує auth flow.
	/// </summary>
	public void Cancel()
	{
		Status = AuthFlowStatus.Cancelled;
	}

	/// <summary>
	/// Продовжує auth flow на 15 хвилин, але не більше ніж на 30 хвилин від створення.
	/// </summary>
	public void Renew()
	{
		if (DateTimeOffset.UtcNow >= ExpiresAt)
		{
			Status = AuthFlowStatus.Expired;
			throw new AuthFlowExpiredException();
		}

		DateTimeOffset renewedExpiresAt = DateTimeOffset.UtcNow.AddMinutes(InitialLifetimeMinutes);
		DateTimeOffset maxExpiresAt = CreatedAt.AddMinutes(MaxLifetimeMinutes);
		ExpiresAt = renewedExpiresAt < maxExpiresAt ? renewedExpiresAt : maxExpiresAt;
	}
}
