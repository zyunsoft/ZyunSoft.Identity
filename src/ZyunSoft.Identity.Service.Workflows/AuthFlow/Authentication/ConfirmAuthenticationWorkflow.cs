using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Platform.Cryptography.Hashing;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.SecretHash;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;
using SessionAggregate = ZyunSoft.Identity.Service.Features.Session.Session;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

/// <summary>Створює сесію цільового проєкта та підтверджує auth flow.</summary>
public sealed class ConfirmAuthenticationWorkflow(
	AuthFlowRepository authFlowRepository,
	SessionRepository sessionRepository,
	ISecretHasher secretHasher,
	PostgreSqlTransaction postgreSqlTransaction)
{
	/// <summary>Виконує одноразове підтвердження flow від імені цільового проєкта.</summary>
	/// <param name="flowId">Ідентифікатор доставленого flow.</param>
	/// <param name="expectedProjectId">Проєкт, що одержав повідомлення.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Одноразові credentials створеної сесії.</returns>
	public async Task<ConfirmAuthenticationResult> ExecuteAsync(
		AuthFlowId flowId,
		ProjectId expectedProjectId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flowId);
		ArgumentNullException.ThrowIfNull(expectedProjectId);
		return await postgreSqlTransaction.ExecuteAsync(async transactionCancellationToken =>
		{
			AuthFlowAggregate flow = await authFlowRepository.FindByIdForUpdateAsync(flowId, transactionCancellationToken)
				?? throw new AuthFlowNotFoundException();
			if (flow.ProjectId != expectedProjectId)
			{
				throw new AuthFlowNotFoundException();
			}

			if (flow.Step is not ProjectConfirmationPendingStep step)
			{
				throw new AuthFlowInvalidTransitionException();
			}

			UserId userId = step.UserId;
			ProviderIdentity providerIdentity = step.ProviderIdentity;

			var secret = AuthFlowSecret.NewSecret().Value;
			SessionAggregate session = SessionAggregate.Create(
				userId,
				flow.ProjectId,
				providerIdentity.Provider,
				flow.IpAddress,
				new SecretHash(secretHasher.Hash(secret)));

			_ = await sessionRepository.SaveAsync(session, transactionCancellationToken);
			flow.CompleteProjectConfirmation();
			await authFlowRepository.SaveAsync(flow, transactionCancellationToken);
			return new ConfirmAuthenticationResult(session.Id, secret);
		}, cancellationToken);
	}
}

/// <summary>Дані створеної сесії та одноразовий відкритий секрет.</summary>
public sealed record ConfirmAuthenticationResult(SessionId SessionId, string Secret);
