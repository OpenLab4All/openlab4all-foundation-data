using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using OpenLab4All.Foundation.Core;
using OpenLab4All.Foundation.Data.Abstractions;

namespace OpenLab4All.Foundation.Data.Execution
{
  internal sealed class DataTransaction : DbDataAccess, IDataTransaction
  {
    private readonly DbDataAccess _owner;
    private readonly DbConnection _connection;
    private readonly DbTransaction _transaction;
    private const int Pending = 0;
    private const int CompletionRequested = 1;
    private const int Disposed = 2;
    private int _state;

    internal DataTransaction(DbDataAccess owner, DbConnection connection, DbTransaction transaction)
    {
      _owner = owner;
      _connection = connection;
      _transaction = transaction;
    }

    private protected override DbTransaction Transaction => _transaction;

    public override DbParameter CreateParameter() => _owner.CreateParameter();

    protected override DbConnection CreateConnection()
    {
      if (Volatile.Read(ref _state) != Pending)
        throw new InvalidOperationException("The transaction is no longer active.");
      return _connection;
    }

    public Result Commit() => Complete(true);
    public Result Rollback() => Complete(false);

    public Task<Result> CommitAsync(CancellationToken cancellationToken = default)
      => CompleteAsync(true, cancellationToken);

    public Task<Result> RollbackAsync(CancellationToken cancellationToken = default)
      => CompleteAsync(false, cancellationToken);

    private void RequestCompletion()
    {
      if (Interlocked.CompareExchange(ref _state, CompletionRequested, Pending) != Pending)
        throw new InvalidOperationException("The transaction is no longer active.");
    }

    private Result Complete(bool commit)
    {
      try
      {
        RequestCompletion();
        if (commit)
          _transaction.Commit();
        else
          _transaction.Rollback();
        return Result.Ok();
      }
      catch (Exception ex)
      {
        return CompletionError(commit, ex);
      }
    }

    private async Task<Result> CompleteAsync(bool commit, CancellationToken token)
    {
      token.ThrowIfCancellationRequested();
      try
      {
        RequestCompletion();
        if (commit)
          await _transaction.CommitAsync(token).ConfigureAwait(false);
        else
          await _transaction.RollbackAsync(token).ConfigureAwait(false);
        return Result.Ok();
      }
      catch (OperationCanceledException) when (token.IsCancellationRequested)
      {
        throw;
      }
      catch (Exception ex)
      {
        return CompletionError(commit, ex);
      }
    }

    private static Result CompletionError(bool commit, Exception ex)
      => Result.Fail(commit ? "The commit could not be confirmed." : "The rollback could not be confirmed.", ex);

    public void Dispose()
    {
      var previous = Interlocked.Exchange(ref _state, Disposed);
      if (previous == Disposed)
        return;
      using (_connection)
      using (_transaction)
      {
        if (previous == Pending)
          _transaction.Rollback();
      }
    }

    public async ValueTask DisposeAsync()
    {
      var previous = Interlocked.Exchange(ref _state, Disposed);
      if (previous == Disposed)
        return;
      await using (_connection.ConfigureAwait(false))
      await using (_transaction.ConfigureAwait(false))
      {
        if (previous == Pending)
          await _transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
      }
    }
  }
}
