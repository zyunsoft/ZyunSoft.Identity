using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

/// <summary>
/// Завершує provider authentication і визначає наступний крок flow.
/// </summary>
public sealed class CompleteAuthenticationWorkflow(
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
		if (flow.Step is not AuthenticationStep)
		{
			throw new AuthFlowInvalidTransitionException();
		}

		User? user = await userRepository.FindByProviderAsync(
			providerIdentity.Provider,
			providerIdentity.ProviderId,
			cancellationToken) ?? throw new UserProviderNotLinkedException();
		Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
		flow.CompleteAuthentication(user.Id, providerIdentity);
		if (project.Data.RequiredProviders.HasAnyMissing(user.Data.ToProviderMask()))
		{
			flow.StartAddProvider(user.Id);
		}

		await authFlowRepository.SaveAsync(flow, cancellationToken);
		return flow;
	}
}
