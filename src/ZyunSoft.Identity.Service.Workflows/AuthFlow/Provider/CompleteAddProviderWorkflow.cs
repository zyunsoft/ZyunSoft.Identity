using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.AddProvider;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.Notifications;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Workflows.UserNotifications;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Provider;

/// <summary>
/// Додає спосіб входу до користувача та продовжує або завершує auth flow.
/// </summary>
public sealed class CompleteAddProviderWorkflow(
	AuthFlowRepository authFlowRepository,
	ProjectRepository projectRepository,
	UserRepository userRepository,
	EnqueueProviderChangedNotificationWorkflow enqueueProviderChangedNotificationWorkflow,
	PostgreSqlTransaction postgreSqlTransaction)
{
	/// <summary>Виконує сценарій workflow.</summary>
	public async Task<AuthFlowAggregate> ExecuteAsync(
		AuthFlowId flowId,
		ProviderIdentity providerIdentity,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flowId);
		ArgumentNullException.ThrowIfNull(providerIdentity);

		return await postgreSqlTransaction.ExecuteAsync(async transactionCancellationToken =>
		{
			AuthFlowAggregate flow = await authFlowRepository.GetByIdAsync(flowId, transactionCancellationToken);
			if (flow.Step is not AddProviderStep addProviderStep)
			{
				throw new AuthFlowInvalidTransitionException();
			}

			Project project = await projectRepository.GetByIdAsync(flow.ProjectId, transactionCancellationToken);
			User user = await userRepository.GetByIdAsync(addProviderStep.Data.UserId, transactionCancellationToken);
			User? existingUser = await userRepository.FindByProviderAsync(
				providerIdentity.Provider,
				providerIdentity.ProviderId,
				transactionCancellationToken);
			if (existingUser is not null && existingUser.Id != user.Id)
			{
				throw new UserProviderAlreadyLinkedException();
			}

			user.Data.LinkProvider(user.Id, providerIdentity.Provider, providerIdentity.ProviderId);
			_ = await userRepository.SaveAsync(user, transactionCancellationToken);
			await enqueueProviderChangedNotificationWorkflow.ExecuteAsync(
				user,
				providerIdentity.Provider,
				UserNotificationType.ProviderLinked,
				cancellationToken: transactionCancellationToken);

			flow.CompleteAddProvider(providerIdentity);
			if (project.Data.RequiredProviders.HasAnyMissing(user.Data.ToProviderMask()))
			{
				flow.ContinueAddProvider();
			}

			await authFlowRepository.SaveAsync(flow, transactionCancellationToken);
			return flow;
		}, cancellationToken);
	}
}
