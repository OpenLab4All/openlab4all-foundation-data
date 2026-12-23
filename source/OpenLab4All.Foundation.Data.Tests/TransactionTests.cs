using System.Data;
using OpenLab4All.Foundation.Data.Commands;
using OpenLab4All.Foundation.Data.Extensions;

namespace OpenLab4All.Foundation.Data.Tests;

public class TransactionTests
{
  private static readonly DataCommand Command = DataCommand.Text("change");

  [Fact]
  public async Task MultipleCommands_ShareOneConnectionAndTransactionUntilExplicitCommit()
  {
    var provider = new InMemoryProvider { Scalar = 37 };
    var started = await provider.BeginTransactionAsync(IsolationLevel.Serializable);
    Assert.True(started.Success);
    Assert.NotNull(started.Data);
    var connection = Assert.Single(provider.Connections);
    var native = connection.Current!;
    Assert.Equal(IsolationLevel.Serializable, native.IsolationLevel);

    await using (var transaction = started.Data)
    {
      var input = transaction.CreateParameter("id", DbType.Int32, 7);
      Assert.True(transaction.TestConnection().Success);
      Assert.True((await transaction.TestConnectionAsync()).Success);
      Assert.True(transaction.ExecuteNonQuery(DataCommand.Text("change", new[] { input })).Success);
      var value = await transaction.ExecuteScalarAsync<int>(Command);
      Assert.True(value.Success);
      Assert.Equal(37, value.Data);
      Assert.Equal(1, connection.Opens);
      Assert.Equal(2, provider.Commands.Count);
      Assert.All(provider.Commands, command =>
      {
        Assert.Same(connection, command.Connection);
        Assert.Same(native, command.Transaction);
        Assert.True(command.IsDisposed);
      });
      Assert.False(connection.IsDisposed);
      Assert.True((await transaction.CommitAsync()).Success);
      Assert.False(transaction.Commit().Success);
      Assert.False((await transaction.RollbackAsync()).Success);
      Assert.False(transaction.ExecuteNonQuery(Command).Success);
    }

    Assert.Single(provider.Connections);
    Assert.Equal(1, native.Commits);
    Assert.Equal(0, native.Rollbacks);
    Assert.True(native.IsDisposed);
    Assert.True(connection.IsDisposed);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void ExplicitCompletion_IsNeverRepeatedOnDisposal(bool commit)
  {
    var provider = new InMemoryProvider();
    var started = provider.BeginTransaction();
    Assert.True(started.Success);
    var transaction = started.Data!;
    var connection = Assert.Single(provider.Connections);
    var native = connection.Current!;
    Assert.Equal(IsolationLevel.Unspecified, native.IsolationLevel);
    Assert.True((commit ? transaction.Commit() : transaction.Rollback()).Success);
    transaction.Dispose();
    transaction.Dispose();

    Assert.Equal(commit ? 1 : 0, native.Commits);
    Assert.Equal(commit ? 0 : 1, native.Rollbacks);
    Assert.True(connection.IsDisposed);
    Assert.True(native.IsDisposed);
    Assert.False(transaction.TestConnection().Success);
  }

  [Fact]
  public async Task FailedCommand_PendingTransactionRollsBackOnDispose()
  {
    var provider = new InMemoryProvider { NonQuery = _ => throw new DataException() };
    var started = await provider.BeginTransactionAsync();
    Assert.True(started.Success);
    var transaction = started.Data!;
    var connection = Assert.Single(provider.Connections);
    var result = await transaction.ExecuteNonQueryAsync(Command);
    Assert.False(result.Success);
    Assert.IsType<DataException>(result.Error);
    await transaction.DisposeAsync();
    await transaction.DisposeAsync();

    Assert.Equal(1, connection.Current!.Rollbacks);
    Assert.Equal(0, connection.Current.Commits);
    Assert.True(connection.Current.IsDisposed);
    Assert.True(connection.IsDisposed);
  }

  [Fact]
  public async Task ExplicitRollback_EndsTheTransaction()
  {
    var provider = new InMemoryProvider();
    var started = await provider.BeginTransactionAsync();
    Assert.True(started.Success);
    await using var transaction = started.Data!;
    Assert.True((await transaction.RollbackAsync()).Success);
    Assert.False((await transaction.ExecuteNonQueryAsync(Command)).Success);
    Assert.Equal(1, provider.Connections.Single().Current!.Rollbacks);
    Assert.Empty(provider.Commands);
  }

  [Fact]
  public async Task BeginFailure_ReleasesConnectionsAndKeepsOriginalException()
  {
    var error = new NotSupportedException();
    var provider = new InMemoryProvider { BeginError = error };
    var sync = provider.BeginTransaction();
    var asyncResult = await provider.BeginTransactionAsync();
    Assert.False(sync.Success);
    Assert.False(asyncResult.Success);
    Assert.Same(error, sync.Error);
    Assert.Same(error, asyncResult.Error);
    Assert.All(provider.Connections, connection => Assert.True(connection.IsDisposed));
  }

  [Fact]
  public async Task CancellationWhileOpening_ReleasesConnectionsAndCancelsTasks()
  {
    foreach (var testConnection in new[] { true, false })
    {
      using var source = new CancellationTokenSource();
      var provider = new InMemoryProvider
      {
        OnOpen = token =>
        {
          source.Cancel();
          token.ThrowIfCancellationRequested();
        }
      };
      Task operation = testConnection
        ? provider.TestConnectionAsync(source.Token)
        : provider.BeginTransactionAsync(source.Token);
      await Assert.ThrowsAnyAsync<OperationCanceledException>(() => operation);
      Assert.True(Assert.Single(provider.Connections).IsDisposed);
    }
  }

  [Fact]
  public async Task PreCanceledCommit_DoesNotPreventRollbackOnDisposal()
  {
    using var source = new CancellationTokenSource();
    var provider = new InMemoryProvider();
    var started = provider.BeginTransaction();
    Assert.True(started.Success);
    var transaction = started.Data!;
    source.Cancel();
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => transaction.CommitAsync(source.Token));
    transaction.Dispose();
    var native = provider.Connections.Single().Current!;
    Assert.Equal(0, native.Commits);
    Assert.Equal(1, native.Rollbacks);
  }

  [Fact]
  public async Task UnconfirmedCommit_IsNotRetried()
  {
    var provider = new InMemoryProvider();
    var started = await provider.BeginTransactionAsync();
    Assert.True(started.Success);
    var transaction = started.Data!;
    var connection = Assert.Single(provider.Connections);
    var native = connection.Current!;
    native.CommitError = new TimeoutException();
    var result = await transaction.CommitAsync();
    Assert.False(result.Success);
    Assert.Same(native.CommitError, result.Error);
    Assert.False(transaction.ExecuteNonQuery(Command).Success);
    Assert.False(transaction.Commit().Success);
    await transaction.DisposeAsync();
    Assert.Equal(1, native.Commits);
    Assert.True(connection.IsDisposed);
  }

  [Fact]
  public async Task RollbackFailureDuringDisposal_StillReleasesResources()
  {
    var provider = new InMemoryProvider();
    var started = await provider.BeginTransactionAsync();
    Assert.True(started.Success);
    var connection = Assert.Single(provider.Connections);
    var native = connection.Current!;
    native.RollbackError = new InvalidOperationException();
    await Assert.ThrowsAsync<InvalidOperationException>(() => started.Data!.DisposeAsync().AsTask());
    Assert.True(native.IsDisposed);
    Assert.True(connection.IsDisposed);
  }

  [Fact]
  public async Task CanceledDuringCommit_CannotExecuteOrConfirmAgain()
  {
    using var source = new CancellationTokenSource();
    var provider = new InMemoryProvider();
    var started = await provider.BeginTransactionAsync();
    Assert.True(started.Success);
    await using var transaction = started.Data!;
    var native = provider.Connections.Single().Current!;
    native.OnCommit = token =>
    {
      source.Cancel();
      token.ThrowIfCancellationRequested();
    };
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => transaction.CommitAsync(source.Token));
    Assert.False(transaction.Commit().Success);
    Assert.False(transaction.ExecuteNonQuery(Command).Success);
    Assert.Empty(provider.Commands);
  }

  [Fact]
  public async Task ExplicitRollbackError_IsNotRetriedDuringDisposal()
  {
    var provider = new InMemoryProvider();
    var started = provider.BeginTransaction();
    Assert.True(started.Success);
    var transaction = started.Data!;
    var native = provider.Connections.Single().Current!;
    native.RollbackError = new TimeoutException();
    var result = await transaction.RollbackAsync();
    Assert.False(result.Success);
    Assert.Same(native.RollbackError, result.Error);
    transaction.Dispose();
    Assert.Equal(1, native.Rollbacks);
    Assert.True(native.IsDisposed);
  }
}
