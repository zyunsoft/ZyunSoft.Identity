using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.Registration;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Registration;

/// <summary>
/// Повертає registration flow до кроку автентифікації.
/// </summary>
public sealed class ReturnToAuthenticationWorkflow(
	AuthFlowRepository authFlowRepository,
	UserNicknameReservation nicknameReservation)
{
	/// <summary>
	/// Звільняє nickname reservation і переводить flow до authentication step.
	/// </summary>
	/// <summary>Виконує сценарій workflow.</summary>
	public async Task<AuthFlowAggregate> ExecuteAsync(
		AuthFlowId flowId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flowId);

		AuthFlowAggregate flow = await authFlowRepository.GetByIdAsync(flowId, cancellationToken);

		if (flow.Step is not RegistrationStep registrationStep)
		{
			throw new AuthFlowInvalidTransitionException();
		}

		_ = await nicknameReservation.ReleaseAsync(
			registrationStep.Data.Nickname,
			flow.Id.Value,
			cancellationToken);

		flow.StartAuthentication();
		await authFlowRepository.SaveAsync(flow, cancellationToken);
		return flow;
	}
}
