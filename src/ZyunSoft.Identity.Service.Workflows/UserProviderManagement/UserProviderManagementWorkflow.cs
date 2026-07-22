using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount.Telegram;
using ZyunSoft.Identity.Service.Features.User.Notifications;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.Workflows.UserNotifications;

namespace ZyunSoft.Identity.Service.Workflows.UserProviderManagement;

/// <summary>
/// Керує способами входу користувача та пов'язаними сесіями.
/// </summary>
public sealed class UserProviderManagementWorkflow(
	UserRepository userRepository,
	ProjectRepository projectRepository,
	SessionRepository sessionRepository,
	UserNotificationSubscriptionRepository notificationSubscriptionRepository,
	EnqueueProviderChangedNotificationWorkflow enqueueProviderChangedNotificationWorkflow,
	PostgreSqlTransaction postgreSqlTransaction)
{
	/// <summary>
	/// Відв'язує спосіб входу та завершує сесії проєктів, вимоги яких більше не виконуються.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="provider">Провайдер, який потрібно відв'язати.</param>
	/// <param name="providerId">Ідентифікатор акаунта у провайдера.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Кількість завершених сесій.</returns>
	/// <exception cref="UserProviderNotLinkedException">Виникає, коли спосіб входу не підключено.</exception>
	public async Task<int> UnlinkAsync(
		UserId userId,
		Provider provider,
		string providerId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentException.ThrowIfNullOrWhiteSpace(providerId);

		return await postgreSqlTransaction.ExecuteAsync(async transactionCancellationToken =>
		{
			User user = await userRepository.GetByIdAsync(userId, transactionCancellationToken);
			var telegramChatId = GetTelegramChatId(user);
			if (!user.UnlinkProvider(provider, providerId))
			{
				throw new UserProviderNotLinkedException();
			}

			IReadOnlyCollection<Session> sessions = await sessionRepository.FindActiveByUserIdAsync(
				userId,
				transactionCancellationToken);
			Dictionary<ProjectId, Project> projects = [];
			foreach (ProjectId projectId in sessions.Select(session => session.Data.ProjectId).Distinct())
			{
				projects.Add(projectId, await projectRepository.GetByIdAsync(projectId, transactionCancellationToken));
			}

			Provider connectedProviders = user.Data.ToProviderMask();
			IReadOnlyCollection<Session> sessionsToTerminate = [.. sessions.Where(session =>
				session.Data.Provider == provider
				|| projects[session.Data.ProjectId].Data.RequiredProviders.HasAnyMissing(connectedProviders))];

			_ = await userRepository.SaveAsync(user, transactionCancellationToken);
			await enqueueProviderChangedNotificationWorkflow.ExecuteAsync(
				user,
				provider,
				UserNotificationType.ProviderUnlinked,
				telegramChatId,
				transactionCancellationToken);
			if (provider == Provider.Telegram)
			{
				IReadOnlyCollection<UserNotificationSubscription> subscriptions =
					await notificationSubscriptionRepository.FindByUserIdAsync(userId, transactionCancellationToken);
				await notificationSubscriptionRepository.ReplaceAsync(
					userId,
					[.. subscriptions.Where(subscription => subscription.Channel != UserNotificationChannel.Telegram)],
					transactionCancellationToken);
			}

			foreach (Session session in sessionsToTerminate)
			{
				await sessionRepository.DeleteAsync(session.Id, transactionCancellationToken);
			}

			return sessionsToTerminate.Count;
		}, cancellationToken);
	}

	private static long? GetTelegramChatId(User user)
	{
		UserExternalAccount? account = user.Data.FindExternalAccount(Provider.Telegram);
		return account is null ? null : TelegramChatId.FromProviderId(account.ProviderIdentity.ProviderId).Value;
	}
}
