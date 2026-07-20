using Microsoft.Extensions.Logging;

using Npgsql;

namespace ZyunSoft.Identity.Service.Platform.Database.PostgreSql;

/// <summary>Виконує операції в одній PostgreSQL-транзакції.</summary>
public sealed class PostgreSqlTransaction(
	NpgsqlDataSource dataSource,
	ILogger<PostgreSqlTransaction> logger)
{
	private static readonly AsyncLocal<TransactionState?> CurrentState = new();
	private static readonly Action<ILogger, Exception?> PostCommitActionFailed = LoggerMessage.Define(
		LogLevel.Warning,
		new EventId(1, nameof(PostCommitActionFailed)),
		"Не вдалося виконати дію після успішного commit PostgreSQL-транзакції.");

	/// <summary>Поточне з'єднання транзакції або null поза транзакцією.</summary>
	public NpgsqlConnection? Connection => CurrentState.Value?.Connection;

	/// <summary>Поточна транзакція або null поза транзакцією.</summary>
	public NpgsqlTransaction? Transaction => CurrentState.Value?.Transaction;

	/// <summary>Виконує операцію та фіксує всі її зміни як одну транзакцію.</summary>
	/// <param name="operation">Операція, що виконується в транзакції.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Результат операції.</returns>
	public async Task<TResult> ExecuteAsync<TResult>(
		Func<CancellationToken, Task<TResult>> operation,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(operation);
		if (CurrentState.Value is not null)
		{
			return await operation(cancellationToken);
		}

		await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
		await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
		TransactionState state = new(connection, transaction);
		CurrentState.Value = state;
		TResult result;
		try
		{
			result = await operation(cancellationToken);
			await transaction.CommitAsync(cancellationToken);
		}
		catch
		{
			await transaction.RollbackAsync(CancellationToken.None);
			throw;
		}
		finally
		{
			CurrentState.Value = null;
		}

		foreach (Func<Task> action in state.PostCommitActions)
		{
			try
			{
				await action();
			}
			catch (Exception exception)
			{
				PostCommitActionFailed(logger, exception);
			}
		}

		return result;
	}

	/// <summary>Додає дію, яка виконається лише після успішного commit.</summary>
	/// <param name="action">Дія після фіксації транзакції.</param>
	public void RegisterPostCommit(Func<Task> action)
	{
		ArgumentNullException.ThrowIfNull(action);
		TransactionState state = CurrentState.Value
			?? throw new InvalidOperationException("Дію після commit можна реєструвати лише в PostgreSQL-транзакції.");
		state.PostCommitActions.Add(action);
	}

	private sealed class TransactionState(NpgsqlConnection connection, NpgsqlTransaction transaction)
	{
		internal NpgsqlConnection Connection { get; } = connection;
		internal NpgsqlTransaction Transaction { get; } = transaction;
		internal List<Func<Task>> PostCommitActions { get; } = [];
	}
}
