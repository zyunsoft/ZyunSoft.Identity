using FluentMigrator;

using ZyunSoft.Identity.Migrator.Constants;
using ZyunSoft.Identity.Migrator.Environment;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>
/// Створює таблиці проєктів і перекладів та seed-дані базового проєкта сервісу.
/// </summary>
[Migration(202606050002)]
public sealed class CreateProjects : Migration
{
	private static readonly long SeedProjectId = MigrationEnvironment.GetLong(
		EnvironmentVariableNames.SeedProjectId);
	private static readonly Guid SeedProjectExternalId = MigrationEnvironment.GetGuid(
		EnvironmentVariableNames.SeedProjectExternalId);

	/// <inheritdoc />
	public override void Up()
	{
		if (!Schema.Table(DatabaseTableNames.Projects).Exists())
		{
			_ = Create.Table(DatabaseTableNames.Projects)
				.WithColumn("id").AsInt64().PrimaryKey().Identity()
				.WithColumn("external_id").AsGuid().NotNullable().Unique()
				.WithColumn("owner_id").AsInt64().NotNullable()
				.WithColumn("fingerprint").AsString(int.MaxValue).NotNullable()
				.WithColumn("required_providers").AsInt64().NotNullable()
				.WithColumn("auth_delivery_type").AsInt16().NotNullable()
				.WithColumn("auth_delivery_webhook_url").AsString(int.MaxValue).Nullable()
				.WithColumn("auth_delivery_broker_exchange_name").AsString(int.MaxValue).Nullable()
				.WithColumn("auth_delivery_broker_routing_key").AsString(int.MaxValue).Nullable();

			_ = Create.ForeignKey("fk_projects_users_owner")
				.FromTable(DatabaseTableNames.Projects).ForeignColumn("owner_id")
				.ToTable(DatabaseTableNames.Users).PrimaryColumn("id");
		}

		if (!Schema.Table(DatabaseTableNames.ProjectTranslations).Exists())
		{
			_ = Create.Table(DatabaseTableNames.ProjectTranslations)
				.WithColumn("project_id").AsInt64().NotNullable()
				.WithColumn("language").AsInt16().NotNullable()
				.WithColumn("name").AsString(120).NotNullable()
				.WithColumn("description").AsString(500).NotNullable();

			_ = Create.PrimaryKey("pk_project_translations")
				.OnTable(DatabaseTableNames.ProjectTranslations)
				.Columns("project_id", "language");

			_ = Create.ForeignKey("fk_project_translations_projects")
				.FromTable(DatabaseTableNames.ProjectTranslations).ForeignColumn("project_id")
				.ToTable(DatabaseTableNames.Projects).PrimaryColumn("id")
				.OnDelete(System.Data.Rule.Cascade);
		}

		_ = Insert.IntoTable(DatabaseTableNames.Projects).Row(new
		{
			id = SeedProjectId,
			external_id = SeedProjectExternalId,
			owner_id = MigrationEnvironment.GetLong(EnvironmentVariableNames.SeedUserId),
			fingerprint = "zyunsoft-identity-service",
			required_providers = 0L,
			auth_delivery_type = 0,
			auth_delivery_webhook_url = (string?)null,
			auth_delivery_broker_exchange_name = (string?)null,
			auth_delivery_broker_routing_key = (string?)null
		});

		_ = Insert.IntoTable(DatabaseTableNames.ProjectTranslations).Row(new
		{
			project_id = SeedProjectId,
			language = LanguageCodes.Ukrainian,
			name = "ZyunSoft Identity",
			description = "Сервіс автентифікації та керування ідентичністю ZyunSoft."
		});

		_ = Insert.IntoTable(DatabaseTableNames.ProjectTranslations).Row(new
		{
			project_id = SeedProjectId,
			language = LanguageCodes.English,
			name = "ZyunSoft Identity",
			description = "ZyunSoft authentication and identity management service."
		});

		Execute.Sql($"""
			SELECT setval(
				pg_get_serial_sequence('{DatabaseTableNames.Projects}', 'id'),
				(SELECT COALESCE(MAX(id), 1) FROM {DatabaseTableNames.Projects}),
				true);
			""");
	}

	/// <inheritdoc />
	public override void Down()
	{
		if (Schema.Table(DatabaseTableNames.ProjectTranslations).Exists())
		{
			_ = Delete.Table(DatabaseTableNames.ProjectTranslations);
		}

		if (Schema.Table(DatabaseTableNames.Projects).Exists())
		{
			_ = Delete.Table(DatabaseTableNames.Projects);
		}
	}
}
