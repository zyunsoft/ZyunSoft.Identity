using FluentMigrator;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>
/// Додає просту таблицю для перевірки роботи мігратора.
/// </summary>
[Migration(202605270001)]
public sealed class CreateMigrationTestItems : Migration
{
	/// <inheritdoc />
	public override void Up()
	{
		if (Schema.Table("migration_test_items").Exists())
		{
			return;
		}

		_ = Create.Table("migration_test_items")
			.WithColumn("id").AsInt64().PrimaryKey().Identity()
			.WithColumn("name").AsString(120).NotNullable()
			.WithColumn("created_at").AsDateTimeOffset().NotNullable();
	}

	/// <inheritdoc />
	public override void Down()
	{
		if (!Schema.Table("migration_test_items").Exists())
		{
			return;
		}

		_ = Delete.Table("migration_test_items");
	}
}
