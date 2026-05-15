using Npgsql;

namespace ZyunSoft.Identity.Service.Infrastructure.Data.Shared;

/// <summary>
/// Фабрика з'єднань PostgreSQL.
/// </summary>
internal sealed class DatabaseConnectionFactory(NpgsqlDataSource dataSource)
{
	/// <inheritdoc />
	public NpgsqlConnection CreateConnection()
	{
		return dataSource.CreateConnection();
	}
}
