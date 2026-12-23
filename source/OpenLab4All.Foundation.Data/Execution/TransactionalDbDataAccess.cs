using System;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using OpenLab4All.Foundation.Core;
using OpenLab4All.Foundation.Data.Abstractions;

namespace OpenLab4All.Foundation.Data.Execution
{
  /// <summary>Adds local transaction support to the shared ADO.NET executor.</summary>
  /// <remarks>The returned transaction owns its connection. Execute all related commands through that instance.</remarks>
  public abstract class TransactionalDbDataAccess : DbDataAccess, ITransactionalDataAccess
  {
    /// <inheritdoc />
    public Result<IDataTransaction> BeginTransaction(IsolationLevel isolationLevel = IsolationLevel.Unspecified)
    {
      try
      {
        var connection = CreateConnection();
        try
        {
          connection.Open();
          var transaction = connection.BeginTransaction(isolationLevel);
          return Result<IDataTransaction>.Ok(new DataTransaction(this, connection, transaction));
        }
        catch
        {
          connection.Dispose();
          throw;
        }
      }
      catch (Exception ex)
      {
        return Result<IDataTransaction>.Fail("The transaction could not be started.", ex);
      }
    }

    /// <inheritdoc />
    public Task<Result<IDataTransaction>> BeginTransactionAsync(CancellationToken cancellationToken = default)
      => BeginTransactionAsync(IsolationLevel.Unspecified, cancellationToken);

    /// <inheritdoc />
    public async Task<Result<IDataTransaction>> BeginTransactionAsync(
      IsolationLevel isolationLevel, CancellationToken cancellationToken = default)
    {
      cancellationToken.ThrowIfCancellationRequested();
      try
      {
        var connection = CreateConnection();
        try
        {
          await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
          cancellationToken.ThrowIfCancellationRequested();
          var transaction = await connection.BeginTransactionAsync(isolationLevel, cancellationToken).ConfigureAwait(false);
          return Result<IDataTransaction>.Ok(new DataTransaction(this, connection, transaction));
        }
        catch
        {
          await connection.DisposeAsync().ConfigureAwait(false);
          throw;
        }
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
        throw;
      }
      catch (Exception ex)
      {
        return Result<IDataTransaction>.Fail("The transaction could not be started.", ex);
      }
    }
  }
}
