using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.AddProvider;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Provider;

/// <summary>
/// Додає provider до користувача та завершує відповідний flow.
/// </summary>
public sealed class CompleteAddProviderWorkflow(
	AuthFlowRepository authFlowRepository,
	UserRepository userRepository)
{
	/// <summary>Виконує сценарій workflow.</summary>
	public async Task<AuthFlowAggregate?> ExecuteAsync(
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

		User user = await userRepository.GetByIdAsync(addProviderStep.Data.UserId, cancellationToken);
		User? existingUser = await userRepository.FindByProviderAsync(
			providerIdentity.Provider,
			providerIdentity.ProviderId,
			cancellationToken);
		if (existingUser is not null && existingUser.Id != user.Id)
		{
			return null;
		}

		user.Data.LinkProvider(user.Id, providerIdentity.Provider, providerIdentity.ProviderId);
		_ = await userRepository.SaveAsync(user.Data, user.Id, cancellationToken);

		flow.CompleteAddProvider(providerIdentity);
		await authFlowRepository.SaveAsync(flow, cancellationToken);
		return flow;
	}
}
