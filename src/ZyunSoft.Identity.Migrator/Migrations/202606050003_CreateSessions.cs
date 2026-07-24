using FluentMigrator;

using ZyunSoft.Identity.Migrator.Constants;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>
/// Створює таблицю сесій.
/// </summary>
[Migration(202606050003)]
public sealed class CreateSessions : Migration
{
	/// <inheritdoc />
	public override void Up()
	{
		if (Schema.Table(DatabaseTableNames.Sessions).Exists())
		{
			return;
		}

		_ = Create.Table(DatabaseTableNames.Sessions)
			.WithColumn("id").AsGuid().PrimaryKey()
			.WithColumn("user_id").AsInt64().NotNullable()
			.WithColumn("project_id").AsInt64().NotNullable()
			.WithColumn("provider").AsInt64().NotNullable()
			.WithColumn("ip_address").AsString(45).NotNullable()
			.WithColumn("secret_hash").AsString(int.MaxValue).NotNullable()
			.WithColumn("created_at").AsDateTimeOffset().NotNullable()
			.WithColumn("last_renewed_at").AsDateTimeOffset().NotNullable()
			.WithColumn("expires_at").AsDateTimeOffset().NotNullable();

		_ = Create.ForeignKey("fk_sessions_users")
			.FromTable(DatabaseTableNames.Sessions).ForeignColumn("user_id")
			.ToTable(DatabaseTableNames.Users).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);

		_ = Create.ForeignKey("fk_sessions_projects")
			.FromTable(DatabaseTableNames.Sessions).ForeignColumn("project_id")
			.ToTable(DatabaseTableNames.Projects).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);

		_ = Create.Index("ix_sessions_user_id")
			.OnTable(DatabaseTableNames.Sessions)
			.OnColumn("user_id").Ascending();

		_ = Create.Index("ix_sessions_project_id")
			.OnTable(DatabaseTableNames.Sessions)
			.OnColumn("project_id").Ascending();
	}

	/// <inheritdoc />
	public override void Down()
	{
		if (Schema.Table(DatabaseTableNames.Sessions).Exists())
		{
			_ = Delete.Table(DatabaseTableNames.Sessions);
		}
	}
}
