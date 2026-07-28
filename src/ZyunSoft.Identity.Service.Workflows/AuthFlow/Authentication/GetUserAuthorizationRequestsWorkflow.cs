using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

/// <summary>Повертає адресні запити авторизації поточного користувача.</summary>
public sealed class GetUserAuthorizationRequestsWorkflow(
	AuthFlowRepository authFlowRepository,
	ProjectRepository projectRepository)
{
	/// <summary>Завантажує сторінку активних запитів разом з їхніми цільовими проєктами.</summary>
	public async Task<CursorPage<UserAuthorizationRequest, Guid>> ExecutePageAsync(
		UserId userId,
		Guid? cursor,
		bool previous,
		int pageSize,
		CancellationToken cancellationToken = default)
	{
		CursorPage<AuthFlowAggregate, Guid> page = await authFlowRepository.GetUserApprovalPageAsync(
			userId,
			cursor,
			previous,
			pageSize,
			cancellationToken);
		Task<UserAuthorizationRequest>[] loadingRequests = [.. page.Items.Select(async flow =>
		{
			Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
			return new UserAuthorizationRequest(flow, project);
		})];
		return new CursorPage<UserAuthorizationRequest, Guid>(
			await Task.WhenAll(loadingRequests),
			page.NextCursor,
			page.PreviousCursor);
	}

	/// <summary>Завантажує активні запити разом з їхніми цільовими проєктами.</summary>
	public async Task<IReadOnlyCollection<UserAuthorizationRequest>> ExecuteAsync(
		UserId userId,
		CancellationToken cancellationToken = default)
	{
		IReadOnlyCollection<AuthFlowAggregate> flows = await authFlowRepository.GetUserApprovalAsync(userId, cancellationToken);
		List<UserAuthorizationRequest> requests = new(flows.Count);
		foreach (AuthFlowAggregate flow in flows)
		{
			Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
			requests.Add(new UserAuthorizationRequest(flow, project));
		}

		return requests;
	}
}

/// <summary>Адресний запит та дані проєкта, який його створив.</summary>
public sealed record UserAuthorizationRequest(AuthFlowAggregate Flow, Project Project);
