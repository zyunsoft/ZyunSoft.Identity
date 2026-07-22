using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount;
using ZyunSoft.Identity.Service.Features.User.Permissions;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Features.User;

/// <summary>
/// Доменні дані користувача.
/// </summary>
public sealed class UserData
{
	/// <summary>
	/// Зовнішній UUID ідентифікатор користувача.
	/// </summary>
	public UserExternalId ExternalId { get; }

	/// <summary>
	/// Нікнейм користувача.
	/// </summary>
	public Nickname Nickname { get; internal set; }

	/// <summary>
	/// Права користувача.
	/// </summary>
	public UserPermissions Permissions { get; internal set; }

	/// <summary>
	/// Час створення користувача.
	/// </summary>
	public DateTimeOffset CreatedAt { get; }

	/// <summary>
	/// Час останнього оновлення користувача.
	/// </summary>
	public DateTimeOffset UpdatedAt { get; private set; }

	/// <summary>
	/// Чи увімкнена двофакторна перевірка через TOTP.
	/// </summary>
	public bool HasTotp => ProtectedTotpSecret is not null;

	internal string? ProtectedTotpSecret { get; private set; }

	/// <summary>
	/// Зовнішні акаунти користувача.
	/// </summary>
	public IReadOnlyCollection<UserExternalAccount> ExternalAccounts => ExternalAccountsMutable;
	internal List<UserExternalAccount> ExternalAccountsMutable { get; } = [];

	internal UserData(
		UserExternalId externalId,
		Nickname nickname,
		UserPermissions permissions,
		DateTimeOffset createdAt,
		DateTimeOffset updatedAt,
		string? protectedTotpSecret = null,
		IEnumerable<UserExternalAccount>? externalAccounts = null)
	{
		ArgumentNullException.ThrowIfNull(externalId);
		ArgumentNullException.ThrowIfNull(nickname);
		ArgumentNullException.ThrowIfNull(permissions);

		ExternalId = externalId;
		Nickname = nickname;
		Permissions = permissions;
		CreatedAt = createdAt;
		UpdatedAt = updatedAt < createdAt ? createdAt : updatedAt;
		ProtectedTotpSecret = protectedTotpSecret;

		if (externalAccounts is not null)
		{
			foreach (UserExternalAccount externalAccount in externalAccounts)
			{
				ArgumentNullException.ThrowIfNull(externalAccount);
				ExternalAccountsMutable.Add(externalAccount);
			}
		}
	}

	/// <summary>
	/// Змінює нікнейм користувача.
	/// </summary>
	public void ChangeNickname(Nickname nickname)
	{
		ArgumentNullException.ThrowIfNull(nickname);
		Nickname = nickname;
		Touch();
	}

	/// <summary>
	/// Оновлює права користувача.
	/// </summary>
	public void UpdatePermissions(UserPermissions permissions)
	{
		ArgumentNullException.ThrowIfNull(permissions);
		Permissions = permissions;
		Touch();
	}

	/// <summary>
	/// Вмикає двофакторну перевірку через TOTP.
	/// </summary>
	/// <param name="protectedTotpSecret">Захищений секрет TOTP.</param>
	internal void EnableTotp(string protectedTotpSecret)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(protectedTotpSecret);
		ProtectedTotpSecret = protectedTotpSecret;
		Touch();
	}

	/// <summary>
	/// Вимикає двофакторну перевірку через TOTP.
	/// </summary>
	internal void DisableTotp()
	{
		ProtectedTotpSecret = null;
		Touch();
	}

	/// <summary>
	/// Перевіряє, чи є в користувача хоча б один акаунт цього провайдера.
	/// </summary>
	public bool HasProvider(Provider provider)
	{
		return ExternalAccounts.Any(account => account.ProviderIdentity.Provider == provider);
	}

	/// <summary>Повертає зовнішній акаунт вказаного провайдера.</summary>
	public UserExternalAccount? FindExternalAccount(Provider provider)
	{
		return ExternalAccounts.FirstOrDefault(account => account.ProviderIdentity.Provider == provider);
	}

	/// <summary>
	/// Додає зовнішній акаунт користувача.
	/// </summary>
	public void LinkProvider(UserId userId, Provider provider, string providerId)
	{
		ArgumentNullException.ThrowIfNull(userId);

		ProviderIdentity providerIdentity = new(provider, providerId);
		UserExternalAccount externalAccount = new(userId, providerIdentity);

		if (ExternalAccounts.Any(existing => existing.MatchesProvider(provider, providerId)))
		{
			throw new UserProviderAlreadyLinkedException();
		}

		ExternalAccountsMutable.Add(externalAccount);
		Touch();
	}

	/// <summary>
	/// Повертає бітову маску підключених провайдерів.
	/// </summary>
	/// <returns>Маска підключених провайдерів.</returns>
	public Provider ToProviderMask()
	{
		Provider value = Provider.None;

		foreach (UserExternalAccount account in ExternalAccounts)
		{
			value |= account.ProviderIdentity.Provider;
		}

		return value;
	}

	internal void Touch()
	{
		UpdatedAt = DateTimeOffset.UtcNow;
	}
}
