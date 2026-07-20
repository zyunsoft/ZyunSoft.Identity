using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Platform.Cryptography.Hashing;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.SecretHash;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

/// <summary>
/// Створює сесію та підтверджує auth flow.
/// </summary>
public sealed class ConfirmAuthenticationWorkflow(
	AuthFlowRepository authFlowRepository,
	SessionRepository sessionRepository,
	ISecretHasher secretHasher)
{
	/// <summary>Виконує сценарій workflow.</summary>
	public async Task<ConfirmAuthenticationResult> ExecuteAsync(
		AuthFlowId flowId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flowId);

		AuthFlowAggregate flow = await authFlowRepository.GetByIdAsync(flowId, cancellationToken);
		return await ExecuteAsync(flow, cancellationToken);
	}

	/// <summary>Створює сесію для вже завантаженого flow на кроці підтвердження.</summary>
	public async Task<ConfirmAuthenticationResult> ExecuteAsync(
		AuthFlowAggregate flow,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flow);

		(UserId userId, ProviderIdentity providerIdentity) = flow.Step switch
		{
			AuthenticationConfirmationStep step => (step.UserId, step.ProviderIdentity),
			RegistrationConfirmationStep step => (step.UserId, step.ProviderIdentity),
			AddProviderConfirmationStep step => (step.UserId, step.ProviderIdentity),
			_ => throw new AuthFlowInvalidTransitionException()
		};

		var secret = AuthFlowSecret.NewSecret().Value;
		Session session = Session.Create(
			userId,
			flow.ProjectId,
			providerIdentity.Provider,
			new SecretHash(secretHasher.Hash(secret)));

		_ = await sessionRepository.SaveAsync(session, cancellationToken);
		await authFlowRepository.DeleteAsync(flow.Id, cancellationToken);

		return new ConfirmAuthenticationResult(session.Id, secret);
	}
}

/// <summary>
/// Дані створеної сесії та одноразовий відкритий секрет.
/// </summary>
public sealed record ConfirmAuthenticationResult(SessionId SessionId, string Secret);
