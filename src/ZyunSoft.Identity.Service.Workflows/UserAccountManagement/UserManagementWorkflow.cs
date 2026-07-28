using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.AccountDeletion.Exceptions;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation.Exceptions;
using ZyunSoft.Identity.Service.Features.User.Permissions.Exceptions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserDeletionDelivery;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserNicknameDelivery;
using ZyunSoft.Identity.Service.Workflows.UserProviderManagement;

namespace ZyunSoft.Identity.Service.Workflows.UserAccountManagement;

/// <summary>Керує користувачами для операторів із відповідним правом.</summary>
public sealed class UserManagementWorkflow(
	UserRepository userRepository,
	UserNicknameReservation nicknameReservation,
	UserTotpAuthentication userTotpAuthentication,
	ProjectRepository projectRepository,
	SessionRepository sessionRepository,
	PostgreSqlTransaction transaction,
	UserProviderManagementWorkflow userProviderManagementWorkflow,
	EnqueueUserDeletionDeliveriesWorkflow enqueueUserDeletionDeliveriesWorkflow,
	EnqueueUserNicknameChangedDeliveriesWorkflow enqueueUserNicknameChangedDeliveriesWorkflow)
{
	private const string SeedUserExternalIdEnvironmentVariable = "MIGRATOR_SEED_USER_EXTERNAL_ID";

	/// <summary>Шукає не більш ніж десять користувачів.</summary>
	public async Task<IReadOnlyCollection<User>> SearchAsync(
		UserId operatorId,
		string query,
		CancellationToken cancellationToken = default)
	{
		await EnsureCanManageUsersAsync(operatorId, cancellationToken);
		return await userRepository.SearchAsync(query, 10, cancellationToken);
	}

	/// <summary>Шукає сторінку користувачів для оператора.</summary>
	public async Task<CursorPage<User>> SearchPageAsync(
		UserId operatorId,
		string query,
		long? cursor,
		bool previous,
		int pageSize,
		CancellationToken cancellationToken = default)
	{
		await EnsureCanManageUsersAsync(operatorId, cancellationToken);
		return await userRepository.SearchPageAsync(query, cursor, previous, pageSize, cancellationToken);
	}

	/// <summary>Повертає користувача для керування.</summary>
	public async Task<User> GetAsync(UserId operatorId, UserId userId, CancellationToken cancellationToken = default)
	{
		await EnsureCanManageUsersAsync(operatorId, cancellationToken);
		User user = await userRepository.GetByIdAsync(userId, cancellationToken);
		EnsureNotServiceUser(user);
		return user;
	}

	/// <summary>Змінює нікнейм користувача, підтверджуючи дію TOTP оператора.</summary>
	public async Task ChangeNicknameAsync(
		UserId operatorId,
		UserId userId,
		Nickname nickname,
		string? totpCode,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(nickname);
		await EnsureCanManageUsersAsync(operatorId, cancellationToken);
		_ = await transaction.ExecuteAsync(async token =>
		{
			await userTotpAuthentication.VerifyForAuthenticationAsync(operatorId, totpCode, token);
			User user = await userRepository.GetByIdAsync(userId, token);
			EnsureNotServiceUser(user);
			if (user.Data.Nickname == nickname)
			{
				return true;
			}

			if (await nicknameReservation.IsTakenAsync(nickname, token))
			{
				throw new UserNicknameTakenException();
			}

			Nickname previousNickname = user.Data.Nickname;
			user.Data.ChangeNickname(nickname);
			_ = await userRepository.SaveAsync(user, token);
			await enqueueUserNicknameChangedDeliveriesWorkflow.ExecuteAsync(user, previousNickname, token);
			return true;
		}, cancellationToken);
	}

	/// <summary>Видаляє користувача й усі його сесії після TOTP-підтвердження оператора.</summary>
	public async Task DeleteAsync(
		UserId operatorId,
		UserId userId,
		string? confirmationNickname,
		string? totpCode,
		CancellationToken cancellationToken = default)
	{
		await EnsureCanManageUsersAsync(operatorId, cancellationToken);
		await userTotpAuthentication.VerifyForAuthenticationAsync(operatorId, totpCode, cancellationToken);
		_ = await transaction.ExecuteAsync(async token =>
		{
			User user = await userRepository.GetByIdAsync(userId, token);
			EnsureNotServiceUser(user);
			if (!string.Equals(user.Data.Nickname.Value, confirmationNickname?.Trim().ToLowerInvariant(), StringComparison.Ordinal))
			{
				throw new UserDeletionConfirmationInvalidException();
			}

			if (await projectRepository.HasAnyByOwnerIdAsync(userId, token))
			{
				throw new UserOwnsProjectsException();
			}

			IReadOnlyCollection<Session> sessions = await sessionRepository.FindByUserIdAsync(userId, token);
			foreach (Session session in sessions)
			{
				await sessionRepository.DeleteAsync(session.Id, token);
			}

			await enqueueUserDeletionDeliveriesWorkflow.ExecuteAsync(user, token);
			await userRepository.DeleteAsync(userId, token);
			return true;
		}, cancellationToken);
	}

	/// <summary>Відв'язує провайдера користувача, підтверджуючи дію TOTP оператора.</summary>
	public async Task UnlinkProviderAsync(
		UserId operatorId,
		UserId userId,
		SharedKernel.Enums.Provider provider,
		string providerId,
		string? totpCode,
		CancellationToken cancellationToken = default)
	{
		await EnsureCanManageUsersAsync(operatorId, cancellationToken);
		await userTotpAuthentication.VerifyForAuthenticationAsync(operatorId, totpCode, cancellationToken);
		User user = await userRepository.GetByIdAsync(userId, cancellationToken);
		EnsureNotServiceUser(user);
		_ = await userProviderManagementWorkflow.UnlinkAsync(userId, provider, providerId, cancellationToken);
	}

	/// <summary>Змінює ідентифікатор зовнішнього акаунта користувача.</summary>
	public async Task ChangeProviderIdAsync(
		UserId operatorId,
		UserId userId,
		SharedKernel.Enums.Provider provider,
		string providerId,
		string newProviderId,
		string? totpCode,
		CancellationToken cancellationToken = default)
	{
		await EnsureCanManageUsersAsync(operatorId, cancellationToken);
		await userTotpAuthentication.VerifyForAuthenticationAsync(operatorId, totpCode, cancellationToken);
		User user = await userRepository.GetByIdAsync(userId, cancellationToken);
		EnsureNotServiceUser(user);
		_ = await userProviderManagementWorkflow.ChangeProviderIdAsync(userId, provider, providerId, newProviderId, cancellationToken);
	}

	/// <summary>Встановлює ідентифікатор способу входу або відв'язує його, якщо значення порожнє.</summary>
	public async Task SetProviderAsync(
		UserId operatorId,
		UserId userId,
		SharedKernel.Enums.Provider provider,
		string? providerId,
		string? totpCode,
		CancellationToken cancellationToken = default)
	{
		await EnsureCanManageUsersAsync(operatorId, cancellationToken);
		await userTotpAuthentication.VerifyForAuthenticationAsync(operatorId, totpCode, cancellationToken);
		User user = await userRepository.GetByIdAsync(userId, cancellationToken);
		EnsureNotServiceUser(user);
		UserExternalAccount? existingAccount = user.Data.FindExternalAccount(provider);
		var normalizedProviderId = providerId?.Trim() ?? string.Empty;

		if (string.IsNullOrEmpty(normalizedProviderId))
		{
			if (existingAccount is not null)
			{
				_ = await userProviderManagementWorkflow.UnlinkAsync(
					userId,
					provider,
					existingAccount.ProviderIdentity.ProviderId,
					cancellationToken);
			}
			return;
		}

		if (existingAccount is null)
		{
			await userProviderManagementWorkflow.LinkAsync(userId, provider, normalizedProviderId, cancellationToken);
			return;
		}

		_ = await userProviderManagementWorkflow.ChangeProviderIdAsync(
			userId,
			provider,
			existingAccount.ProviderIdentity.ProviderId,
			normalizedProviderId,
			cancellationToken);
	}

	private async Task EnsureCanManageUsersAsync(UserId operatorId, CancellationToken cancellationToken)
	{
		User user = await userRepository.GetByIdAsync(operatorId, cancellationToken);
		if (!user.Data.Permissions.CanManageUsers())
		{
			throw new UserPermissionDeniedException();
		}
	}

	private static void EnsureNotServiceUser(User user)
	{
		if (IsServiceUser(user))
		{
			throw new UserServiceAccountProtectedException();
		}
	}

	/// <summary>Визначає, чи є користувач захищеним сервісним обліковим записом.</summary>
	public static bool IsServiceUser(User user)
	{
		ArgumentNullException.ThrowIfNull(user);
		return user.Data.ExternalId.Value == GetServiceUserExternalId();
	}

	private static Guid GetServiceUserExternalId()
	{
		var value = Environment.GetEnvironmentVariable(SeedUserExternalIdEnvironmentVariable);
		return Guid.TryParse(value, out Guid externalId)
			? externalId
			: throw new InvalidOperationException($"Змінна середовища {SeedUserExternalIdEnvironmentVariable} має містити UUID.");
	}
}
