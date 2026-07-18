using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.Registration;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Lifecycle;

/// <summary>
/// Продовжує auth flow та його nickname reservation.
/// </summary>
public sealed class RenewAuthFlowWorkflow(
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

		flow.Renew();
		if (flow.Step is RegistrationStep registrationStep)
		{
			TimeSpan timeToLive = flow.ExpiresAt - DateTimeOffset.UtcNow;
			_ = await nicknameReservation.RenewAsync(
				registrationStep.Data.Nickname,
				flow.Id.Value,
				timeToLive,
				cancellationToken);
		}

		await authFlowRepository.SaveAsync(flow, cancellationToken);
		return flow;
	}
}
