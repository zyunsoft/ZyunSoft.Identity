using FluentMigrator;

namespace ZyunSoft.Identity.Migrator.Migrations;

/// <summary>
/// Додає пов'язану тестову таблицю для перевірки FK та індексів.
/// </summary>
[Migration(202605270002)]
public sealed class CreateMigrationTestItemEvents : Migration
{
	/// <inheritdoc />
	public override void Up()
	{
		if (Schema.Table("migration_test_item_events").Exists())
		{
			return;
		}

		_ = Create.Table("migration_test_item_events")
			.WithColumn("id").AsInt64().PrimaryKey().Identity()
			.WithColumn("test_item_id").AsInt64().NotNullable()
			.WithColumn("message").AsString(250).NotNullable()
			.WithColumn("created_at").AsDateTimeOffset().NotNullable();

		_ = Create.ForeignKey("fk_migration_test_item_events_items")
			.FromTable("migration_test_item_events").ForeignColumn("test_item_id")
			.ToTable("migration_test_items").PrimaryColumn("id")
			.OnDelete(System.Data.Rule.Cascade);

		_ = Create.Index("ix_migration_test_item_events_test_item_id")
			.OnTable("migration_test_item_events")
			.OnColumn("test_item_id");
	}

	/// <inheritdoc />
	public override void Down()
	{
		if (!Schema.Table("migration_test_item_events").Exists())
		{
			return;
		}

		_ = Delete.Table("migration_test_item_events");
	}
}
