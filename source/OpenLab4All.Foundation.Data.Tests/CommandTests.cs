using System.Data;
using System.Data.Common;
using OpenLab4All.Foundation.Core;
using OpenLab4All.Foundation.Data.Commands;
using OpenLab4All.Foundation.Data.Extensions;

namespace OpenLab4All.Foundation.Data.Tests;

public class CommandTests
{
  [Fact]
  public void Command_ValidatesInputBeforeOpeningAConnection()
  {
    var provider = new InMemoryProvider();
    Assert.Throws<ArgumentException>("commandText", () => DataCommand.Text(" "));
    Assert.Throws<ArgumentException>("commandText", () => DataCommand.Procedure(null!));
    Assert.Throws<ArgumentOutOfRangeException>("commandTimeoutSeconds", () =>
      DataCommand.Text("command", commandTimeoutSeconds: -1));
    Assert.Throws<ArgumentException>("parameters", () => DataCommand.Text("command", new DbParameter[] { null! }));
    Assert.Throws<ArgumentException>("name", () => provider.CreateParameter(" ", DbType.String));
    Assert.Throws<ArgumentOutOfRangeException>("direction", () =>
      provider.CreateParameter(null, DbType.Int32, 1, (ParameterDirection)0));
    Assert.Throws<ArgumentNullException>("access", () => DbParameterExtensions.CreateParameter(null!, "x", DbType.String));
    Assert.Throws<ArgumentNullException>("command", () => provider.ExecuteNonQuery(null!));
    Assert.Throws<ArgumentNullException>("transform", () => provider.ExecuteReader<int>(DataCommand.Text("x"), null!));
    Assert.Empty(provider.Connections);
  }

  [Fact]
  public void Procedure_KeepsParameterOrderMetadataAndOutputValues()
  {
    var provider = new InMemoryProvider();
    var amount = provider.CreateParameter("amount", DbType.Decimal, 12.34m, ParameterDirection.InputOutput,
      precision: 14, scale: 2);
    var output = provider.CreateParameter("answer", DbType.String, direction: ParameterDirection.Output, size: 60);
    var code = provider.CreateParameter("code", DbType.Int32, direction: ParameterDirection.ReturnValue);
    var list = new List<DbParameter> { amount, output, code };
    var command = DataCommand.Procedure("process", list, 0);
    list.Clear();
    Assert.Equal(3, provider.ParameterCount);
    Assert.Equal(DBNull.Value, output.Value);
    Assert.Equal(ParameterDirection.ReturnValue, code.Direction);
    provider.NonQuery = db =>
    {
      Assert.Equal(ConnectionState.Open, db.Connection!.State);
      Assert.Equal(CommandType.StoredProcedure, db.CommandType);
      Assert.Equal("process", db.CommandText);
      Assert.Equal(0, db.CommandTimeout);
      Assert.Same(amount, db.Parameters[0]);
      Assert.Equal("amount", db.Parameters[0].ParameterName);
      Assert.Equal(DbType.Decimal, db.Parameters[0].DbType);
      Assert.Equal(14, db.Parameters[0].Precision);
      Assert.Equal(2, db.Parameters[0].Scale);
      Assert.Equal(12.34m, db.Parameters[0].Value);
      Assert.Equal(60, db.Parameters[1].Size);
      db.Parameters[0].Value = 13.45m;
      db.Parameters[1].Value = "done";
      db.Parameters[2].Value = 7;
      return 1;
    };

    var result = provider.ExecuteNonQuery(command);
    Assert.True(result.Success, result.Error?.ToString());
    Assert.Equal(13.45m, amount.Value);
    Assert.Equal("done", output.Value);
    Assert.Equal(7, code.Value);
    Assert.Empty(Assert.Single(provider.Commands).Parameters);
    Assert.True(Assert.Single(provider.Connections).IsDisposed);
  }

  [Theory]
  [InlineData(-1)]
  [InlineData(0)]
  [InlineData(4)]
  public async Task Text_PreservesPositionalParametersAndProviderRowCounts(int count)
  {
    var provider = new InMemoryProvider();
    var parameters = new[]
    {
      provider.CreateParameter(null, DbType.Int32, 4),
      provider.CreateParameter("", DbType.Int32, 9)
    };
    var command = DataCommand.Text("operation(?, ?)", parameters);
    provider.NonQuery = db =>
    {
      Assert.Equal(CommandType.Text, db.CommandType);
      Assert.Equal(71, db.CommandTimeout);
      Assert.Equal("operation(?, ?)", db.CommandText);
      Assert.Equal("", db.Parameters[0].ParameterName);
      Assert.Equal(4, db.Parameters[0].Value);
      Assert.Equal(9, db.Parameters[1].Value);
      return count;
    };

    var sync = provider.ExecuteNonQuery(command);
    var asyncResult = await provider.ExecuteNonQueryAsync(command);
    foreach (var result in new[] { sync, asyncResult })
    {
      Assert.True(result.Success, result.Error?.ToString());
      Assert.Equal(count, result.Data);
      Assert.Equal(eResultSeverity.Info, result.Severity);
    }
    Assert.All(provider.Commands, db => Assert.True(db.IsDisposed));
    Assert.All(provider.Connections, connection => Assert.True(connection.IsDisposed));
  }

  [Fact]
  public async Task Connection_ReportsOriginalErrorsAndAlwaysReleasesOwnedConnections()
  {
    var provider = new InMemoryProvider();
    Assert.True(provider.TestConnection().Success);
    Assert.True((await provider.TestConnectionAsync()).Success);
    var error = new TimeoutException();
    provider.OpenError = error;
    Assert.Same(error, provider.TestConnection().Error);
    Assert.Same(error, (await provider.TestConnectionAsync()).Error);
    Assert.Same(error, (await provider.ExecuteNonQueryAsync(DataCommand.Text("save"))).Error);
    Assert.All(provider.Connections, connection => Assert.True(connection.IsDisposed));
  }

  [Fact]
  public async Task WriteFailure_NeverRetriesOrExposesExceptionTextInTheMessage()
  {
    int attempts = 0;
    var timeout = new TimeoutException("private-value");
    var provider = new InMemoryProvider { NonQuery = _ => { attempts++; throw timeout; } };
    var result = await provider.ExecuteNonQueryAsync(DataCommand.Text("save", commandTimeoutSeconds: 13));
    Assert.False(result.Success);
    Assert.Equal(eResultSeverity.Error, result.Severity);
    Assert.DoesNotContain("private-value", result.Message);
    Assert.Same(timeout, result.Error);
    Assert.Equal(1, attempts);
    Assert.Equal(13, Assert.Single(provider.Commands).CommandTimeout);
    Assert.True(Assert.Single(provider.Connections).IsDisposed);
  }

  [Fact]
  public async Task Cancellation_BeforeOpening_DoesNotAllocateAnyResources()
  {
    using var source = new CancellationTokenSource();
    source.Cancel();
    var provider = new InMemoryProvider();
    var command = DataCommand.Text("query");
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => provider.TestConnectionAsync(source.Token));
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => provider.ExecuteNonQueryAsync(command, source.Token));
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => provider.ExecuteScalarAsync<int>(command, source.Token));
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => provider.ExecuteDataSetAsync(command, source.Token));
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => provider.ExecuteDataSetAsync(command, _ => 1, source.Token));
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => provider.BeginTransactionAsync(source.Token));
    Assert.Empty(provider.Connections);
  }

  [Fact]
  public async Task Cancellation_DuringExecution_UsesTheCallerTokenAndDisposesResources()
  {
    using var source = new CancellationTokenSource();
    var provider = new InMemoryProvider
    {
      OnExecute = token =>
      {
        Assert.Equal(source.Token, token);
        source.Cancel();
        token.ThrowIfCancellationRequested();
      }
    };
    var task = provider.ExecuteNonQueryAsync(DataCommand.Text("save"), source.Token);
    var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    Assert.True(task.IsCanceled);
    Assert.Equal(source.Token, error.CancellationToken);
    Assert.True(Assert.Single(provider.Connections).IsDisposed);
    Assert.True(Assert.Single(provider.Commands).IsDisposed);
  }

  [Fact]
  public async Task Cancellation_WithoutCallerRequest_IsAnOperationFailure()
  {
    var error = new OperationCanceledException();
    var provider = new InMemoryProvider { NonQuery = _ => throw error };
    var result = await provider.ExecuteNonQueryAsync(DataCommand.Text("save"));
    Assert.False(result.Success);
    Assert.Same(error, result.Error);
  }

  [Fact]
  public async Task ProviderCancellationWithoutARequestedToken_FailsWithoutMaskingTheCause()
  {
    var error = new OperationCanceledException();
    var provider = new InMemoryProvider { OnOpen = _ => throw error };
    Assert.Same(error, (await provider.TestConnectionAsync()).Error);
    Assert.Same(error, (await provider.BeginTransactionAsync()).Error);
    Assert.All(provider.Connections, connection => Assert.True(connection.IsDisposed));
  }
}
