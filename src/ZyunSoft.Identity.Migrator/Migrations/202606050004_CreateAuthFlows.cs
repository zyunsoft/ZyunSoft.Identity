using FluentMigrator;

using ZyunSoft.Identity.Migrator.Constants;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>
/// Створює таблицю auth flows.
/// </summary>
[Migration(202606050004)]
public sealed class CreateAuthFlows : Migration
{
	/// <inheritdoc />
	public override void Up()
	{
		if (Schema.Table(DatabaseTableNames.AuthFlows).Exists())
		{
			return;
		}

		_ = Create.Table(DatabaseTableNames.AuthFlows)
			.WithColumn("id").AsGuid().PrimaryKey()
			.WithColumn("project_id").AsInt64().NotNullable()
			.WithColumn("ip_address").AsCustom("inet").NotNullable()
			.WithColumn("type").AsInt64().NotNullable()
			.WithColumn("status").AsInt64().NotNullable()
			.WithColumn("secret").AsString(int.MaxValue).NotNullable()
			.WithColumn("provider").AsInt64().Nullable()
			.WithColumn("provider_id").AsString(250).Nullable()
			.WithColumn("user_id").AsInt64().Nullable()
			.WithColumn("nickname").AsString(20).Nullable()
			.WithColumn("created_at").AsDateTimeOffset().NotNullable()
			.WithColumn("expires_at").AsDateTimeOffset().NotNullable();

		_ = Create.ForeignKey("fk_auth_flows_projects")
			.FromTable(DatabaseTableNames.AuthFlows).ForeignColumn("project_id")
			.ToTable(DatabaseTableNames.Projects).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);

		_ = Create.ForeignKey("fk_auth_flows_users")
			.FromTable(DatabaseTableNames.AuthFlows).ForeignColumn("user_id")
			.ToTable(DatabaseTableNames.Users).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.SetNull);

		Execute.Sql($"""
			CREATE UNIQUE INDEX IF NOT EXISTS ux_auth_flows_project_ip_address
			ON {DatabaseTableNames.AuthFlows} (project_id, ip_address);
			""");
	}

	/// <inheritdoc />
	public override void Down()
	{
		if (Schema.Table(DatabaseTableNames.AuthFlows).Exists())
		{
			_ = Delete.Table(DatabaseTableNames.AuthFlows);
		}
	}
}
