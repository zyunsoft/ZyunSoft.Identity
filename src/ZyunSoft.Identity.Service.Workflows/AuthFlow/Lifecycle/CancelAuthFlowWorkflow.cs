using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Delivery;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.Registration;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Lifecycle;

/// <summary>
/// Скасовує auth flow і звільняє nickname reservation.
/// </summary>
public sealed class CancelAuthFlowWorkflow(
	AuthFlowRepository authFlowRepository,
	AuthFlowDeliveryRepository authFlowDeliveryRepository,
	UserNicknameReservation nicknameReservation)
{
	/// <summary>Виконує сценарій workflow.</summary>
	public async Task ExecuteAsync(
		AuthFlowId flowId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flowId);
		AuthFlowAggregate flow = await authFlowRepository.GetByIdAsync(flowId, cancellationToken);
		await ExecuteAsync(flow, cancellationToken);
	}

	/// <summary>Скасовує вже завантажений auth flow.</summary>
	public async Task ExecuteAsync(
		AuthFlowAggregate flow,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flow);

		if (flow.Step is RegistrationStep registrationStep)
		{
			_ = await nicknameReservation.ReleaseAsync(
				registrationStep.Data.Nickname,
				flow.Id.Value,
				cancellationToken);
		}

		if (!flow.IsIntegrationTest)
		{
			DateTimeOffset now = DateTimeOffset.UtcNow;
			await authFlowDeliveryRepository.EnqueueAsync(
				new AuthFlowDelivery(
					Guid.NewGuid(),
					flow.Id,
					flow.ProjectId,
					ProjectDeliveryEventTypes.AuthFlowCancelled,
					flow.State,
					0,
					now,
					now.AddDays(1),
					null),
				cancellationToken);
		}

		await authFlowRepository.DeleteAsync(flow.Id, cancellationToken);
	}
}
