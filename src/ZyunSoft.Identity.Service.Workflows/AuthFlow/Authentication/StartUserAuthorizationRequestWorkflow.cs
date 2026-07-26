using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Workflows.UserNotifications;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

/// <summary>Створює адресний запит на авторизацію за зовнішнім UUID користувача.</summary>
public sealed class StartUserAuthorizationRequestWorkflow(
	ProjectRepository projectRepository,
	UserRepository userRepository,
	AuthFlowRepository authFlowRepository,
	EnqueueAuthorizationRequestReceivedNotificationWorkflow enqueueAuthorizationRequestReceivedNotificationWorkflow,
	PostgreSqlTransaction postgreSqlTransaction)
{
	/// <summary>Створює запит, доступний лише користувачу з указаним зовнішнім UUID.</summary>
	public async Task<UserAuthorizationRequestStartResult> ExecuteAsync(
		ProjectExternalId projectExternalId,
		UserExternalId userExternalId,
		IpAddress ipAddress,
		string state,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(projectExternalId);
		ArgumentNullException.ThrowIfNull(userExternalId);
		ArgumentNullException.ThrowIfNull(ipAddress);

		User user = await userRepository.GetByExternalIdAsync(userExternalId, cancellationToken);
		return await CreateAsync(projectExternalId, user, ipAddress, state, cancellationToken);
	}

	/// <summary>Створює внутрішній адресний запит без зовнішнього state.</summary>
	public Task<UserAuthorizationRequestStartResult> ExecuteAsync(
		ProjectExternalId projectExternalId,
		UserExternalId userExternalId,
		IpAddress ipAddress,
		CancellationToken cancellationToken = default)
	{
		return ExecuteAsync(projectExternalId, userExternalId, ipAddress, "identity", cancellationToken);
	}

	private async Task<UserAuthorizationRequestStartResult> CreateAsync(
		ProjectExternalId projectExternalId,
		User user,
		IpAddress ipAddress,
		string state,
		CancellationToken cancellationToken)
	{
		return await postgreSqlTransaction.ExecuteAsync(async transactionCancellationToken =>
		{
			Project project = await projectRepository.GetByExternalIdAsync(projectExternalId, transactionCancellationToken);
			AuthFlowAggregate? existingFlow = await authFlowRepository.FindUserApprovalAsync(
				project.Id,
				user.Id,
				transactionCancellationToken);
			if (existingFlow is not null)
			{
				return new UserAuthorizationRequestStartResult(existingFlow, false);
			}

			AuthFlowAggregate flow = AuthFlowAggregate.CreateUserApproval(project.Id, ipAddress, user.Id, state);
			await authFlowRepository.SaveAsync(flow, transactionCancellationToken);
			await enqueueAuthorizationRequestReceivedNotificationWorkflow.ExecuteAsync(user, project, flow, transactionCancellationToken);
			return new UserAuthorizationRequestStartResult(flow, true);
		}, cancellationToken);
	}
}

/// <summary>Результат створення або повторного отримання адресного запиту.</summary>
public sealed record UserAuthorizationRequestStartResult(AuthFlowAggregate Flow, bool IsCreated);
