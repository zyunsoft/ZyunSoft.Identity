using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.AddProvider;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Provider;

/// <summary>
/// Створює auth flow для додавання способу входу авторизованому користувачу.
/// </summary>
public sealed class StartAddProviderWorkflow(AuthFlowRepository authFlowRepository)
{
	/// <summary>
	/// Створює flow додавання способу входу.
	/// </summary>
	/// <param name="projectId">Ідентифікатор системного проєкта Identity.</param>
	/// <param name="userId">Ідентифікатор авторизованого користувача.</param>
	/// <param name="ipAddress">IP-адреса браузера.</param>
	/// <param name="browserFlowId">Ідентифікатор flow із захищеної browser-cookie.</param>
	/// <param name="browserFlowSecret">Секрет flow із захищеної browser-cookie.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Створений flow.</returns>
	public async Task<AuthFlowAggregate> ExecuteAsync(
		ProjectId projectId,
		UserId userId,
		IpAddress ipAddress,
		Guid? browserFlowId = null,
		string? browserFlowSecret = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(ipAddress);

		if (browserFlowId is not null && !string.IsNullOrWhiteSpace(browserFlowSecret))
		{
			AuthFlowAggregate? existingFlow = await authFlowRepository.FindByIdAsync(
				new AuthFlowId(browserFlowId.Value),
				cancellationToken);
			if (existingFlow is not null
				&& existingFlow.ProjectId == projectId
				&& existingFlow.IpAddress == ipAddress
				&& existingFlow.Secret.Matches(browserFlowSecret)
				&& IsProviderManagementFlowForUser(existingFlow, userId))
			{
				return existingFlow;
			}
		}

		AuthFlowAggregate flow = AuthFlowAggregate.CreateAddProvider(projectId, ipAddress, userId);
		await authFlowRepository.SaveAsync(flow, cancellationToken);
		return flow;
	}

	private static bool IsProviderManagementFlowForUser(AuthFlowAggregate flow, UserId userId)
	{
		return flow.Step switch
		{
			AddProviderStep step => step.Data.UserId == userId,
			AddProviderConfirmationStep step => step.UserId == userId,
			_ => false
		};
	}
}
