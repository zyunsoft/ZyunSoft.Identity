using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Delivery;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.UserApproval;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

/// <summary>Відхиляє адресний запит авторизації.</summary>
public sealed class RejectUserAuthorizationRequestWorkflow(
	AuthFlowRepository authFlowRepository,
	AuthFlowDeliveryRepository authFlowDeliveryRepository,
	PostgreSqlTransaction postgreSqlTransaction)
{
	/// <summary>Видаляє запит, якщо він належить поточному користувачу.</summary>
	public async Task ExecuteAsync(AuthFlowId flowId, UserId userId, CancellationToken cancellationToken = default)
	{
		_ = await postgreSqlTransaction.ExecuteAsync(async transactionCancellationToken =>
		{
			AuthFlowAggregate flow = await authFlowRepository.FindByIdForUpdateAsync(flowId, transactionCancellationToken)
				?? throw new AuthFlowNotFoundException();
			if (flow.Step is not UserApprovalStep step || step.UserId != userId)
			{
				throw new AuthFlowInvalidTransitionException();
			}

			if (!flow.IsIntegrationTest)
			{
				DateTimeOffset now = DateTimeOffset.UtcNow;
				await authFlowDeliveryRepository.EnqueueAsync(
					new AuthFlowDelivery(Guid.NewGuid(), flow.Id, flow.ProjectId, ProjectDeliveryEventTypes.AuthFlowCancelled, flow.State, 0, now, now.AddDays(1), null),
					transactionCancellationToken);
			}

			await authFlowRepository.DeleteAsync(flowId, transactionCancellationToken);
			return true;
		}, cancellationToken);
	}
}
