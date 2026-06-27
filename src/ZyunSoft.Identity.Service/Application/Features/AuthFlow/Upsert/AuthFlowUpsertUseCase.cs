using ZyunSoft.Identity.ApiClient.Contracts.Features.AuthFlow.Upsert;
using ZyunSoft.Identity.Service.Application.Services.User;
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

using DomainAuthFlow = ZyunSoft.Identity.Service.Domain.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Application.Features.AuthFlow.Upsert;

/// <summary>
/// Use case upsert auth flow.
/// </summary>
public sealed class AuthFlowUpsertUseCase(
	AuthFlowRepository authFlowRepository,
	UserRepository userRepository,
	IUserNicknameReservationService nicknameReservationService)
{
	private async Task<DomainAuthFlow?> GetExistingAuthFlowAsync(
		ProjectId projectId,
		IpAddress ipAddress,
		CancellationToken cancellationToken)
	{
		return await authFlowRepository.FindByIpAndProjectIdAsync(ipAddress, projectId, cancellationToken);
	}

	private static TimeSpan GetRemainingTimeToLive(DomainAuthFlow authFlow)
	{
		return authFlow.Data.ExpiresAt - DateTimeOffset.UtcNow;
	}

	private async Task<bool> TryReserveNicknameAsync(
		Nickname nickname,
		DomainAuthFlow authFlow,
		CancellationToken cancellationToken)
	{
		return await nicknameReservationService.TryReserveAsync(
			nickname,
			authFlow.Id.Value,
			GetRemainingTimeToLive(authFlow),
			cancellationToken);
	}

	private async Task<bool> RenewNicknameReservationAsync(
		Nickname nickname,
		DomainAuthFlow authFlow,
		CancellationToken cancellationToken)
	{
		return await nicknameReservationService.RenewAsync(
			nickname,
			authFlow.Id.Value,
			GetRemainingTimeToLive(authFlow),
			cancellationToken);
	}

	private async Task EnsureNicknameReservationAsync(
		Nickname nickname,
		DomainAuthFlow authFlow,
		CancellationToken cancellationToken)
	{
		if (!await RenewNicknameReservationAsync(nickname, authFlow, cancellationToken)
			&& !await TryReserveNicknameAsync(nickname, authFlow, cancellationToken))
		{
			throw new AuthFlowRegistrationNicknameUnavailableException();
		}
	}

	private async Task ReleaseNicknameBestEffortAsync(
		Nickname? nickname,
		Guid authFlowId,
		CancellationToken cancellationToken)
	{
		if (nickname is null)
		{
			return;
		}

		try
		{
			_ = await nicknameReservationService.ReleaseAsync(nickname, authFlowId, cancellationToken);
		}
		catch
		{
			// Резервація має TTL, тому це best-effort cleanup.
		}
	}

	private async Task<DomainAuthFlow> SwitchToSimpleFlowAsync(
		DomainAuthFlow authFlow,
		Action<DomainAuthFlow> prepareFlow,
		CancellationToken cancellationToken)
	{
		Nickname? previousNickname = authFlow.Data.Type == AuthFlowType.Registration ? authFlow.Data.Nickname : null;

		prepareFlow(authFlow);
		await authFlowRepository.RenewAsync(authFlow, cancellationToken);
		await ReleaseNicknameBestEffortAsync(previousNickname, authFlow.Id.Value, cancellationToken);

		return authFlow;
	}

	private async Task<DomainAuthFlow> SaveNewAuthFlowAsync(
		DomainAuthFlow authFlow,
		Nickname? nickname,
		CancellationToken cancellationToken)
	{
		if (nickname is not null)
		{
			if (await userRepository.ExistsByNicknameAsync(nickname, cancellationToken))
			{
				throw new AuthFlowRegistrationNicknameUnavailableException();
			}

			if (!await TryReserveNicknameAsync(nickname, authFlow, cancellationToken))
			{
				throw new AuthFlowRegistrationNicknameUnavailableException();
			}
		}

		try
		{
			_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);
		}
		catch
		{
			if (nickname is not null)
			{
				await ReleaseNicknameBestEffortAsync(nickname, authFlow.Id.Value, cancellationToken);
			}

			throw;
		}

		return authFlow;
	}

	private async Task<DomainAuthFlow> SwitchToAuthenticationAsync(
		DomainAuthFlow authFlow,
		CancellationToken cancellationToken)
	{
		return await SwitchToSimpleFlowAsync(
			authFlow,
			currentAuthFlow => currentAuthFlow.PrepareAuthentication(),
			cancellationToken);
	}

	private async Task<DomainAuthFlow> SwitchToAddProviderAsync(
		DomainAuthFlow authFlow,
		UserId userId,
		ProviderIdentity providerIdentity,
		CancellationToken cancellationToken)
	{
		return await SwitchToSimpleFlowAsync(
			authFlow,
			currentAuthFlow => currentAuthFlow.PrepareAddProvider(userId, providerIdentity),
			cancellationToken);
	}

	private async Task<DomainAuthFlow> SwitchToRegistrationAsync(
		DomainAuthFlow authFlow,
		Nickname nickname,
		CancellationToken cancellationToken)
	{
		Nickname? previousNickname = authFlow.Data.Type == AuthFlowType.Registration ? authFlow.Data.Nickname : null;
		var isSameNickname = previousNickname is not null && previousNickname.Value == nickname.Value;

		if (isSameNickname)
		{
			authFlow = await SwitchToSimpleFlowAsync(
				authFlow,
				currentAuthFlow => currentAuthFlow.PrepareRegistration(nickname),
				cancellationToken);
			await EnsureNicknameReservationAsync(nickname, authFlow, cancellationToken);

			return authFlow;
		}

		if (await userRepository.ExistsByNicknameAsync(nickname, cancellationToken))
		{
			throw new AuthFlowRegistrationNicknameUnavailableException();
		}

		if (!await TryReserveNicknameAsync(nickname, authFlow, cancellationToken))
		{
			throw new AuthFlowRegistrationNicknameUnavailableException();
		}

		authFlow.PrepareRegistration(nickname);

		try
		{
			await authFlowRepository.RenewAsync(authFlow, cancellationToken);
		}
		catch
		{
			await ReleaseNicknameBestEffortAsync(nickname, authFlow.Id.Value, cancellationToken);
			throw;
		}

		await EnsureNicknameReservationAsync(nickname, authFlow, cancellationToken);

		if (previousNickname is not null)
		{
			await ReleaseNicknameBestEffortAsync(previousNickname, authFlow.Id.Value, cancellationToken);
		}

		return authFlow;
	}

	/// <summary>
	/// Upsert auth flow аутентифікації.
	/// </summary>
	public async Task<AuthFlowUpsertResult> ExecuteAsync(
		AuthFlowUpsertAuthenticationInput input,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(input);

		ProjectId projectId = new(input.ProjectId);
		IpAddress ipAddress = new(input.IpAddress);
		DomainAuthFlow? existingFlow = await GetExistingAuthFlowAsync(projectId, ipAddress, cancellationToken);
		DomainAuthFlow authFlow = existingFlow is null
			? await SaveNewAuthFlowAsync(DomainAuthFlow.CreateAuthentication(projectId, ipAddress), null, cancellationToken)
			: await SwitchToAuthenticationAsync(existingFlow, cancellationToken);

		return new AuthFlowUpsertResult(authFlow.Id.Value);
	}

	/// <summary>
	/// Upsert auth flow реєстрації.
	/// </summary>
	public async Task<AuthFlowUpsertResult> ExecuteAsync(
		AuthFlowUpsertRegistrationInput input,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(input);

		ProjectId projectId = new(input.ProjectId);
		IpAddress ipAddress = new(input.IpAddress);
		Nickname nickname = new(input.Nickname);
		DomainAuthFlow? existingFlow = await GetExistingAuthFlowAsync(projectId, ipAddress, cancellationToken);
		DomainAuthFlow authFlow = existingFlow is null
			? await SaveNewAuthFlowAsync(DomainAuthFlow.CreateRegistration(projectId, ipAddress, nickname), nickname, cancellationToken)
			: await SwitchToRegistrationAsync(existingFlow, nickname, cancellationToken);

		return new AuthFlowUpsertResult(authFlow.Id.Value);
	}

	/// <summary>
	/// Upsert auth flow додавання провайдера.
	/// </summary>
	public async Task<AuthFlowUpsertResult> ExecuteAsync(
		AuthFlowUpsertAddProviderInput input,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(input);

		ProjectId projectId = new(input.ProjectId);
		IpAddress ipAddress = new(input.IpAddress);
		UserId userId = new(input.UserId);
		ProviderIdentity providerIdentity = new((Provider)input.Provider, input.ProviderId);
		DomainAuthFlow? existingFlow = await GetExistingAuthFlowAsync(projectId, ipAddress, cancellationToken);
		DomainAuthFlow authFlow = existingFlow is null
			? await SaveNewAuthFlowAsync(DomainAuthFlow.CreateAddProvider(projectId, ipAddress, userId, providerIdentity), null, cancellationToken)
			: await SwitchToAddProviderAsync(existingFlow, userId, providerIdentity, cancellationToken);

		return new AuthFlowUpsertResult(authFlow.Id.Value);
	}
}
