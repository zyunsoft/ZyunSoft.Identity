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
/// Створює браузерну сесію Identity після явного підтвердження авторизації.
/// </summary>
public sealed class ConfirmIdentityAuthenticationWorkflow(
	AuthFlowRepository authFlowRepository,
	SessionRepository sessionRepository,
	ISecretHasher secretHasher)
{
	/// <summary>Виконує сценарій workflow.</summary>
	public async Task<ConfirmIdentityAuthenticationResult> ExecuteAsync(
		AuthFlowAggregate flow,
		ProjectId identityProjectId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flow);
		ArgumentNullException.ThrowIfNull(identityProjectId);

		(UserId userId, ProviderIdentity providerIdentity) = flow.Step switch
		{
			AuthenticationConfirmationStep step => (step.UserId, step.ProviderIdentity),
			RegistrationConfirmationStep step => (step.UserId, step.ProviderIdentity),
			AddProviderConfirmationStep step => (step.UserId, step.ProviderIdentity),
			_ => throw new AuthFlowInvalidTransitionException()
		};

		var secret = AuthFlowSecret.NewSecret().Value;
		Session session = Session.Create(userId, identityProjectId, providerIdentity.Provider, new SecretHash(secretHasher.Hash(secret)));
		_ = await sessionRepository.SaveAsync(session, cancellationToken);

		var requiresProjectConfirmation = flow.ProjectId != identityProjectId;
		if (requiresProjectConfirmation)
		{
			flow.StartProjectConfirmation();
			await authFlowRepository.SaveAsync(flow, cancellationToken);
		}
		else
		{
			await authFlowRepository.DeleteAsync(flow.Id, cancellationToken);
		}

		return new ConfirmIdentityAuthenticationResult(session.Id, secret, requiresProjectConfirmation);
	}
}

/// <summary>Результат створення браузерної сесії Identity.</summary>
public sealed record ConfirmIdentityAuthenticationResult(SessionId SessionId, string Secret, bool RequiresProjectConfirmation);
