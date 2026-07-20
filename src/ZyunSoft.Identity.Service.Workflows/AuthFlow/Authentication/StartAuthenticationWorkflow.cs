using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.AddProvider;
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
	/// <summary>Створює або повертає authentication flow, прив'язаний до браузера.</summary>
	/// <param name="projectExternalId">Зовнішній ідентифікатор цільового проєкта.</param>
	/// <param name="ipAddress">IP-адреса браузера.</param>
	/// <param name="browserFlowId">Ідентифікатор flow із захищеної browser-cookie.</param>
	/// <param name="browserFlowSecret">Секрет flow із захищеної browser-cookie.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Новий або раніше прив'язаний до браузера flow.</returns>
	public async Task<AuthFlowAggregate> ExecuteAsync(
		ProjectExternalId projectExternalId,
		IpAddress ipAddress,
		Guid? browserFlowId = null,
		string? browserFlowSecret = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(projectExternalId);
		ArgumentNullException.ThrowIfNull(ipAddress);

		Project project = await projectRepository.GetByExternalIdAsync(projectExternalId, cancellationToken);

		if (browserFlowId is not null && !string.IsNullOrWhiteSpace(browserFlowSecret))
		{
			AuthFlowAggregate? existingFlow = await authFlowRepository.FindByIdAsync(
				new AuthFlowId(browserFlowId.Value),
				cancellationToken);
			if (existingFlow is not null
				&& existingFlow.ProjectId == project.Id
				&& existingFlow.IpAddress == ipAddress
				&& existingFlow.Secret.Matches(browserFlowSecret))
			{
				if (existingFlow.Step is not AddProviderStep and not AddProviderConfirmationStep)
				{
					return existingFlow;
				}

				await authFlowRepository.DeleteAsync(existingFlow.Id, cancellationToken);
			}
		}

		AuthFlowAggregate flow = AuthFlowAggregate.CreateAuthentication(project.Id, ipAddress);
		await authFlowRepository.SaveAsync(flow, cancellationToken);
		return flow;
	}
}
