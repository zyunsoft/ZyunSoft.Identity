using ZyunSoft.Identity.ApiClient.Contracts.Features.AuthFlow.Upsert;
using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Enums;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;
using ZyunSoft.Identity.Service.Domain.User;
using ZyunSoft.Identity.Service.Domain.User.Services;

namespace ZyunSoft.Identity.Service.Application.Features.AuthFlow.Upsert;

/// <summary>
/// Use case upsert auth flow.
/// </summary>
public sealed class AuthFlowUpsertUseCase(
	AuthFlowRepository authFlowRepository,
	UserRepository userRepository,
	IUserNicknameReservationService nicknameReservationService)
{
	private async Task<AuthFlowAggregate?> GetExistingAuthFlowAsync(ProjectIdVO projectId, IpAddressVO ipAddress)
	{
		return await authFlowRepository.FindByIpAndProjectIdAsync(ipAddress, projectId);
	}

	private static TimeSpan GetRemainingTimeToLive(AuthFlowAggregate authFlow)
	{
		return authFlow.ExpiresAt - DateTimeOffset.UtcNow;
	}

	private async Task<bool> TryReserveNicknameAsync(NicknameVO nickname, AuthFlowAggregate authFlow)
	{
		return await nicknameReservationService.TryReserveAsync(nickname, authFlow.Id.Value, GetRemainingTimeToLive(authFlow));
	}

	private async Task<bool> RenewNicknameReservationAsync(NicknameVO nickname, AuthFlowAggregate authFlow)
	{
		return await nicknameReservationService.RenewAsync(nickname, authFlow.Id.Value, GetRemainingTimeToLive(authFlow));
	}

	private async Task EnsureNicknameReservationAsync(NicknameVO nickname, AuthFlowAggregate authFlow)
	{
		if (!await RenewNicknameReservationAsync(nickname, authFlow) && !await TryReserveNicknameAsync(nickname, authFlow))
		{
			throw new AuthFlowRegistrationNicknameUnavailableException();
		}
	}

	private async Task ReleaseNicknameBestEffortAsync(NicknameVO? nickname, Guid authFlowId)
	{
		if (nickname is null)
		{
			return;
		}

		try
		{
			_ = await nicknameReservationService.ReleaseAsync(nickname, authFlowId);
		}
		catch
		{
			// Резервація має TTL, тому це best-effort cleanup.
		}
	}

	private async Task<AuthFlowAggregate> SwitchToSimpleFlowAsync(AuthFlowAggregate authFlow, Action<AuthFlowAggregate> prepareFlow)
	{
		NicknameVO? previousNickname = authFlow.Type == AuthFlowType.Registration ? authFlow.Nickname : null;

		prepareFlow(authFlow);
		await authFlowRepository.RenewAsync(authFlow);
		await ReleaseNicknameBestEffortAsync(previousNickname, authFlow.Id.Value);

		return authFlow;
	}

	private async Task<AuthFlowAggregate> SaveNewAuthFlowAsync(AuthFlowAggregate authFlow, NicknameVO? nickname = null)
	{
		if (nickname is not null)
		{
			if (await userRepository.ExistsByNicknameAsync(nickname))
			{
				throw new AuthFlowRegistrationNicknameUnavailableException();
			}

			if (!await TryReserveNicknameAsync(nickname, authFlow))
			{
				throw new AuthFlowRegistrationNicknameUnavailableException();
			}
		}

		try
		{
			await authFlowRepository.SaveAsync(authFlow);
		}
		catch
		{
			if (nickname is not null)
			{
				await ReleaseNicknameBestEffortAsync(nickname, authFlow.Id.Value);
			}

			throw;
		}

		return authFlow;
	}

	private async Task<AuthFlowAggregate> SwitchToAuthenticationAsync(AuthFlowAggregate authFlow)
	{
		return await SwitchToSimpleFlowAsync(authFlow, currentAuthFlow => currentAuthFlow.PrepareAuthentication());
	}

	private async Task<AuthFlowAggregate> SwitchToAddProviderAsync(AuthFlowAggregate authFlow, UserIdVO userId, ProviderIdentityVO providerIdentity)
	{
		return await SwitchToSimpleFlowAsync(
			authFlow,
			currentAuthFlow => currentAuthFlow.PrepareAddProvider(userId, providerIdentity));
	}

	private async Task<AuthFlowAggregate> SwitchToRegistrationAsync(AuthFlowAggregate authFlow, NicknameVO nickname)
	{
		NicknameVO? previousNickname = authFlow.Type == AuthFlowType.Registration ? authFlow.Nickname : null;
		var isSameNickname = previousNickname is not null && previousNickname.Value == nickname.Value;

		if (isSameNickname)
		{
			authFlow = await SwitchToSimpleFlowAsync(authFlow, currentAuthFlow => currentAuthFlow.PrepareRegistration(nickname));
			await EnsureNicknameReservationAsync(nickname, authFlow);

			return authFlow;
		}

		if (await userRepository.ExistsByNicknameAsync(nickname))
		{
			throw new AuthFlowRegistrationNicknameUnavailableException();
		}

		if (!await TryReserveNicknameAsync(nickname, authFlow))
		{
			throw new AuthFlowRegistrationNicknameUnavailableException();
		}

		authFlow.PrepareRegistration(nickname);

		try
		{
			await authFlowRepository.RenewAsync(authFlow);
		}
		catch
		{
			await ReleaseNicknameBestEffortAsync(nickname, authFlow.Id.Value);
			throw;
		}

		await EnsureNicknameReservationAsync(nickname, authFlow);

		if (previousNickname is not null)
		{
			await ReleaseNicknameBestEffortAsync(previousNickname, authFlow.Id.Value);
		}

		return authFlow;
	}

	/// <summary>
	/// Upsert auth flow аутентифікації.
	/// </summary>
	public async Task<AuthFlowUpsertResult> ExecuteAsync(AuthFlowUpsertAuthenticationInput input)
	{
		ArgumentNullException.ThrowIfNull(input);

		ProjectIdVO projectId = new(input.ProjectId);
		IpAddressVO ipAddress = new(input.IpAddress);
		AuthFlowAggregate? existingFlow = await GetExistingAuthFlowAsync(projectId, ipAddress);
		AuthFlowAggregate authFlow = existingFlow is null
			? await SaveNewAuthFlowAsync(AuthFlowAggregate.CreateAuthentication(projectId, ipAddress))
			: await SwitchToAuthenticationAsync(existingFlow);

		return new AuthFlowUpsertResult(authFlow.Id.Value);
	}

	/// <summary>
	/// Upsert auth flow реєстрації.
	/// </summary>
	public async Task<AuthFlowUpsertResult> ExecuteAsync(AuthFlowUpsertRegistrationInput input)
	{
		ArgumentNullException.ThrowIfNull(input);

		ProjectIdVO projectId = new(input.ProjectId);
		IpAddressVO ipAddress = new(input.IpAddress);
		NicknameVO nickname = new(input.Nickname);
		AuthFlowAggregate? existingFlow = await GetExistingAuthFlowAsync(projectId, ipAddress);
		AuthFlowAggregate authFlow = existingFlow is null
			? await SaveNewAuthFlowAsync(AuthFlowAggregate.CreateRegistration(projectId, ipAddress, nickname), nickname)
			: await SwitchToRegistrationAsync(existingFlow, nickname);

		return new AuthFlowUpsertResult(authFlow.Id.Value);
	}

	/// <summary>
	/// Upsert auth flow додавання провайдера.
	/// </summary>
	public async Task<AuthFlowUpsertResult> ExecuteAsync(AuthFlowUpsertAddProviderInput input)
	{
		ArgumentNullException.ThrowIfNull(input);

		ProjectIdVO projectId = new(input.ProjectId);
		IpAddressVO ipAddress = new(input.IpAddress);
		UserIdVO userId = new(input.UserId);
		ProviderIdentityVO providerIdentity = new((Provider)input.Provider, input.ProviderId);
		AuthFlowAggregate? existingFlow = await GetExistingAuthFlowAsync(projectId, ipAddress);
		AuthFlowAggregate authFlow = existingFlow is null
			? await SaveNewAuthFlowAsync(AuthFlowAggregate.CreateAddProvider(projectId, ipAddress, userId, providerIdentity))
			: await SwitchToAddProviderAsync(existingFlow, userId, providerIdentity);

		return new AuthFlowUpsertResult(authFlow.Id.Value);
	}
}
