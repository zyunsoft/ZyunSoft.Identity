using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.Session.ProjectAccess;
using ZyunSoft.Identity.Service.Platform.Cryptography;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.SecretHash;
using ZyunSoft.Identity.Service.Workflows.UserNotifications;

using SessionAggregate = ZyunSoft.Identity.Service.Features.Session.Session;

namespace ZyunSoft.Identity.Service.Workflows.SessionManagement;

/// <summary>Створює сесію та атомарно додає пов'язані сповіщення до outbox.</summary>
public sealed class CreateSessionWorkflow(
	SessionRepository sessionRepository,
	UserProjectAccessRepository userProjectAccessRepository,
	EnqueueSessionCreatedNotificationWorkflow enqueueNotificationWorkflow,
	PostgreSqlTransaction transaction)
{
	/// <summary>Створює і зберігає нову сесію.</summary>
	public async Task<CreateSessionResult> ExecuteAsync(
		UserId userId,
		ProjectId projectId,
		Provider provider,
		IpAddress ipAddress,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentNullException.ThrowIfNull(ipAddress);

		return await transaction.ExecuteAsync(async transactionCancellationToken =>
		{
			var secret = AuthFlowSecret.NewSecret().Value;
			SessionAggregate session = SessionAggregate.Create(
				userId,
				projectId,
				provider,
				ipAddress,
				new SecretHash(SecretHasher.Hash(secret)));
			_ = await sessionRepository.SaveAsync(session, transactionCancellationToken);
			await userProjectAccessRepository.RecordAsync(userId, projectId, session.Data.CreatedAt, transactionCancellationToken);
			await enqueueNotificationWorkflow.ExecuteAsync(session, transactionCancellationToken);
			return new CreateSessionResult(session, secret);
		}, cancellationToken);
	}
}

/// <summary>Створена сесія та її відкритий секрет.</summary>
public sealed record CreateSessionResult(SessionAggregate Session, string Secret);
