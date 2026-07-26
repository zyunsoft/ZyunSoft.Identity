using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Delivery;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Enums;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

using AuthenticationProvider = ZyunSoft.Identity.Service.SharedKernel.Enums.Provider;
using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;
using ProjectLanguage = ZyunSoft.Identity.Service.SharedKernel.Enums.Language;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Telegram;

/// <summary>
/// Перевіряє та підтверджує auth flow через прив'язаний Telegram-акаунт.
/// </summary>
public sealed class TelegramQrAuthenticationWorkflow(
	AuthFlowRepository authFlowRepository,
	AuthFlowDeliveryRepository authFlowDeliveryRepository,
	ProjectRepository projectRepository,
	UserRepository userRepository,
	UserTotpAuthentication userTotpAuthentication,
	PostgreSqlTransaction postgreSqlTransaction)
{
	/// <summary>Повертає дані auth flow, доступні перед підтвердженням у Mini App.</summary>
	public async Task<TelegramQrAuthenticationPreview> PreviewAsync(
		AuthFlowId flowId,
		AuthFlowSecret secret,
		string telegramUserId,
		CancellationToken cancellationToken = default)
	{
		AuthFlowAggregate flow = await GetFlowAsync(flowId, secret, cancellationToken);
		if (flow.Step is not AuthenticationStep)
		{
			throw new AuthFlowInvalidTransitionException();
		}

		User user = await GetUserAsync(telegramUserId, cancellationToken);
		Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
		return new TelegramQrAuthenticationPreview(
			project.Data.GetName(ProjectLanguage.Ukrainian).Value,
			project.Data.GetDescription(ProjectLanguage.Ukrainian).Value,
			user.Data.Nickname.Value,
			await userTotpAuthentication.IsEnabledAsync(user.Id, cancellationToken),
			GetMissingProviders(project, user));
	}

	/// <summary>
	/// Підтверджує auth flow або переводить його до додавання відсутніх способів входу.
	/// </summary>
	public Task<TelegramQrAuthenticationResult> ConfirmAsync(
		AuthFlowId flowId,
		AuthFlowSecret secret,
		string telegramUserId,
		string? totpCode,
		ProjectExternalId identityProjectExternalId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(identityProjectExternalId);
		return postgreSqlTransaction.ExecuteAsync(async transactionCancellationToken =>
		{
			AuthFlowAggregate flow = await authFlowRepository.FindByIdForUpdateAsync(flowId, transactionCancellationToken)
				?? throw new AuthFlowNotFoundException();
			if (!flow.Secret.Matches(secret.Value))
			{
				throw new AuthFlowNotFoundException();
			}

			if (flow.Step is not AuthenticationStep)
			{
				throw new AuthFlowInvalidTransitionException();
			}

			User user = await GetUserAsync(telegramUserId, transactionCancellationToken);
			Project project = await projectRepository.GetByIdAsync(flow.ProjectId, transactionCancellationToken);
			AuthenticationProvider[] missingProviders = GetMissingProviders(project, user);

			flow.CompleteTelegramQrAuthentication(
				user.Id,
				new ProviderIdentity(AuthenticationProvider.Telegram, telegramUserId));
			if (missingProviders.Length > 0)
			{
				flow.StartAddProvider(user.Id);
				await authFlowRepository.SaveAsync(flow, transactionCancellationToken);
				return new TelegramQrAuthenticationResult(false, false, missingProviders);
			}

			await userTotpAuthentication.VerifyForAuthenticationAsync(user.Id, totpCode, transactionCancellationToken);
			var isIdentityProject = project.Data.ExternalId == identityProjectExternalId;
			flow.StartProjectConfirmation();
			if (!flow.IsIntegrationTest
				&& !isIdentityProject
				&& project.Data.AuthCompletion.Type == ProjectAuthCompletionType.MessageBroker)
			{
				await authFlowDeliveryRepository.EnqueueAsync(
					new AuthFlowDelivery(
						Guid.NewGuid(),
						flow.Id,
						flow.ProjectId,
						AttemptCount: 0,
						NextAttemptAt: DateTimeOffset.UtcNow,
						flow.ExpiresAt,
						LastError: null),
					transactionCancellationToken);
			}

			await authFlowRepository.SaveAsync(flow, transactionCancellationToken);
			return new TelegramQrAuthenticationResult(true, false, []);
		}, cancellationToken);
	}

	private async Task<AuthFlowAggregate> GetFlowAsync(
		AuthFlowId flowId,
		AuthFlowSecret secret,
		CancellationToken cancellationToken)
	{
		AuthFlowAggregate flow = await authFlowRepository.GetByIdAsync(flowId, cancellationToken);
		if (!flow.Secret.Matches(secret.Value))
		{
			throw new AuthFlowNotFoundException();
		}

		return flow;
	}

	private async Task<User> GetUserAsync(string telegramUserId, CancellationToken cancellationToken)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(telegramUserId);
		return await userRepository.FindByProviderAsync(AuthenticationProvider.Telegram, telegramUserId, cancellationToken)
			?? throw new UserProviderNotLinkedException();
	}

	private static AuthenticationProvider[] GetMissingProviders(Project project, User user)
	{
		AuthenticationProvider missing = project.Data.RequiredProviders.Value & ~user.Data.ToProviderMask();
		return [.. Enum.GetValues<AuthenticationProvider>().Where(provider => provider != AuthenticationProvider.None && missing.HasFlag(provider))];
	}
}

/// <summary>Дані auth flow для показу перед підтвердженням.</summary>
public sealed record TelegramQrAuthenticationPreview(
	string ProjectName,
	string? ProjectDescription,
	string Nickname,
	bool RequiresTotp,
	IReadOnlyCollection<AuthenticationProvider> MissingProviders);

/// <summary>Результат підтвердження QR-авторизації.</summary>
public sealed record TelegramQrAuthenticationResult(
	bool IsConfirmed,
	bool RequiresBrowserCompletion,
	IReadOnlyCollection<AuthenticationProvider> MissingProviders);
