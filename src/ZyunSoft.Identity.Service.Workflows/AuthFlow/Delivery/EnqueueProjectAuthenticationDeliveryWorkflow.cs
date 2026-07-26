using ZyunSoft.Identity.Service.Features.AuthFlow.Delivery;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Enums;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Delivery;

/// <summary>
/// Додає підтверджений auth flow до outbox цільового проєкта для RabbitMQ.
/// </summary>
public sealed class EnqueueProjectAuthenticationDeliveryWorkflow(
	ProjectRepository projectRepository,
	AuthFlowDeliveryRepository authFlowDeliveryRepository)
{
	/// <summary>
	/// Планує доставку через RabbitMQ для вже підтвердженого auth flow.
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

		if (flow.IsIntegrationTest)
		{
			return;
		}

		Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
		if (project.Data.AuthCompletion.Type != ProjectAuthCompletionType.MessageBroker)
		{
			return;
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
