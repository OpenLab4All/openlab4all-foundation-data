using System;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using OpenLab4All.Foundation.Core;
using OpenLab4All.Foundation.Data.Abstractions;
using OpenLab4All.Foundation.Data.Commands;
using OpenLab4All.Foundation.Data.Conversion;
using OpenLab4All.Foundation.Data.Mapping;

namespace OpenLab4All.Foundation.Data.Execution
{
  /// <summary>Provides ADO.NET command execution for an adapter that creates connections and parameters.</summary>
  /// <remarks>Supply a fresh closed connection for each operation. The executor opens and disposes it, detaches parameters and retains provider exceptions in failed results.</remarks>
  public abstract class DbDataAccess : IDataReaderAccess
  {
    /// <summary>Creates a configured connection for use by the executor.</summary>
    /// <returns>A new, closed connection owned by the executor.</returns>
    protected abstract DbConnection CreateConnection();
    /// <inheritdoc />
    public abstract DbParameter CreateParameter();

    /// <summary>Gets the shared transaction, or null when the executor owns each connection.</summary>
    private protected virtual DbTransaction? Transaction => null;

    /// <inheritdoc />
    public Result TestConnection()
    {
      try
      {
        var connection = CreateConnection();
        using var owned = Transaction == null ? connection : null;
        owned?.Open();
        return connection.State == ConnectionState.Open
          ? Result.Ok() : Result.Fail("The connection is not open.");
      }
      catch (Exception ex)
      {
        return Result.Fail("The connection could not be tested.", ex);
      }
    }

    /// <inheritdoc />
    public async Task<Result> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
      cancellationToken.ThrowIfCancellationRequested();
      try
      {
        var connection = CreateConnection();
        await using var owned = Transaction == null ? connection : null;
        if (owned != null)
          await owned.OpenAsync(cancellationToken).ConfigureAwait(false);
        return connection.State == ConnectionState.Open
          ? Result.Ok() : Result.Fail("The connection is not open.");
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
        throw;
      }
      catch (Exception ex)
      {
        return Result.Fail("The connection could not be tested.", ex);
      }
    }

    /// <inheritdoc />
    public Result<DataSet> ExecuteDataSet(DataCommand command)
      => ExecuteReader(command, DataSetLoader.Load);

    /// <inheritdoc />
    public Task<Result<DataSet>> ExecuteDataSetAsync(DataCommand command, CancellationToken cancellationToken = default)
      => ExecuteReaderAsync(command, DataSetLoader.LoadAsync, cancellationToken);

    /// <inheritdoc />
    public Result<int> ExecuteNonQuery(DataCommand command)
      => Run(command, db => db.ExecuteNonQuery());

    /// <inheritdoc />
    public Task<Result<int>> ExecuteNonQueryAsync(DataCommand command, CancellationToken cancellationToken = default)
      => RunAsync(command, (db, token) => db.ExecuteNonQueryAsync(token), cancellationToken);

    /// <inheritdoc />
    public Result<T> ExecuteScalar<T>(DataCommand command)
      => Run(command, db => ScalarConverter.ConvertRequired<T>(db.ExecuteScalar()));

    /// <inheritdoc />
    public Task<Result<T>> ExecuteScalarAsync<T>(DataCommand command, CancellationToken cancellationToken = default)
      => RunAsync(command, async (db, token) =>
        ScalarConverter.ConvertRequired<T>(await db.ExecuteScalarAsync(token).ConfigureAwait(false)), cancellationToken);

    /// <inheritdoc />
    public Result<ScalarValue<T>> ExecuteScalarOptional<T>(DataCommand command)
      => Run(command, db => ScalarConverter.ConvertOptional<T>(db.ExecuteScalar()));

    /// <inheritdoc />
    public Task<Result<ScalarValue<T>>> ExecuteScalarOptionalAsync<T>(DataCommand command,
      CancellationToken cancellationToken = default)
      => RunAsync(command, async (db, token) =>
        ScalarConverter.ConvertOptional<T>(await db.ExecuteScalarAsync(token).ConfigureAwait(false)), cancellationToken);

    /// <inheritdoc />
    public Result<T> ExecuteReader<T>(DataCommand command, Func<DbDataReader, T> transform)
    {
      if (transform == null)
        throw new ArgumentNullException(nameof(transform), "A transform function is required.");
      return Run(command, db =>
      {
        using var reader = db.ExecuteReader();
        return transform(reader);
      });
    }

    /// <inheritdoc />
    public Task<Result<T>> ExecuteReaderAsync<T>(DataCommand command,
      Func<DbDataReader, CancellationToken, Task<T>> transform, CancellationToken cancellationToken = default)
    {
      if (transform == null)
        throw new ArgumentNullException(nameof(transform), "A transform function is required.");
      return RunAsync(command, async (db, token) =>
      {
        await using var reader = await db.ExecuteReaderAsync(token).ConfigureAwait(false);
        return await transform(reader, token).ConfigureAwait(false);
      }, cancellationToken);
    }

    private Result<T> Run<T>(DataCommand command, Func<DbCommand, T> execute)
    {
      if (command == null)
        throw new ArgumentNullException(nameof(command), "A data command is required.");
      try
      {
        var connection = CreateConnection();
        using var owned = Transaction == null ? connection : null;
        using var db = connection.CreateCommand();
        try
        {
          Configure(db, command);
          owned?.Open();
          return Result<T>.Ok(execute(db));
        }
        finally
        {
          db.Parameters.Clear();
        }
      }
      catch (Exception ex)
      {
        return Result<T>.Fail("The database command failed.", ex);
      }
    }

    private async Task<Result<T>> RunAsync<T>(DataCommand command,
      Func<DbCommand, CancellationToken, Task<T>> execute, CancellationToken token)
    {
      if (command == null)
        throw new ArgumentNullException(nameof(command), "A data command is required.");
      token.ThrowIfCancellationRequested();
      try
      {
        var connection = CreateConnection();
        await using var owned = Transaction == null ? connection : null;
        await using var db = connection.CreateCommand();
        try
        {
          Configure(db, command);
          if (owned != null)
            await owned.OpenAsync(token).ConfigureAwait(false);
          token.ThrowIfCancellationRequested();
          return Result<T>.Ok(await execute(db, token).ConfigureAwait(false));
        }
        finally
        {
          db.Parameters.Clear();
        }
      }
      catch (OperationCanceledException) when (token.IsCancellationRequested)
      {
        throw;
      }
      catch (Exception ex)
      {
        return Result<T>.Fail("The database command failed.", ex);
      }
    }

    private void Configure(DbCommand db, DataCommand command)
    {
      if (Transaction != null)
        db.Transaction = Transaction;
      db.CommandText = command.CommandText;
      db.CommandType = command.CommandType;
      if (command.CommandTimeoutSeconds.HasValue)
        db.CommandTimeout = command.CommandTimeoutSeconds.Value;
      foreach (var parameter in command.Parameters)
        db.Parameters.Add(parameter);
    }
  }
}
