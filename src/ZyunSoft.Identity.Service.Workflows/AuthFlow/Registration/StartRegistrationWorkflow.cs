using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Registration;

/// <summary>
/// Починає registration flow та резервує nickname.
/// </summary>
public sealed class StartRegistrationWorkflow(
	AuthFlowRepository authFlowRepository,
	UserNicknameReservation nicknameReservation)
{
	/// <summary>
	/// Перевіряє і резервує nickname, а потім переводить flow у registration step.
	/// </summary>
	/// <summary>Виконує сценарій workflow.</summary>
	public async Task<AuthFlowAggregate> ExecuteAsync(
		AuthFlowId flowId,
		Nickname nickname,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flowId);
		ArgumentNullException.ThrowIfNull(nickname);

		if (await nicknameReservation.IsTakenAsync(nickname, cancellationToken))
		{
			throw new UserNicknameTakenException();
		}

		AuthFlowAggregate flow = await authFlowRepository.GetByIdAsync(flowId, cancellationToken);
		flow.StartRegistration(nickname);
		TimeSpan timeToLive = flow.ExpiresAt - DateTimeOffset.UtcNow;
		if (!await nicknameReservation.TryReserveAsync(
			nickname,
			flow.Id.Value,
			timeToLive,
			cancellationToken))
		{
			throw new UserNicknameTakenException();
		}

		try
		{
			await authFlowRepository.SaveAsync(flow, cancellationToken);
			return flow;
		}
		catch
		{
			_ = await nicknameReservation.ReleaseAsync(
				nickname,
				flow.Id.Value,
				CancellationToken.None);
			throw;
		}
	}
}
