using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.AddProvider;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.UserApproval;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

/// <summary>Підтверджує адресний запит авторизації його одержувачем.</summary>
public sealed class ApproveUserAuthorizationRequestWorkflow(
	AuthFlowRepository authFlowRepository,
	ProjectRepository projectRepository,
	SessionRepository sessionRepository,
	UserRepository userRepository,
	UserTotpAuthentication userTotpAuthentication,
	PostgreSqlTransaction postgreSqlTransaction)
{
	/// <summary>Підтверджує запит від імені поточного користувача та за потреби вимагає додатковий спосіб входу.</summary>
	public async Task<UserAuthorizationRequestApprovalResult> ExecuteAsync(
			AuthFlowId flowId,
			UserId userId,
			SessionId sessionId,
			string? totpCode,
			CancellationToken cancellationToken = default)
	{
		return await postgreSqlTransaction.ExecuteAsync(async transactionCancellationToken =>
		{
			AuthFlowAggregate flow = await authFlowRepository.FindByIdForUpdateAsync(flowId, transactionCancellationToken)
				?? throw new AuthFlowNotFoundException();
			if (flow.TargetUserId != userId)
			{
				throw new AuthFlowInvalidTransitionException();
			}
			if (flow.Step is AddProviderStep addProviderStep && addProviderStep.Data.UserId == userId)
			{
				return new UserAuthorizationRequestApprovalResult(flow, true);
			}
			if (flow.Step is not UserApprovalStep approvalStep || approvalStep.UserId != userId)
			{
				throw new AuthFlowInvalidTransitionException();
			}

			Session session = await sessionRepository.GetByIdAsync(sessionId, transactionCancellationToken);
			if (session.Data.UserId != userId)
			{
				throw new AuthFlowInvalidTransitionException();
			}

			await userTotpAuthentication.VerifyForAuthenticationAsync(userId, totpCode, transactionCancellationToken);
			User user = await userRepository.GetByIdAsync(userId, transactionCancellationToken);
			UserExternalAccount account = user.Data.FindExternalAccount(session.Data.Provider)
				?? throw new UserProviderNotLinkedException();
			Project project = await projectRepository.GetByIdAsync(flow.ProjectId, transactionCancellationToken);

			flow.ApproveUserAuthorization(account.ProviderIdentity);
			var requiresProviderConnection = project.Data.RequiredProviders.HasAnyMissing(user.Data.ToProviderMask());
			if (requiresProviderConnection)
			{
				flow.StartAddProvider(userId);
			}

			await authFlowRepository.SaveAsync(flow, transactionCancellationToken);
			return new UserAuthorizationRequestApprovalResult(flow, requiresProviderConnection);
		}, cancellationToken);
	}
}

/// <summary>Результат рішення користувача щодо адресного запиту.</summary>
public sealed record UserAuthorizationRequestApprovalResult(AuthFlowAggregate Flow, bool RequiresProviderConnection);
