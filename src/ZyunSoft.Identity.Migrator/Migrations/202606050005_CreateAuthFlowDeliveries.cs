using FluentMigrator;

using ZyunSoft.Identity.Migrator.Constants;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>Створює outbox доставки подій життєвого циклу auth flow.</summary>
[Migration(202606050005)]
public sealed class CreateAuthFlowDeliveries : Migration
{
	/// <inheritdoc />
	public override void Up()
	{
		_ = Create.Table(DatabaseTableNames.AuthFlowDeliveries)
			.WithColumn("id").AsGuid().PrimaryKey()
			.WithColumn("flow_id").AsGuid().NotNullable()
			.WithColumn("project_id").AsInt64().NotNullable()
			.WithColumn("event_type").AsString(64).NotNullable()
			.WithColumn("state").AsString(int.MaxValue).Nullable()
			.WithColumn("attempt_count").AsInt32().NotNullable()
			.WithColumn("next_attempt_at").AsDateTimeOffset().NotNullable()
			.WithColumn("expires_at").AsDateTimeOffset().NotNullable()
			.WithColumn("last_error").AsString(int.MaxValue).Nullable();

		_ = Create.ForeignKey("fk_auth_flow_deliveries_projects")
			.FromTable(DatabaseTableNames.AuthFlowDeliveries).ForeignColumn("project_id")
			.ToTable(DatabaseTableNames.Projects).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);
		_ = Create.Index("ix_auth_flow_deliveries_next_attempt_at")
			.OnTable(DatabaseTableNames.AuthFlowDeliveries).OnColumn("next_attempt_at").Ascending();
		_ = Create.Index("ix_auth_flow_deliveries_expires_at")
			.OnTable(DatabaseTableNames.AuthFlowDeliveries).OnColumn("expires_at").Ascending();

		_ = Create.UniqueConstraint("uq_auth_flow_deliveries_flow_event")
			.OnTable(DatabaseTableNames.AuthFlowDeliveries)
			.Columns("flow_id", "event_type");
	}

	/// <inheritdoc />
	public override void Down()
	{
		if (Schema.Table(DatabaseTableNames.AuthFlowDeliveries).Exists())
		{
			_ = Delete.Table(DatabaseTableNames.AuthFlowDeliveries);
		}
	}
}
