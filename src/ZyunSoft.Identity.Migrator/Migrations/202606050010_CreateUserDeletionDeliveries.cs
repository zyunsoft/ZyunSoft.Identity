using FluentMigrator;

using ZyunSoft.Identity.Migrator.Constants;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>Створює outbox доставки подій видалення користувачів.</summary>
[Migration(202606050010)]
public sealed class CreateUserDeletionDeliveries : Migration
{
	/// <inheritdoc />
	public override void Up()
	{
		if (Schema.Table(DatabaseTableNames.UserDeletionDeliveries).Exists())
		{
			return;
		}

		_ = Create.Table(DatabaseTableNames.UserDeletionDeliveries)
			.WithColumn("id").AsGuid().PrimaryKey()
			.WithColumn("external_user_id").AsGuid().NotNullable()
			.WithColumn("project_id").AsInt64().NotNullable()
			.WithColumn("attempt_count").AsInt32().NotNullable()
			.WithColumn("next_attempt_at").AsDateTimeOffset().NotNullable()
			.WithColumn("expires_at").AsDateTimeOffset().NotNullable()
			.WithColumn("last_error").AsString(int.MaxValue).Nullable();
		_ = Create.Index("ux_user_deletion_deliveries_user_project")
			.OnTable(DatabaseTableNames.UserDeletionDeliveries)
			.OnColumn("external_user_id").Ascending()
			.OnColumn("project_id").Ascending()
			.WithOptions().Unique();
		_ = Create.ForeignKey("fk_user_deletion_deliveries_projects")
			.FromTable(DatabaseTableNames.UserDeletionDeliveries).ForeignColumn("project_id")
			.ToTable(DatabaseTableNames.Projects).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);
		_ = Create.Index("ix_user_deletion_deliveries_next_attempt_at")
			.OnTable(DatabaseTableNames.UserDeletionDeliveries).OnColumn("next_attempt_at").Ascending();
		_ = Create.Index("ix_user_deletion_deliveries_expires_at")
			.OnTable(DatabaseTableNames.UserDeletionDeliveries).OnColumn("expires_at").Ascending();
	}

	/// <inheritdoc />
	public override void Down()
	{
		if (Schema.Table(DatabaseTableNames.UserDeletionDeliveries).Exists())
		{
			_ = Delete.Table(DatabaseTableNames.UserDeletionDeliveries);
		}
	}
}
