using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.AccountDeletion;
using ZyunSoft.Identity.Service.Features.User.AccountDeletion.Exceptions;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserDeletionDelivery;

namespace ZyunSoft.Identity.Service.Workflows.UserAccountManagement;

/// <summary>
/// Координує безпечне видалення облікового запису та перевірку власних проєктів.
/// </summary>
public sealed class DeleteUserAccountWorkflow(
	UserRepository userRepository,
	ProjectRepository projectRepository,
	SessionRepository sessionRepository,
	UserAccountDeletion userAccountDeletion,
	EnqueueUserDeletionDeliveriesWorkflow enqueueUserDeletionDeliveriesWorkflow,
	PostgreSqlTransaction postgreSqlTransaction)
{
	/// <summary>
	/// Видаляє власний обліковий запис, якщо користувач не володіє проєктами.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="confirmationNickname">Ім'я користувача для підтвердження.</param>
	/// <param name="totpCode">Код TOTP, якщо двоетапну перевірку увімкнено.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання видалення.</returns>
	/// <exception cref="UserOwnsProjectsException">Виникає, якщо в користувача є власні проєкти.</exception>
	public async Task ExecuteAsync(
		UserId userId,
		string? confirmationNickname,
		string? totpCode,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);

		_ = await postgreSqlTransaction.ExecuteAsync(async transactionCancellationToken =>
		{
			User user = await userRepository.GetByIdAsync(userId, transactionCancellationToken);
			if (await projectRepository.HasAnyByOwnerIdAsync(userId, transactionCancellationToken))
			{
				throw new UserOwnsProjectsException();
			}

			IReadOnlyCollection<Session> sessions = await sessionRepository.FindByUserIdAsync(userId, transactionCancellationToken);
			foreach (Session session in sessions)
			{
				await sessionRepository.DeleteAsync(session.Id, transactionCancellationToken);
			}

			await userAccountDeletion.ValidateAsync(user, confirmationNickname, totpCode, transactionCancellationToken);
			await enqueueUserDeletionDeliveriesWorkflow.ExecuteAsync(user, transactionCancellationToken);
			await userRepository.DeleteAsync(user.Id, transactionCancellationToken);
			return true;
		}, cancellationToken);
	}
}
