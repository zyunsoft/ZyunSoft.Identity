using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.UserApproval;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

/// <summary>Відхиляє адресний запит авторизації.</summary>
public sealed class RejectUserAuthorizationRequestWorkflow(
	AuthFlowRepository authFlowRepository,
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

			await authFlowRepository.DeleteAsync(flowId, transactionCancellationToken);
			return true;
		}, cancellationToken);
	}
}
