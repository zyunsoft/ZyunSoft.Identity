using ZyunSoft.Identity.ApiClient.Contracts.Constants;

using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Delivery;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Enums;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Workflows.SessionManagement;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

/// <summary>Підтверджує авторизацію і за потреби створює браузерну сесію Identity.</summary>
public sealed class ConfirmIdentityAuthenticationWorkflow(
	AuthFlowRepository authFlowRepository,
	AuthFlowDeliveryRepository authFlowDeliveryRepository,
	ProjectRepository projectRepository,
	CreateSessionWorkflow createSessionWorkflow,
	PostgreSqlTransaction postgreSqlTransaction)
{
	/// <summary>Виконує сценарій workflow.</summary>
	/// <param name="flow">Підтверджений flow авторизації.</param>
	/// <param name="identityProjectId">Ідентифікатор системного Identity-проєкта.</param>
	/// <param name="hasExistingIdentitySession">Чи має браузер чинну сесію Identity.</param>
	/// <param name="deferIdentityProjectCompletion">Чи має сервісний callback окремо створити браузерну сесію.</param>
	/// <param name="allowProjectConfirmationStep">Чи дозволено завершити вже підтверджений сервісний flow.</param>
	/// <param name="enqueueRedirectCallback">Чи слід доставити callback для redirect-проєкта без браузерного редіректу.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Результат підтвердження та, за потреби, нова сесія.</returns>
	public async Task<ConfirmIdentityAuthenticationResult> ExecuteAsync(
		AuthFlowAggregate flow,
		ProjectId identityProjectId,
		bool hasExistingIdentitySession,
		bool deferIdentityProjectCompletion = false,
		bool allowProjectConfirmationStep = false,
		bool enqueueRedirectCallback = false,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flow);
		ArgumentNullException.ThrowIfNull(identityProjectId);
		return await postgreSqlTransaction.ExecuteAsync(async transactionCancellationToken =>
		{
			flow = await authFlowRepository.FindByIdForUpdateAsync(flow.Id, transactionCancellationToken)
				?? throw new AuthFlowNotFoundException();
			var isExternalProjectAlreadyConfirmed = flow.ProjectId != identityProjectId
				&& flow.Step is ProjectConfirmationPendingStep or ProjectConfirmationCompletedStep;
			(UserId userId, ProviderIdentity providerIdentity) = flow.Step switch
			{
				AuthenticationConfirmationStep step => (step.UserId, step.ProviderIdentity),
				TelegramQrAuthenticationConfirmationStep step => (step.UserId, step.ProviderIdentity),
				RegistrationConfirmationStep step => (step.UserId, step.ProviderIdentity),
				AddProviderConfirmationStep step => (step.UserId, step.ProviderIdentity),
				ProjectConfirmationPendingStep step when allowProjectConfirmationStep => (step.UserId, step.ProviderIdentity),
				ProjectConfirmationCompletedStep step when allowProjectConfirmationStep => (step.UserId, step.ProviderIdentity),
				_ => throw new AuthFlowInvalidTransitionException()
			};

			if (isExternalProjectAlreadyConfirmed)
			{
				IdentitySessionCredentials? existingProjectSession = await CreateIdentitySessionAsync(
					userId,
					providerIdentity,
					identityProjectId,
					flow.IpAddress,
					hasExistingIdentitySession,
					transactionCancellationToken);
				return new ConfirmIdentityAuthenticationResult(existingProjectSession, true);
			}

			if (flow.ProjectId == identityProjectId && deferIdentityProjectCompletion)
			{
				flow.StartProjectConfirmation();
				await authFlowRepository.SaveAsync(flow, transactionCancellationToken);
				return new ConfirmIdentityAuthenticationResult(CreatedSession: null, RequiresProjectConfirmation: true);
			}

			IdentitySessionCredentials? createdSession = await CreateIdentitySessionAsync(
				userId,
				providerIdentity,
				identityProjectId,
				flow.IpAddress,
				hasExistingIdentitySession,
				transactionCancellationToken);
			var requiresProjectConfirmation = flow.ProjectId != identityProjectId;
			if (requiresProjectConfirmation)
			{
				flow.StartProjectConfirmation();
				await authFlowRepository.SaveAsync(flow, transactionCancellationToken);
				if (!flow.IsIntegrationTest
					&& await ShouldEnqueueProjectDeliveryAsync(flow, enqueueRedirectCallback, transactionCancellationToken))
				{
					AuthFlowDelivery delivery = new(
						Guid.NewGuid(),
						flow.Id,
						flow.ProjectId,
						ProjectDeliveryEventTypes.AuthFlowConfirmed,
						flow.State,
						AttemptCount: 0,
						NextAttemptAt: DateTimeOffset.UtcNow,
						flow.ExpiresAt,
						LastError: null);
					await authFlowDeliveryRepository.EnqueueAsync(delivery, transactionCancellationToken);
				}
			}
			else
			{
				await authFlowRepository.DeleteAsync(flow.Id, transactionCancellationToken);
			}

			return new ConfirmIdentityAuthenticationResult(createdSession, requiresProjectConfirmation);
		}, cancellationToken);
	}

	private async Task<bool> ShouldEnqueueProjectDeliveryAsync(
		AuthFlowAggregate flow,
		bool enqueueRedirectCallback,
		CancellationToken cancellationToken)
	{
		Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
		return project.Data.AuthCompletion.Type == ProjectAuthCompletionType.MessageBroker
			|| (enqueueRedirectCallback && project.Data.AuthCompletion.SupportsBackgroundDelivery);
	}

	private async Task<IdentitySessionCredentials?> CreateIdentitySessionAsync(
		UserId userId,
		ProviderIdentity providerIdentity,
		ProjectId identityProjectId,
		IpAddress ipAddress,
		bool hasExistingIdentitySession,
		CancellationToken cancellationToken)
	{
		if (hasExistingIdentitySession)
		{
			return null;
		}

		CreateSessionResult sessionResult = await createSessionWorkflow.ExecuteAsync(
			userId,
			identityProjectId,
			providerIdentity.Provider,
			ipAddress,
			cancellationToken);
		return new IdentitySessionCredentials(sessionResult.Session.Id, sessionResult.Secret);
	}
}

/// <summary>Результат створення браузерної сесії Identity.</summary>
public sealed record ConfirmIdentityAuthenticationResult(
	IdentitySessionCredentials? CreatedSession,
	bool RequiresProjectConfirmation);

/// <summary>Дані новоствореної браузерної сесії Identity.</summary>
public sealed record IdentitySessionCredentials(SessionId SessionId, string Secret);
