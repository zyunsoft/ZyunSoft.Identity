using FluentMigrator;

using ZyunSoft.Identity.Migrator.Constants;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>Створює outbox доставки подій завершення сесій.</summary>
[Migration(202606050006)]
public sealed class CreateSessionTerminationDeliveries : Migration
{
	/// <inheritdoc />
	public override void Up()
	{
		if (Schema.Table(DatabaseTableNames.SessionTerminationDeliveries).Exists())
		{
			return;
		}

		_ = Create.Table(DatabaseTableNames.SessionTerminationDeliveries)
			.WithColumn("id").AsGuid().PrimaryKey()
			.WithColumn("session_id").AsGuid().NotNullable().Unique()
			.WithColumn("project_id").AsInt64().NotNullable()
			.WithColumn("attempt_count").AsInt32().NotNullable()
			.WithColumn("next_attempt_at").AsDateTimeOffset().NotNullable()
			.WithColumn("expires_at").AsDateTimeOffset().NotNullable()
			.WithColumn("last_error").AsString(int.MaxValue).Nullable();
		_ = Create.ForeignKey("fk_session_termination_deliveries_projects")
			.FromTable(DatabaseTableNames.SessionTerminationDeliveries).ForeignColumn("project_id")
			.ToTable(DatabaseTableNames.Projects).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);
		_ = Create.Index("ix_session_termination_deliveries_next_attempt_at")
			.OnTable(DatabaseTableNames.SessionTerminationDeliveries).OnColumn("next_attempt_at").Ascending();
		_ = Create.Index("ix_session_termination_deliveries_expires_at")
			.OnTable(DatabaseTableNames.SessionTerminationDeliveries).OnColumn("expires_at").Ascending();
	}

	/// <inheritdoc />
	public override void Down()
	{
		if (Schema.Table(DatabaseTableNames.SessionTerminationDeliveries).Exists())
		{
			_ = Delete.Table(DatabaseTableNames.SessionTerminationDeliveries);
		}
	}
}
