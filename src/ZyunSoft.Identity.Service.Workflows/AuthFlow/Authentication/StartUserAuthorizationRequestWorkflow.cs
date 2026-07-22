using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Workflows.UserNotifications;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

/// <summary>Створює адресний запит на авторизацію за нікнеймом користувача.</summary>
public sealed class StartUserAuthorizationRequestWorkflow(
	ProjectRepository projectRepository,
	UserRepository userRepository,
	AuthFlowRepository authFlowRepository,
	EnqueueAuthorizationRequestReceivedNotificationWorkflow enqueueAuthorizationRequestReceivedNotificationWorkflow)
{
	/// <summary>Створює запит, доступний лише вказаному користувачу.</summary>
	public async Task<UserAuthorizationRequestStartResult> ExecuteAsync(
		ProjectExternalId projectExternalId,
		Nickname nickname,
		IpAddress ipAddress,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(projectExternalId);
		ArgumentNullException.ThrowIfNull(nickname);
		ArgumentNullException.ThrowIfNull(ipAddress);

		Project project = await projectRepository.GetByExternalIdAsync(projectExternalId, cancellationToken);
		User user = await userRepository.GetByNicknameAsync(nickname, cancellationToken);
		AuthFlowAggregate? existingFlow = await authFlowRepository.FindUserApprovalAsync(
			project.Id,
			user.Id,
			cancellationToken);
		if (existingFlow is not null)
		{
			return new UserAuthorizationRequestStartResult(existingFlow, false);
		}

		AuthFlowAggregate flow = AuthFlowAggregate.CreateUserApproval(project.Id, ipAddress, user.Id);
		await authFlowRepository.SaveAsync(flow, cancellationToken);
		await enqueueAuthorizationRequestReceivedNotificationWorkflow.ExecuteAsync(user, project, flow, cancellationToken);
		return new UserAuthorizationRequestStartResult(flow, true);
	}
}

/// <summary>Результат створення або повторного отримання адресного запиту.</summary>
public sealed record UserAuthorizationRequestStartResult(AuthFlowAggregate Flow, bool IsCreated);
