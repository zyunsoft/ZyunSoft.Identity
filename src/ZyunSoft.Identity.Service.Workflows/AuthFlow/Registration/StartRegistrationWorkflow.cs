using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Registration;

/// <summary>
/// Починає registration flow та резервує nickname.
/// </summary>
public sealed class StartRegistrationWorkflow(
	ProjectRepository projectRepository,
	AuthFlowRepository authFlowRepository,
	UserNicknameReservation nicknameReservation)
{
	/// <summary>
	/// Перевіряє і резервує nickname, а потім переводить flow у registration step.
	/// </summary>
	/// <summary>Виконує сценарій workflow.</summary>
	public async Task<AuthFlowAggregate?> ExecuteAsync(
		ProjectId projectId,
		IpAddress ipAddress,
		Nickname nickname,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentNullException.ThrowIfNull(ipAddress);
		ArgumentNullException.ThrowIfNull(nickname);

		_ = await projectRepository.GetByIdAsync(projectId, cancellationToken);
		if (await nicknameReservation.IsTakenAsync(nickname, cancellationToken))
		{
			return null;
		}

		AuthFlowAggregate? flow = await authFlowRepository.FindByIpAndProjectIdAsync(
			ipAddress,
			projectId,
			cancellationToken);
		flow ??= AuthFlowAggregate.CreateAuthentication(projectId, ipAddress);

		flow.StartRegistration(nickname);
		TimeSpan timeToLive = flow.ExpiresAt - DateTimeOffset.UtcNow;
		if (!await nicknameReservation.TryReserveAsync(
			nickname,
			flow.Id.Value,
			timeToLive,
			cancellationToken))
		{
			return null;
		}

		await authFlowRepository.SaveAsync(flow, cancellationToken);
		return flow;
	}
}
