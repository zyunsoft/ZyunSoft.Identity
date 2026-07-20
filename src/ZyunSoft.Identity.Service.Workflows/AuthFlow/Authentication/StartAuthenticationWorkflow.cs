using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

/// <summary>
/// Починає або повертає активний flow автентифікації.
/// </summary>
public sealed class StartAuthenticationWorkflow(
	ProjectRepository projectRepository,
	AuthFlowRepository authFlowRepository)
{
	/// <summary>
	/// Створює authentication flow для проєкту, якщо активний flow ще не існує.
	/// </summary>
	/// <summary>Виконує сценарій workflow.</summary>
	public async Task<AuthFlowAggregate> ExecuteAsync(
		ProjectExternalId projectExternalId,
		IpAddress ipAddress,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(projectExternalId);
		ArgumentNullException.ThrowIfNull(ipAddress);

		Project project = await projectRepository.GetByExternalIdAsync(projectExternalId, cancellationToken);

		AuthFlowAggregate? existingFlow = await authFlowRepository.FindByIpAndProjectIdAsync(
			ipAddress,
			project.Id,
			cancellationToken);
		if (existingFlow is not null)
		{
			return existingFlow;
		}

		AuthFlowAggregate flow = AuthFlowAggregate.CreateAuthentication(project.Id, ipAddress);
		await authFlowRepository.SaveAsync(flow, cancellationToken);
		return flow;
	}
}
