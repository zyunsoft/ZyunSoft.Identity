using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

/// <summary>
/// Повертає дані для підтвердження авторизації.
/// </summary>
public sealed class GetAuthFlowConfirmationStatusWorkflow(
	ProjectRepository projectRepository,
	UserRepository userRepository)
{
	/// <summary>Виконує сценарій workflow.</summary>
	public async Task<AuthFlowConfirmationStatus> ExecuteAsync(
		AuthFlowAggregate flow,
		Language language,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flow);

		UserId userId = flow.Step switch
		{
			AuthenticationConfirmationStep step => step.UserId,
			TelegramQrAuthenticationConfirmationStep step => step.UserId,
			RegistrationConfirmationStep step => step.UserId,
			AddProviderConfirmationStep step => step.UserId,
			_ => throw new AuthFlowInvalidTransitionException()
		};

		Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
		User user = await userRepository.GetByIdAsync(userId, cancellationToken);

		return new AuthFlowConfirmationStatus(
			user.Data.Nickname.Value,
			project.Data.GetName(language).Value,
			project.Data.GetDescription(language).Value);
	}
}

/// <summary>
/// Дані, які користувач підтверджує перед створенням сесії.
/// </summary>
public sealed record AuthFlowConfirmationStatus(
	string Nickname,
	string ProjectName,
	string ProjectDescription);
