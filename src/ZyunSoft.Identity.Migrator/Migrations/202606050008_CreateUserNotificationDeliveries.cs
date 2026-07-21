using FluentMigrator;

using ZyunSoft.Identity.Migrator.Constants;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>Створює outbox доставки користувацьких сповіщень.</summary>
[Migration(202606050008)]
public sealed class CreateUserNotificationDeliveries : Migration
{
	/// <inheritdoc />
	public override void Up()
	{
		if (Schema.Table(DatabaseTableNames.UserNotificationDeliveries).Exists())
		{
			return;
		}

		_ = Create.Table(DatabaseTableNames.UserNotificationDeliveries)
			.WithColumn("id").AsGuid().PrimaryKey()
			.WithColumn("user_id").AsInt64().NotNullable()
			.WithColumn("channel").AsInt64().NotNullable()
			.WithColumn("notification_type").AsInt64().NotNullable()
			.WithColumn("payload").AsCustom("jsonb").NotNullable()
			.WithColumn("attempt_count").AsInt32().NotNullable()
			.WithColumn("next_attempt_at").AsDateTimeOffset().NotNullable()
			.WithColumn("expires_at").AsDateTimeOffset().NotNullable()
			.WithColumn("last_error").AsString(int.MaxValue).Nullable();
		_ = Create.ForeignKey("fk_user_notification_deliveries_subscriptions")
			.FromTable(DatabaseTableNames.UserNotificationDeliveries)
			.ForeignColumns("user_id", "channel", "notification_type")
			.ToTable(DatabaseTableNames.UserNotificationSubscriptions)
			.PrimaryColumns("user_id", "channel", "notification_type")
			.OnDelete(System.Data.Rule.Cascade);
		_ = Create.Index("ix_user_notification_deliveries_next_attempt_at")
			.OnTable(DatabaseTableNames.UserNotificationDeliveries).OnColumn("next_attempt_at").Ascending();
		_ = Create.Index("ix_user_notification_deliveries_expires_at")
			.OnTable(DatabaseTableNames.UserNotificationDeliveries).OnColumn("expires_at").Ascending();
	}

	/// <inheritdoc />
	public override void Down()
	{
		if (Schema.Table(DatabaseTableNames.UserNotificationDeliveries).Exists())
		{
			_ = Delete.Table(DatabaseTableNames.UserNotificationDeliveries);
		}
	}
}
