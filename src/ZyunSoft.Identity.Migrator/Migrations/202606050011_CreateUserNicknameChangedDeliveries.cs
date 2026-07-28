using FluentMigrator;

using ZyunSoft.Identity.Migrator.Constants;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>Створює outbox доставки подій зміни нікнейма користувача.</summary>
[Migration(202606050011)]
public sealed class CreateUserNicknameChangedDeliveries : Migration
{
	/// <inheritdoc />
	public override void Up()
	{
		_ = Create.Table(DatabaseTableNames.UserNicknameChangedDeliveries)
			.WithColumn("id").AsGuid().PrimaryKey()
			.WithColumn("external_user_id").AsGuid().NotNullable()
			.WithColumn("previous_nickname").AsString(20).NotNullable()
			.WithColumn("nickname").AsString(20).NotNullable()
			.WithColumn("project_id").AsInt64().NotNullable()
			.WithColumn("attempt_count").AsInt32().NotNullable()
			.WithColumn("next_attempt_at").AsDateTimeOffset().NotNullable()
			.WithColumn("expires_at").AsDateTimeOffset().NotNullable()
			.WithColumn("last_error").AsString(int.MaxValue).Nullable();
		_ = Create.ForeignKey("fk_user_nickname_changed_deliveries_projects")
			.FromTable(DatabaseTableNames.UserNicknameChangedDeliveries).ForeignColumn("project_id")
			.ToTable(DatabaseTableNames.Projects).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);
		_ = Create.Index("ix_user_nickname_changed_deliveries_next_attempt_at")
			.OnTable(DatabaseTableNames.UserNicknameChangedDeliveries).OnColumn("next_attempt_at").Ascending();
		_ = Create.Index("ix_user_nickname_changed_deliveries_expires_at")
			.OnTable(DatabaseTableNames.UserNicknameChangedDeliveries).OnColumn("expires_at").Ascending();
	}

	/// <inheritdoc />
	public override void Down()
	{
		_ = Delete.Table(DatabaseTableNames.UserNicknameChangedDeliveries);
	}
}
