using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.User.Notifications.Persistence;

internal sealed class UserNotificationSubscriptionPersistence(
	NpgsqlDataSource dataSource,
	PostgreSqlTransaction transaction) : UserNotificationSubscriptionRepository
{
	public override async Task<IReadOnlyCollection<UserNotificationSubscription>> FindByUserIdAsync(
		UserId userId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);
		const string sql = """
			SELECT user_id AS UserId, channel AS Channel, notification_type AS NotificationType
			FROM user_notification_subscriptions
			WHERE user_id = @UserId
			ORDER BY channel, notification_type;
			""";
		IEnumerable<SubscriptionModel> models = await QueryAsync(sql, new { UserId = userId.Value }, cancellationToken);
		return [.. models.Select(ToDomain)];
	}

	public override async Task ReplaceAsync(
		UserId userId,
		IReadOnlyCollection<UserNotificationSubscription> subscriptions,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(subscriptions);
		if (subscriptions.Any(subscription => subscription.UserId != userId))
		{
			throw new ArgumentException("Усі підписки мають належати одному користувачу.", nameof(subscriptions));
		}

		_ = await transaction.ExecuteAsync(async token =>
		{
			NpgsqlConnection connection = transaction.Connection
				?? throw new InvalidOperationException("Збереження підписок має виконуватися в PostgreSQL-транзакції.");
			var keys = subscriptions
				.Select(subscription => $"{(long)subscription.Channel}:{(long)subscription.Type}")
				.ToArray();
			_ = await connection.ExecuteAsync(new CommandDefinition(
				"""
				DELETE FROM user_notification_subscriptions
				WHERE user_id = @UserId
					AND NOT (concat(channel, ':', notification_type) = ANY(@Keys));
				""",
				new { UserId = userId.Value, Keys = keys },
				transaction.Transaction,
				cancellationToken: token));

			const string insertSql = """
				INSERT INTO user_notification_subscriptions (user_id, channel, notification_type)
				VALUES (@UserId, @Channel, @NotificationType)
				ON CONFLICT DO NOTHING;
				""";
			foreach (UserNotificationSubscription subscription in subscriptions.Distinct())
			{
				_ = await connection.ExecuteAsync(new CommandDefinition(
					insertSql,
					new
					{
						UserId = userId.Value,
						Channel = (long)subscription.Channel,
						NotificationType = (long)subscription.Type
					},
					transaction.Transaction,
					cancellationToken: token));
			}

			return true;
		}, cancellationToken);
	}

	private async Task<IEnumerable<SubscriptionModel>> QueryAsync(string sql, object parameters, CancellationToken cancellationToken)
	{
		if (transaction.Connection is { } transactionConnection)
		{
			return await transactionConnection.QueryAsync<SubscriptionModel>(
				new CommandDefinition(sql, parameters, transaction.Transaction, cancellationToken: cancellationToken));
		}

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		return await connection.QueryAsync<SubscriptionModel>(
			new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
	}

	private static UserNotificationSubscription ToDomain(SubscriptionModel model)
	{
		return new UserNotificationSubscription(
			new UserId(model.UserId),
			(UserNotificationChannel)model.Channel,
			(UserNotificationType)model.NotificationType);
	}

	private sealed record SubscriptionModel(long UserId, long Channel, long NotificationType);
}
