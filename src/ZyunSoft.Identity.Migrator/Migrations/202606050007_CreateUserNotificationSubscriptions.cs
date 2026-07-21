using FluentMigrator;

using ZyunSoft.Identity.Migrator.Constants;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>Створює налаштування каналів користувацьких сповіщень.</summary>
[Migration(202606050007)]
public sealed class CreateUserNotificationSubscriptions : Migration
{
	/// <inheritdoc />
	public override void Up()
	{
		if (Schema.Table(DatabaseTableNames.UserNotificationSubscriptions).Exists())
		{
			return;
		}

		_ = Create.Table(DatabaseTableNames.UserNotificationSubscriptions)
			.WithColumn("user_id").AsInt64().NotNullable()
			.WithColumn("channel").AsInt64().NotNullable()
			.WithColumn("notification_type").AsInt64().NotNullable();
		_ = Create.PrimaryKey("pk_user_notification_subscriptions")
			.OnTable(DatabaseTableNames.UserNotificationSubscriptions)
			.Columns("user_id", "channel", "notification_type");
		_ = Create.ForeignKey("fk_user_notification_subscriptions_users")
			.FromTable(DatabaseTableNames.UserNotificationSubscriptions).ForeignColumn("user_id")
			.ToTable(DatabaseTableNames.Users).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);
	}

	/// <inheritdoc />
	public override void Down()
	{
		if (Schema.Table(DatabaseTableNames.UserNotificationSubscriptions).Exists())
		{
			_ = Delete.Table(DatabaseTableNames.UserNotificationSubscriptions);
		}
	}
}
