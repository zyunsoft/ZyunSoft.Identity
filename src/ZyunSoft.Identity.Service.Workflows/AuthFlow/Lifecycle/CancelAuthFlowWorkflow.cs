using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.Registration;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Lifecycle;

/// <summary>
/// Скасовує auth flow і звільняє nickname reservation.
/// </summary>
public sealed class CancelAuthFlowWorkflow(
	AuthFlowRepository authFlowRepository,
	UserNicknameReservation nicknameReservation)
{
	/// <summary>Виконує сценарій workflow.</summary>
	public async Task<AuthFlowAggregate> ExecuteAsync(
		AuthFlowId flowId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flowId);
		AuthFlowAggregate flow = await authFlowRepository.GetByIdAsync(flowId, cancellationToken);

		if (flow.Step is RegistrationStep registrationStep)
		{
			_ = await nicknameReservation.ReleaseAsync(
				registrationStep.Data.Nickname,
				flow.Id.Value,
				cancellationToken);
		}

		flow.Cancel();
		await authFlowRepository.SaveAsync(flow, cancellationToken);
		return flow;
	}
}
