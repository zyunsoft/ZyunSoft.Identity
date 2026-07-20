using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.AddProvider;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Provider;

/// <summary>
/// Додає спосіб входу до користувача та продовжує або завершує auth flow.
/// </summary>
public sealed class CompleteAddProviderWorkflow(
	AuthFlowRepository authFlowRepository,
	ProjectRepository projectRepository,
	UserRepository userRepository)
{
	/// <summary>Виконує сценарій workflow.</summary>
	public async Task<AuthFlowAggregate> ExecuteAsync(
		AuthFlowId flowId,
		ProviderIdentity providerIdentity,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flowId);
		ArgumentNullException.ThrowIfNull(providerIdentity);

		AuthFlowAggregate flow = await authFlowRepository.GetByIdAsync(flowId, cancellationToken);
		if (flow.Step is not AddProviderStep addProviderStep)
		{
			throw new AuthFlowInvalidTransitionException();
		}

		Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
		User user = await userRepository.GetByIdAsync(addProviderStep.Data.UserId, cancellationToken);
		User? existingUser = await userRepository.FindByProviderAsync(
			providerIdentity.Provider,
			providerIdentity.ProviderId,
			cancellationToken);
		if (existingUser is not null && existingUser.Id != user.Id)
		{
			throw new UserProviderAlreadyLinkedException();
		}

		user.Data.LinkProvider(user.Id, providerIdentity.Provider, providerIdentity.ProviderId);
		_ = await userRepository.SaveAsync(user, cancellationToken);

		flow.CompleteAddProvider(providerIdentity);
		if (project.Data.RequiredProviders.HasAnyMissing(user.Data.ToProviderMask()))
		{
			flow.ContinueAddProvider();
		}

		await authFlowRepository.SaveAsync(flow, cancellationToken);
		return flow;
	}
}
