using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Delivery;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.AddProvider;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.UserApproval;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.Description;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

using AuthenticationProvider = ZyunSoft.Identity.Service.SharedKernel.Enums.Provider;
using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Telegram;

/// <summary>Переглядає та підтверджує адресний запит на авторизацію через Telegram-бота.</summary>
public sealed class TelegramUserAuthorizationRequestWorkflow(
	AuthFlowRepository authFlowRepository,
	AuthFlowDeliveryRepository authFlowDeliveryRepository,
	ProjectRepository projectRepository,
	UserRepository userRepository,
	UserTotpAuthentication userTotpAuthentication,
	PostgreSqlTransaction postgreSqlTransaction)
{
	/// <summary>Повертає дані адресного запиту для прив'язаного Telegram-користувача.</summary>
	public async Task<TelegramUserAuthorizationRequestPreview> PreviewAsync(
		AuthFlowId flowId,
		string telegramUserId,
		CancellationToken cancellationToken = default)
	{
		AuthFlowAggregate flow = await authFlowRepository.GetByIdAsync(flowId, cancellationToken);
		User user = await GetUserAsync(AuthenticationProvider.Telegram, telegramUserId, cancellationToken);
		var requiresBrowserCompletion = flow.Step is AddProviderStep addProviderStep
			&& addProviderStep.Data.UserId == user.Id;
		if (!requiresBrowserCompletion)
		{
			EnsureTargetUser(flow, user.Id);
			_ = EnsureStep<UserApprovalStep>(flow);
		}
		Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
		requiresBrowserCompletion |= !project.Data.AuthCompletion.SupportsBackgroundDelivery;
		ProjectDescription description = project.Data.GetDescription(Language.Ukrainian);
		return new TelegramUserAuthorizationRequestPreview(
			project.Data.GetName(Language.Ukrainian).Value,
			description.IsEmpty ? null : description.Value,
			user.Data.Nickname.Value,
			await userTotpAuthentication.IsEnabledAsync(user.Id, cancellationToken),
			requiresBrowserCompletion,
			flow.Secret.Value);
	}

	/// <summary>Підтверджує запит або переводить його до підключення обов'язкових способів входу.</summary>
	public Task<TelegramUserAuthorizationRequestResult> ConfirmAsync(
		AuthFlowId flowId,
		string telegramUserId,
		string? totpCode,
		CancellationToken cancellationToken = default)
	{
		return ConfirmForProviderAsync(flowId, AuthenticationProvider.Telegram, telegramUserId, totpCode, cancellationToken);
	}

	/// <summary>Перевіряє TOTP для другого підтвердження, не змінюючи стан auth flow.</summary>
	public async Task ValidateTotpAsync(
		AuthFlowId flowId,
		AuthenticationProvider provider,
		string providerId,
		string code,
		CancellationToken cancellationToken = default)
	{
		AuthFlowAggregate flow = await authFlowRepository.GetByIdAsync(flowId, cancellationToken);
		User user = await GetUserAsync(provider, providerId, cancellationToken);
		EnsureTargetUser(flow, user.Id);
		await userTotpAuthentication.VerifyForAuthenticationAsync(user.Id, code, cancellationToken);
	}

	/// <summary>Підтверджує адресний запит через вказаний прив'язаний провайдер.</summary>
	public Task<TelegramUserAuthorizationRequestResult> ConfirmForProviderAsync(
		AuthFlowId flowId,
		AuthenticationProvider provider,
		string providerId,
		string? totpCode,
		CancellationToken cancellationToken = default)
	{
		return postgreSqlTransaction.ExecuteAsync(async transactionCancellationToken =>
		{
			AuthFlowAggregate flow = await authFlowRepository.FindByIdForUpdateAsync(flowId, transactionCancellationToken)
				?? throw new AuthFlowNotFoundException();
			User user = await GetUserAsync(provider, providerId, transactionCancellationToken);
			EnsureTargetUser(flow, user.Id);
			await userTotpAuthentication.VerifyForAuthenticationAsync(user.Id, totpCode, transactionCancellationToken);
			Project project = await projectRepository.GetByIdAsync(flow.ProjectId, transactionCancellationToken);
			var canConfirmInBackground = project.Data.AuthCompletion.SupportsBackgroundDelivery;
			AuthenticationProvider[] missingProviders = GetMissingProviders(project, user);
			flow.ApproveUserAuthorization(new ProviderIdentity(provider, providerId));
			if (missingProviders.Length > 0)
			{
				flow.StartAddProvider(user.Id);
				await authFlowRepository.SaveAsync(flow, transactionCancellationToken);
				return new TelegramUserAuthorizationRequestResult(flow, false, missingProviders, false);
			}

			flow.StartProjectConfirmation();
			if (!flow.IsIntegrationTest && canConfirmInBackground)
			{
				await authFlowDeliveryRepository.EnqueueAsync(
					new AuthFlowDelivery(
						Guid.NewGuid(), flow.Id, flow.ProjectId, ProjectDeliveryEventTypes.AuthFlowConfirmed, flow.State, 0, DateTimeOffset.UtcNow, flow.ExpiresAt, null),
					transactionCancellationToken);
			}
			await authFlowRepository.SaveAsync(flow, transactionCancellationToken);
			return new TelegramUserAuthorizationRequestResult(
				flow,
				true,
				[],
				!canConfirmInBackground);
		}, cancellationToken);
	}

	/// <summary>Відхиляє адресний запит користувачем, прив'язаним до Telegram.</summary>
	public Task RejectAsync(AuthFlowId flowId, string telegramUserId, CancellationToken cancellationToken = default)
	{
		return RejectForProviderAsync(flowId, AuthenticationProvider.Telegram, telegramUserId, cancellationToken);
	}

	/// <summary>Відхиляє адресний запит через вказаний прив'язаний провайдер.</summary>
	public Task RejectForProviderAsync(
		AuthFlowId flowId,
		AuthenticationProvider provider,
		string providerId,
		CancellationToken cancellationToken = default)
	{
		return postgreSqlTransaction.ExecuteAsync(async transactionCancellationToken =>
		{
			AuthFlowAggregate flow = await authFlowRepository.FindByIdForUpdateAsync(flowId, transactionCancellationToken)
				?? throw new AuthFlowNotFoundException();
			User user = await GetUserAsync(provider, providerId, transactionCancellationToken);
			EnsureTargetUser(flow, user.Id);
			if (!flow.IsIntegrationTest)
			{
				DateTimeOffset now = DateTimeOffset.UtcNow;
				await authFlowDeliveryRepository.EnqueueAsync(
					new AuthFlowDelivery(Guid.NewGuid(), flow.Id, flow.ProjectId, ProjectDeliveryEventTypes.AuthFlowCancelled, flow.State, 0, now, now.AddDays(1), null),
					transactionCancellationToken);
			}
			await authFlowRepository.DeleteAsync(flow.Id, transactionCancellationToken);
			return true;
		}, cancellationToken);
	}

	private static void EnsureTargetUser(AuthFlowAggregate flow, UserId userId)
	{
		if (flow.Step is not UserApprovalStep step || step.UserId != userId)
		{
			throw new AuthFlowInvalidTransitionException();
		}
	}

	private static TStep EnsureStep<TStep>(AuthFlowAggregate flow)
		where TStep : AuthFlowStep
	{
		return flow.Step as TStep ?? throw new AuthFlowInvalidTransitionException();
	}

	private async Task<User> GetUserAsync(AuthenticationProvider provider, string providerId, CancellationToken cancellationToken)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
		return await userRepository.FindByProviderAsync(provider, providerId, cancellationToken)
			?? throw new UserProviderNotLinkedException();
	}

	private static AuthenticationProvider[] GetMissingProviders(Project project, User user)
	{
		AuthenticationProvider missing = project.Data.RequiredProviders.Value & ~user.Data.ToProviderMask();
		return [.. Enum.GetValues<AuthenticationProvider>().Where(provider => provider != AuthenticationProvider.None && missing.HasFlag(provider))];
	}

}

/// <summary>Дані адресного запиту в Telegram.</summary>
public sealed record TelegramUserAuthorizationRequestPreview(
	string ProjectName,
	string? ProjectDescription,
	string Nickname,
	bool RequiresTotp,
	bool RequiresBrowserCompletion,
	string FlowSecret);

/// <summary>Результат підтвердження адресного запиту в Telegram.</summary>
public sealed record TelegramUserAuthorizationRequestResult(
	AuthFlowAggregate Flow,
	bool IsConfirmed,
	IReadOnlyCollection<AuthenticationProvider> MissingProviders,
	bool RequiresBrowserCompletion);
