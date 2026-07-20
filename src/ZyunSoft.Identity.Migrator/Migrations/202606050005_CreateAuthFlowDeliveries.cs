using FluentMigrator;

using ZyunSoft.Identity.Migrator.Constants;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>Створює outbox доставки підтверджених auth flow.</summary>
[Migration(202606050005)]
public sealed class CreateAuthFlowDeliveries : Migration
{
	/// <inheritdoc />
	public override void Up()
	{
		if (Schema.Table(DatabaseTableNames.AuthFlowDeliveries).Exists())
		{
			return;
		}

		_ = Create.Table(DatabaseTableNames.AuthFlowDeliveries)
			.WithColumn("id").AsGuid().NotNullable().Unique()
			.WithColumn("flow_id").AsGuid().PrimaryKey()
			.WithColumn("project_id").AsInt64().NotNullable()
			.WithColumn("attempt_count").AsInt32().NotNullable()
			.WithColumn("next_attempt_at").AsDateTimeOffset().NotNullable()
			.WithColumn("expires_at").AsDateTimeOffset().NotNullable()
			.WithColumn("last_error").AsString(int.MaxValue).Nullable();

		_ = Create.ForeignKey("fk_auth_flow_deliveries_auth_flows")
			.FromTable(DatabaseTableNames.AuthFlowDeliveries).ForeignColumn("flow_id")
			.ToTable(DatabaseTableNames.AuthFlows).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);
		_ = Create.ForeignKey("fk_auth_flow_deliveries_projects")
			.FromTable(DatabaseTableNames.AuthFlowDeliveries).ForeignColumn("project_id")
			.ToTable(DatabaseTableNames.Projects).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);
		_ = Create.Index("ix_auth_flow_deliveries_next_attempt_at")
			.OnTable(DatabaseTableNames.AuthFlowDeliveries).OnColumn("next_attempt_at").Ascending();
		_ = Create.Index("ix_auth_flow_deliveries_expires_at")
			.OnTable(DatabaseTableNames.AuthFlowDeliveries).OnColumn("expires_at").Ascending();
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
