using FluentMigrator;

using ZyunSoft.Identity.Migrator.Constants;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>Створює надійне сховище auth flow.</summary>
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
			.WithColumn("target_user_id").AsInt64().Nullable()
			.WithColumn("ip_address").AsString(45).NotNullable()
			.WithColumn("state").AsString(2048).NotNullable()
			.WithColumn("secret").AsString(int.MaxValue).NotNullable()
			.WithColumn("created_at").AsDateTimeOffset().NotNullable()
			.WithColumn("expires_at").AsDateTimeOffset().NotNullable()
			.WithColumn("step_type").AsString(80).NotNullable()
			.WithColumn("step_data").AsString(int.MaxValue).NotNullable();

		_ = Create.ForeignKey("fk_auth_flows_projects")
			.FromTable(DatabaseTableNames.AuthFlows).ForeignColumn("project_id")
			.ToTable(DatabaseTableNames.Projects).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);
		_ = Create.ForeignKey("fk_auth_flows_target_users")
			.FromTable(DatabaseTableNames.AuthFlows).ForeignColumn("target_user_id")
			.ToTable(DatabaseTableNames.Users).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);
		_ = Create.Index("ix_auth_flows_expires_at")
			.OnTable(DatabaseTableNames.AuthFlows).OnColumn("expires_at").Ascending();
		_ = Create.Index("ix_auth_flows_target_user_id")
			.OnTable(DatabaseTableNames.AuthFlows).OnColumn("target_user_id").Ascending();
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
