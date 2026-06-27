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
public sealed class AuthFlow
{
	private const int InitialLifetimeMinutes = 15;

	/// <summary>
	/// Ідентифікатор auth flow.
	/// </summary>
	public AuthFlowId Id { get; }

	/// <summary>
	/// Всі дані auth flow.
	/// </summary>
	public AuthFlowData Data { get; }

	internal AuthFlow(AuthFlowId id, AuthFlowData data)
	{
		ArgumentNullException.ThrowIfNull(id);
		ArgumentNullException.ThrowIfNull(data);

		Id = id;
		Data = data;
	}

	/// <summary>
	/// Створює auth flow аутентифікації.
	/// </summary>
	public static AuthFlow CreateAuthentication(
		ProjectId projectId,
		IpAddress ipAddress,
		ProviderIdentity? providerIdentity = null)
	{
		DateTimeOffset createdAt = DateTimeOffset.UtcNow;

		return new AuthFlow(
			AuthFlowId.NewId(),
			new AuthFlowData(
				projectId,
				ipAddress,
				AuthFlowType.Authentication,
				AuthFlowStatus.Pending,
				AuthFlowSecret.NewSecret(),
				providerIdentity,
				null,
				null,
				createdAt,
				createdAt.AddMinutes(InitialLifetimeMinutes)));
	}

	/// <summary>
	/// Створює auth flow реєстрації.
	/// </summary>
	public static AuthFlow CreateRegistration(
		ProjectId projectId,
		IpAddress ipAddress,
		Nickname nickname,
		ProviderIdentity? providerIdentity = null)
	{
		ArgumentNullException.ThrowIfNull(nickname);

		DateTimeOffset createdAt = DateTimeOffset.UtcNow;

		return new AuthFlow(
			AuthFlowId.NewId(),
			new AuthFlowData(
				projectId,
				ipAddress,
				AuthFlowType.Registration,
				AuthFlowStatus.Pending,
				AuthFlowSecret.NewSecret(),
				providerIdentity,
				null,
				nickname,
				createdAt,
				createdAt.AddMinutes(InitialLifetimeMinutes)));
	}

	/// <summary>
	/// Створює auth flow додавання провайдера.
	/// </summary>
	public static AuthFlow CreateAddProvider(
		ProjectId projectId,
		IpAddress ipAddress,
		UserId userId,
		ProviderIdentity? providerIdentity = null)
	{
		ArgumentNullException.ThrowIfNull(userId);

		DateTimeOffset createdAt = DateTimeOffset.UtcNow;

		return new AuthFlow(
			AuthFlowId.NewId(),
			new AuthFlowData(
				projectId,
				ipAddress,
				AuthFlowType.AddProvider,
				AuthFlowStatus.Pending,
				AuthFlowSecret.NewSecret(),
				providerIdentity,
				userId,
				null,
				createdAt,
				createdAt.AddMinutes(InitialLifetimeMinutes)));
	}

	/// <summary>
	/// Перевіряє секрет.
	/// </summary>
	public bool MatchesSecret(string secret)
	{
		return Data.Secret.Matches(secret);
	}

	/// <summary>
	/// Прив'язує provider identity.
	/// </summary>
	public void AttachProviderIdentity(ProviderIdentity identity)
	{
		ArgumentNullException.ThrowIfNull(identity);
		Data.ProviderIdentity = identity;
	}

	/// <summary>
	/// Перемикає flow в режим аутентифікації.
	/// </summary>
	public void PrepareAuthentication()
	{
		Data.Type = AuthFlowType.Authentication;
		Data.Status = AuthFlowStatus.Pending;
		Data.ProviderIdentity = null;
		Data.UserId = null;
		Data.Nickname = null;
	}

	/// <summary>
	/// Перемикає flow в режим реєстрації.
	/// </summary>
	public void PrepareRegistration(Nickname nickname)
	{
		ArgumentNullException.ThrowIfNull(nickname);

		Data.Type = AuthFlowType.Registration;
		Data.Status = AuthFlowStatus.Pending;
		Data.ProviderIdentity = null;
		Data.UserId = null;
		Data.Nickname = nickname;
	}

	/// <summary>
	/// Перемикає flow в режим додавання провайдера.
	/// </summary>
	public void PrepareAddProvider(UserId userId, ProviderIdentity providerIdentity)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(providerIdentity);

		Data.Type = AuthFlowType.AddProvider;
		Data.Status = AuthFlowStatus.Pending;
		Data.ProviderIdentity = providerIdentity;
		Data.UserId = userId;
		Data.Nickname = null;
	}

	/// <summary>
	/// Завершує auth flow успішно.
	/// </summary>
	public void Succeed()
	{
		Data.Status = AuthFlowStatus.Succeeded;
	}

	/// <summary>
	/// Позначає auth flow як помилковий.
	/// </summary>
	public void Fail()
	{
		Data.Status = AuthFlowStatus.Failed;
	}

	/// <summary>
	/// Скасовує auth flow.
	/// </summary>
	public void Cancel()
	{
		Data.Status = AuthFlowStatus.Cancelled;
	}

	/// <summary>
	/// Продовжує auth flow на 15 хвилин, але не більше ніж на 30 хвилин від створення.
	/// </summary>
	public void Renew()
	{
		if (DateTimeOffset.UtcNow >= Data.ExpiresAt)
		{
			Data.Status = AuthFlowStatus.Expired;
			throw new AuthFlowExpiredException();
		}

		DateTimeOffset renewedExpiresAt = DateTimeOffset.UtcNow.AddMinutes(InitialLifetimeMinutes);
		DateTimeOffset maxExpiresAt = Data.CreatedAt.AddMinutes(30);
		Data.ExpiresAt = renewedExpiresAt < maxExpiresAt ? renewedExpiresAt : maxExpiresAt;
	}
}
