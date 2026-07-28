using FluentMigrator;

using ZyunSoft.Identity.Migrator.Constants;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>Зберігає проєкти, у яких користувач хоча б раз мав сесію.</summary>
[Migration(202606050009)]
public sealed class CreateUserProjectAccesses : Migration
{
	/// <inheritdoc />
	public override void Up()
	{
		if (Schema.Table(DatabaseTableNames.UserProjectAccesses).Exists())
		{
			return;
		}

		_ = Create.Table(DatabaseTableNames.UserProjectAccesses)
			.WithColumn("user_id").AsInt64().NotNullable()
			.WithColumn("project_id").AsInt64().NotNullable()
			.WithColumn("last_authenticated_at").AsDateTimeOffset().NotNullable();
		_ = Create.PrimaryKey("pk_user_project_accesses")
			.OnTable(DatabaseTableNames.UserProjectAccesses)
			.Columns("user_id", "project_id");
		_ = Create.ForeignKey("fk_user_project_accesses_users")
			.FromTable(DatabaseTableNames.UserProjectAccesses).ForeignColumn("user_id")
			.ToTable(DatabaseTableNames.Users).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);
		_ = Create.ForeignKey("fk_user_project_accesses_projects")
			.FromTable(DatabaseTableNames.UserProjectAccesses).ForeignColumn("project_id")
			.ToTable(DatabaseTableNames.Projects).PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);
	}

	/// <inheritdoc />
	public override void Down()
	{
		if (Schema.Table(DatabaseTableNames.UserProjectAccesses).Exists())
		{
			_ = Delete.Table(DatabaseTableNames.UserProjectAccesses);
		}
	}
}
