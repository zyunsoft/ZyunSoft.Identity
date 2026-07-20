using FluentMigrator;

using ZyunSoft.Identity.Migrator.Constants;
using ZyunSoft.Identity.Migrator.Environment;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>
/// Створює таблиці користувачів і зовнішніх акаунтів.
/// </summary>
[Migration(202606050001)]
public sealed class CreateUsers : Migration
{
	private static readonly Guid SeedUserExternalId = MigrationEnvironment.GetGuid(
		EnvironmentVariableNames.SeedUserExternalId);
	private static readonly string SeedUserNickname = MigrationEnvironment.GetString(
		EnvironmentVariableNames.SeedUserNickname);
	private const long SeedUserPermissions = 1;
	private static readonly string? SeedUserDiscordProviderId = MigrationEnvironment.GetOptionalString(EnvironmentVariableNames.SeedUserDiscordProviderId);
	private static readonly string? SeedUserTelegramProviderId = MigrationEnvironment.GetOptionalString(EnvironmentVariableNames.SeedUserTelegramProviderId);
	private static readonly string? SeedUserGoogleProviderId = MigrationEnvironment.GetOptionalString(EnvironmentVariableNames.SeedUserGoogleProviderId);

	/// <inheritdoc />
	public override void Up()
	{
		if (!Schema.Table(DatabaseTableNames.Users).Exists())
		{
			_ = Create.Table(DatabaseTableNames.Users)
				.WithColumn("id").AsInt64().PrimaryKey().Identity()
				.WithColumn("external_id").AsGuid().NotNullable().Unique()
				.WithColumn("nickname").AsString(20).NotNullable().Unique()
				.WithColumn("permissions").AsInt64().NotNullable()
				.WithColumn("totp_secret").AsString(int.MaxValue).Nullable()
				.WithColumn("created_at").AsDateTimeOffset().NotNullable().WithDefault(SystemMethods.CurrentUTCDateTime)
				.WithColumn("updated_at").AsDateTimeOffset().NotNullable().WithDefault(SystemMethods.CurrentUTCDateTime);
		}
		if (!Schema.Table(DatabaseTableNames.UserExternalAccounts).Exists())
		{
			_ = Create.Table(DatabaseTableNames.UserExternalAccounts)
				.WithColumn("user_id").AsInt64().NotNullable()
				.WithColumn("provider").AsInt64().NotNullable()
				.WithColumn("provider_id").AsString(250).NotNullable();

			_ = Create.PrimaryKey("pk_user_external_accounts")
				.OnTable(DatabaseTableNames.UserExternalAccounts)
				.Columns("user_id", "provider", "provider_id");

			_ = Create.ForeignKey("fk_user_external_accounts_users")
				.FromTable(DatabaseTableNames.UserExternalAccounts).ForeignColumn("user_id")
				.ToTable(DatabaseTableNames.Users).PrimaryColumn("id")
				.OnDelete(System.Data.Rule.Cascade);
		}

		Execute.Sql($"""
			CREATE UNIQUE INDEX IF NOT EXISTS ux_user_external_accounts_provider_provider_id
			ON {DatabaseTableNames.UserExternalAccounts} (provider, provider_id);
			""");

		Execute.Sql($"""
			INSERT INTO {DatabaseTableNames.Users} (
				external_id,
				nickname,
				permissions
			)
			VALUES (
				'{SeedUserExternalId:D}',
				'{SeedUserNickname.Replace("'", "''")}',
				{SeedUserPermissions}
			);
			""");

		InsertExternalAccountIfPresent(ProviderCodes.Discord, SeedUserDiscordProviderId);
		InsertExternalAccountIfPresent(ProviderCodes.Telegram, SeedUserTelegramProviderId);
		InsertExternalAccountIfPresent(ProviderCodes.Google, SeedUserGoogleProviderId);
	}

	/// <inheritdoc />
	public override void Down()
	{
		if (Schema.Table(DatabaseTableNames.UserExternalAccounts).Exists())
		{
			_ = Delete.Table(DatabaseTableNames.UserExternalAccounts);
		}

		if (Schema.Table(DatabaseTableNames.Users).Exists())
		{
			_ = Delete.Table(DatabaseTableNames.Users);
		}
	}

	private void InsertExternalAccountIfPresent(long provider, string? providerId)
	{
		if (string.IsNullOrWhiteSpace(providerId))
		{
			return;
		}

		var normalizedProviderId = providerId.Trim().Replace("'", "''");
		Execute.Sql($"""
			INSERT INTO {DatabaseTableNames.UserExternalAccounts} (
				user_id,
				provider,
				provider_id
			)
			VALUES (
				(
					SELECT id
					FROM {DatabaseTableNames.Users}
					WHERE external_id = '{SeedUserExternalId:D}'
				),
				{provider},
				'{normalizedProviderId}'
			);
			""");
	}
}
