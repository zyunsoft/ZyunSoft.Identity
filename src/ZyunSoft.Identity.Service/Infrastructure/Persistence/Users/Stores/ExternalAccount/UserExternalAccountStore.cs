using Dapper;

using Npgsql;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Users.Stores.ExternalAccount;

/// <summary>
/// Store для синхронізації зовнішніх акаунтів користувача.
/// </summary>
internal static class UserExternalAccountStore
{
	private const string DeleteMissingSql = """
		DELETE FROM user_external_accounts
		WHERE user_id = @UserId;
		""";

	private const string InsertMissingSql = """
		INSERT INTO user_external_accounts (
			user_id,
			provider,
			provider_id
		)
		SELECT
			@UserId,
			src.provider,
			src.provider_id
		FROM UNNEST(@Providers, @ProviderIds) AS src(provider, provider_id)
		ON CONFLICT (user_id, provider, provider_id) DO NOTHING;
		""";

	internal static async Task SyncAsync(
		long userId,
		IReadOnlyCollection<UserExternalAccountModel> accounts,
		NpgsqlConnection connection,
		NpgsqlTransaction transaction,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(accounts);

		UserExternalAccountModel[] currentExternalAccounts = [.. accounts.Select(account => account with { UserId = userId })];

		_ = await connection.ExecuteAsync(
			new CommandDefinition(
				DeleteMissingSql,
				new { UserId = userId },
				transaction,
				cancellationToken: cancellationToken));

		if (currentExternalAccounts.Length > 0)
		{
			_ = await connection.ExecuteAsync(
				new CommandDefinition(
					InsertMissingSql,
					new
					{
						UserId = userId,
						Providers = currentExternalAccounts.Select(account => account.Provider).ToArray(),
						ProviderIds = currentExternalAccounts.Select(account => account.ProviderId).ToArray()
					},
					transaction,
					cancellationToken: cancellationToken));
		}
	}
}
