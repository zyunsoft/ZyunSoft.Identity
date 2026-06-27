using Dapper;

using Npgsql;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects.Stores.Translation;

/// <summary>
/// Store для синхронізації перекладів проєкта.
/// </summary>
internal static class ProjectTranslationStore
{
	private const string DeleteMissingSql = """
		DELETE FROM project_translations
		WHERE project_id = @ProjectId
			AND NOT (language = ANY(@Languages));
		""";

	private const string UpsertSql = """
		INSERT INTO project_translations (
			project_id,
			language,
			name,
			description
		)
		SELECT
			@ProjectId,
			translation.language,
			translation.name,
			translation.description
		FROM UNNEST(@Languages, @Names, @Descriptions) AS translation(language, name, description)
		ON CONFLICT (project_id, language) DO UPDATE SET
			name = EXCLUDED.name,
			description = EXCLUDED.description;
		""";

	internal static async Task SyncAsync(
		long projectId,
		IReadOnlyCollection<ProjectTranslationModel> translations,
		NpgsqlConnection connection,
		NpgsqlTransaction transaction,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(translations);

		ProjectTranslationModel[] currentTranslations = [.. translations];
		short[] languages = [.. currentTranslations.Select(translation => (short)translation.Language)];
		string[] names = [.. currentTranslations.Select(translation => translation.Name)];
		string[] descriptions = [.. currentTranslations.Select(translation => translation.Description)];

		_ = await connection.ExecuteAsync(
			new CommandDefinition(
				DeleteMissingSql,
				new { ProjectId = projectId, Languages = languages },
				transaction,
				cancellationToken: cancellationToken));

		if (currentTranslations.Length == 0)
		{
			return;
		}

		_ = await connection.ExecuteAsync(
			new CommandDefinition(
				UpsertSql,
				new
				{
					ProjectId = projectId,
					Languages = languages,
					Names = names,
					Descriptions = descriptions
				},
				transaction,
				cancellationToken: cancellationToken));
	}
}
