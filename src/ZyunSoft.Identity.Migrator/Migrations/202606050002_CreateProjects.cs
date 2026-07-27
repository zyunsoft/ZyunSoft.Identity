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
	private static readonly Guid SeedProjectExternalId = MigrationEnvironment.GetGuid(
		EnvironmentVariableNames.SeedProjectExternalId);

	private static readonly string ServiceProjectRedirectUrl = CreateServiceProjectRedirectUrl();

	/// <inheritdoc />
	public override void Up()
	{
		if (!Schema.Table(DatabaseTableNames.Projects).Exists())
		{
			_ = Create.Table(DatabaseTableNames.Projects)
				.WithColumn("id").AsInt64().PrimaryKey().Identity()
				.WithColumn("external_id").AsGuid().NotNullable().Unique()
				.WithColumn("owner_id").AsInt64().NotNullable()
				.WithColumn("secret_hash").AsString(int.MaxValue).NotNullable()
				.WithColumn("required_providers").AsInt64().NotNullable()
				.WithColumn("auth_completion_type").AsInt16().NotNullable()
				.WithColumn("auth_completion_redirect_url").AsString(int.MaxValue).Nullable()
				.WithColumn("auth_completion_session_termination_callback_url").AsString(int.MaxValue).Nullable()
				.WithColumn("auth_completion_broker_exchange_name").AsString(int.MaxValue).Nullable()
				.WithColumn("auth_completion_broker_routing_key").AsString(int.MaxValue).Nullable();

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

		Execute.Sql($"""
			INSERT INTO {DatabaseTableNames.Projects} (
				external_id,
				owner_id,
				secret_hash,
				required_providers,
				auth_completion_type,
				auth_completion_redirect_url,
				auth_completion_session_termination_callback_url,
				auth_completion_broker_exchange_name,
				auth_completion_broker_routing_key
			)
			VALUES (
				'{SeedProjectExternalId:D}',
				(
					SELECT id
					FROM {DatabaseTableNames.Users}
					WHERE external_id = '{MigrationEnvironment.GetGuid(EnvironmentVariableNames.SeedUserExternalId):D}'
				),
				'zyunsoft-identity-service',
				0,
				1,
				'{ServiceProjectRedirectUrl}',
				NULL,
				NULL,
				NULL
			)
			ON CONFLICT (external_id) DO UPDATE SET
				owner_id = EXCLUDED.owner_id,
				secret_hash = EXCLUDED.secret_hash,
				required_providers = EXCLUDED.required_providers,
				auth_completion_type = EXCLUDED.auth_completion_type,
				auth_completion_redirect_url = EXCLUDED.auth_completion_redirect_url,
				auth_completion_session_termination_callback_url = EXCLUDED.auth_completion_session_termination_callback_url,
				auth_completion_broker_exchange_name = EXCLUDED.auth_completion_broker_exchange_name,
				auth_completion_broker_routing_key = EXCLUDED.auth_completion_broker_routing_key;
			""");

		Execute.Sql($"""
			INSERT INTO {DatabaseTableNames.ProjectTranslations} (
				project_id,
				language,
				name,
				description
			)
			VALUES (
				(
					SELECT id
					FROM {DatabaseTableNames.Projects}
					WHERE external_id = '{SeedProjectExternalId:D}'
				),
				{LanguageCodes.Ukrainian},
				'Zyun ID',
				'Вхід, реєстрація та підключення способів входу.'
			)
			ON CONFLICT (project_id, language) DO UPDATE SET
				name = EXCLUDED.name,
				description = EXCLUDED.description;
			""");

		Execute.Sql($"""
			INSERT INTO {DatabaseTableNames.ProjectTranslations} (
				project_id,
				language,
				name,
				description
			)
			VALUES (
				(
					SELECT id
					FROM {DatabaseTableNames.Projects}
					WHERE external_id = '{SeedProjectExternalId:D}'
				),
				{LanguageCodes.English},
				'Zyun ID',
				'Sign in, registration, and connecting sign-in methods.'
			)
			ON CONFLICT (project_id, language) DO UPDATE SET
				name = EXCLUDED.name,
				description = EXCLUDED.description;
			""");
	}

	private static string CreateServiceProjectRedirectUrl()
	{
		return $"https://{MigrationEnvironment.GetString(EnvironmentVariableNames.IdentityHost)}/auth/complete";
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
