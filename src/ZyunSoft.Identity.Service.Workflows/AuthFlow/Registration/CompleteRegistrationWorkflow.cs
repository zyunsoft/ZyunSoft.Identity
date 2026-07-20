using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.Registration;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation;
using ZyunSoft.Identity.Service.Features.User.Permissions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Registration;

/// <summary>
/// Створює користувача та завершує provider registration.
/// </summary>
public sealed class CompleteRegistrationWorkflow(
	AuthFlowRepository authFlowRepository,
	UserRepository userRepository,
	UserNicknameReservation nicknameReservation)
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
		if (flow.Step is not RegistrationStep registrationStep)
		{
			throw new AuthFlowInvalidTransitionException();
		}

		User? existingUser = await userRepository.FindByProviderAsync(
			providerIdentity.Provider,
			providerIdentity.ProviderId,
			cancellationToken);
		if (existingUser is not null)
		{
			throw new UserProviderAlreadyLinkedException();
		}

		User user = User.Create(registrationStep.Data.Nickname, new UserPermissions());
		user.Data.LinkProvider(user.Id, providerIdentity.Provider, providerIdentity.ProviderId);
		UserId userId = await userRepository.SaveAsync(user, cancellationToken);

		_ = await nicknameReservation.ReleaseAsync(
			registrationStep.Data.Nickname,
			flow.Id.Value,
			cancellationToken);

		flow.CompleteRegistration(userId, providerIdentity);
		await authFlowRepository.SaveAsync(flow, cancellationToken);
		return flow;
	}
}
