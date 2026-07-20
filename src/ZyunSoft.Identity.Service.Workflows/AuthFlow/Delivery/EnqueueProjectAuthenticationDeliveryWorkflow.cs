using ZyunSoft.Identity.Service.Features.AuthFlow.Delivery;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.AuthDelivery.Enums;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Delivery;

/// <summary>
/// Додає підтверджений auth flow до outbox цільового проєкта.
/// </summary>
public sealed class EnqueueProjectAuthenticationDeliveryWorkflow(
	ProjectRepository projectRepository,
	AuthFlowDeliveryRepository authFlowDeliveryRepository)
{
	/// <summary>
	/// Планує доставку для вже підтвердженого auth flow.
	/// </summary>
	/// <param name="flow">Auth flow, що очікує підтвердження цільовим проєктом.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	public async Task ExecuteAsync(AuthFlowAggregate flow, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flow);
		if (flow.Step is not ProjectConfirmationPendingStep)
		{
			throw new AuthFlowInvalidTransitionException();
		}

		Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
		if (project.Data.AuthDelivery.Type == ProjectAuthDeliveryType.Disabled)
		{
			throw new InvalidOperationException("Auth delivery is disabled for the project.");
		}

		DateTimeOffset now = DateTimeOffset.UtcNow;
		AuthFlowDelivery delivery = new(
			Guid.NewGuid(),
			flow.Id,
			project.Id,
			AttemptCount: 0,
			NextAttemptAt: now,
			flow.ExpiresAt,
			LastError: null);
		await authFlowDeliveryRepository.EnqueueAsync(delivery, cancellationToken);
	}
}
