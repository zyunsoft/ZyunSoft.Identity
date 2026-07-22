using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;
using SessionAggregate = ZyunSoft.Identity.Service.Features.Session.Session;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

/// <summary>
/// Продовжує auth flow на підставі вже підтвердженої сесії користувача.
/// </summary>
public sealed class ContinueAuthenticatedAuthFlowWorkflow(
	AuthFlowRepository authFlowRepository,
	ProjectRepository projectRepository,
	SessionRepository sessionRepository,
	UserRepository userRepository)
{
	/// <summary>Виконує сценарій workflow.</summary>
	public async Task<AuthFlowAggregate> ExecuteAsync(
		AuthFlowId flowId,
		SessionId sessionId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flowId);

		AuthFlowAggregate flow = await authFlowRepository.GetByIdAsync(flowId, cancellationToken);
		return await ExecuteAsync(flow, sessionId, cancellationToken);
	}

	/// <summary>Продовжує вже завантажений auth flow.</summary>
	public async Task<AuthFlowAggregate> ExecuteAsync(
		AuthFlowAggregate flow,
		SessionId sessionId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flow);
		ArgumentNullException.ThrowIfNull(sessionId);

		if (flow.Step is not AuthenticationStep)
		{
			throw new AuthFlowInvalidTransitionException();
		}

		SessionAggregate session = await sessionRepository.GetByIdAsync(sessionId, cancellationToken);
		User user = await userRepository.GetByIdAsync(session.Data.UserId, cancellationToken);
		ProviderIdentity providerIdentity = (user.Data.ExternalAccounts
			.FirstOrDefault(account => account.ProviderIdentity.Provider == session.Data.Provider)
			?? user.Data.ExternalAccounts.FirstOrDefault())
			?.ProviderIdentity
			?? throw new UserProviderNotLinkedException();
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
