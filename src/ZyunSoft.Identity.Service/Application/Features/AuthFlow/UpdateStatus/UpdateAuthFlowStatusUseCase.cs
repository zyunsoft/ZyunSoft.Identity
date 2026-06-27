using ZyunSoft.Identity.Service.Contracts.Features.AuthFlow.UpdateStatus;
using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.AuthFlowId;

using DomainAuthFlow = ZyunSoft.Identity.Service.Domain.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Application.Features.AuthFlow.UpdateStatus;

/// <summary>
/// Use case зміни статусу auth flow.
/// </summary>
public sealed class UpdateAuthFlowStatusUseCase(AuthFlowRepository authFlowRepository)
{
	/// <summary>
	/// Виконує зміну статусу auth flow.
	/// </summary>
	/// <param name="input">Вхідні дані.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Результат зміни статусу.</returns>
	public async Task<UpdateAuthFlowStatusResult> ExecuteAsync(
		UpdateAuthFlowStatusInput input,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(input);

		DomainAuthFlow authFlow = await authFlowRepository.GetByIdAsync(
			new AuthFlowId(input.AuthFlowId),
			cancellationToken);

		switch (input.Status)
		{
			case AuthFlowStatus.Succeeded:
				authFlow.Succeed();
				break;
			case AuthFlowStatus.Cancelled:
				authFlow.Cancel();
				break;
			case AuthFlowStatus.Failed:
				authFlow.Fail();
				break;
			case AuthFlowStatus.Pending:
				break;
			case AuthFlowStatus.Expired:
				break;
			default:
				throw new ArgumentOutOfRangeException(
					nameof(input),
					input.Status,
					"Підтримуються лише terminal-статуси для ручної зміни.");
		}

		_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);

		return new UpdateAuthFlowStatusResult(authFlow.Id.Value, authFlow.Data.Status);
	}
}
