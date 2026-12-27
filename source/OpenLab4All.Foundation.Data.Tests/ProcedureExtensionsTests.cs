using System.Data;
using OpenLab4All.Foundation.Core;
using OpenLab4All.Foundation.Data.Abstractions;
using OpenLab4All.Foundation.Data.Commands;
using OpenLab4All.Foundation.Data.Extensions;
using OpenLab4All.Foundation.Data.Mapping;

namespace OpenLab4All.Foundation.Data.Tests;

public class ProcedureExtensionsTests
{
  private const string Procedure = "inventory.ReadItems";

  private sealed record Item(int Id, string? Name)
  {
    public Item(DataRow row) : this(row.Field<int>("Id"), row.Field<string?>("Name")) { }
  }

  private static DataTable CreateItems()
  {
    var table = new DataTable();
    table.Columns.Add("Id", typeof(int));
    table.Columns.Add("Name", typeof(string));
    return table;
  }

  [Fact]
  public async Task List_MatchesExistingMappingOfFirstTableInOrder()
  {
    using var first = CreateItems();
    first.Rows.Add(4, "Four");
    first.Rows.Add(0, DBNull.Value);
    first.Rows.Add(4, "Four");
    first.Rows.Add(2, "");
    using var second = CreateItems();
    second.Rows.Add(99, "Other");
    var provider = new InMemoryProvider { Reader = () => new DataTableReader([first, second]) };
    IDataAccess access = provider;

    var expected = await access.ExecuteDataSetAsync(DataCommand.Procedure(Procedure),
      ds => DataSetMapper.MapList<Item>(ds));
    Result<List<Item>> result = await access.ExecuteProcedureListAsync<Item>(Procedure);

    Assert.True(expected.Success);
    Assert.True(result.Success, result.Error?.ToString());
    Assert.Equal(expected.Data, result.Data);
    Assert.Equal(new[] { new Item(4, "Four"), new Item(0, null), new Item(4, "Four"), new Item(2, "") },
      result.Data);
    Assert.Equal(2, provider.Commands.Count);
    Assert.All(provider.Commands, command =>
    {
      Assert.Equal(CommandType.StoredProcedure, command.CommandType);
      Assert.Equal(Procedure, command.CommandText);
    });
  }

  [Fact]
  public async Task List_EmptyFirstTableDoesNotFallThroughToSecondTable()
  {
    using var first = CreateItems();
    using var second = CreateItems();
    second.Rows.Add(2, "Other");
    var provider = new InMemoryProvider { Reader = () => new DataTableReader([first, second]) };

    var list = await provider.ExecuteProcedureListAsync<Item>(Procedure, parameters: []);
    var count = await provider.ExecuteProcedureAsync(Procedure, ds => ds.Tables[1].Rows.Count, null);

    Assert.True(list.Success);
    Assert.Empty(list.Data!);
    Assert.True(count.Success);
    Assert.Equal(1, count.Data);
  }

  [Fact]
  public async Task List_NoTableIsAMappingFailure()
  {
    using var noColumns = new DataTable();
    var provider = new InMemoryProvider { Reader = noColumns.CreateDataReader };

    var result = await provider.ExecuteProcedureListAsync<Item>(Procedure, null);

    Assert.False(result.Success);
    Assert.Null(result.Data);
    Assert.IsType<IndexOutOfRangeException>(result.Error);
  }

  [Fact]
  public async Task List_ReportsMissingConstructorAndInvalidColumnValue()
  {
    using var table = CreateItems();
    table.Rows.Add(DBNull.Value, "Invalid");
    var provider = new InMemoryProvider { Reader = table.CreateDataReader };

    var missing = await provider.ExecuteProcedureListAsync<object>(Procedure);
    var invalid = await provider.ExecuteProcedureListAsync<Item>(Procedure);

    Assert.False(missing.Success);
    Assert.IsType<MissingMethodException>(missing.Error);
    Assert.False(invalid.Success);
    Assert.IsType<InvalidCastException>(invalid.Error);
    Assert.Null(invalid.Data);
  }

  [Fact]
  public async Task Procedure_MethodGroupCanSelectLastRowAndReturnZero()
  {
    using var table = new DataTable();
    table.Columns.Add("Batch", typeof(int));
    table.Columns.Add("Inserted", typeof(int));
    table.Rows.Add(1, 7);
    table.Rows.Add(2, 0);
    var provider = new InMemoryProvider { Reader = table.CreateDataReader };
    var input = provider.CreateParameter("batch", DbType.Int32, 2);

    static (int Batch, int Inserted) ReadLast(DataSet ds)
    {
      var row = ds.Tables[0].Rows[^1];
      return (row.Field<int>("Batch"), row.Field<int>("Inserted"));
    }

    var result = await provider.ExecuteProcedureAsync(Procedure, ReadLast, [input]);
    var expected = await provider.ExecuteDataSetAsync(DataCommand.Procedure(Procedure, [input]), ReadLast);

    Assert.True(result.Success);
    Assert.True(expected.Success);
    Assert.Equal(expected.Data, result.Data);
    Assert.Equal(2, result.Data.Batch);
    Assert.Equal(0, result.Data.Inserted);
  }

  [Theory]
  [InlineData(null, 71)]
  [InlineData(0, 0)]
  [InlineData(45, 45)]
  public async Task List_PreservesTimeoutAndNativeParameterIdentity(int? timeout, int expected)
  {
    using var table = CreateItems();
    table.Rows.Add(1, "One");
    var provider = new InMemoryProvider { Reader = table.CreateDataReader };
    var input = provider.CreateParameter(null, DbType.Int32, 0);
    var amount = provider.CreateParameter("amount", DbType.Decimal, 1.25m,
      ParameterDirection.InputOutput, precision: 12, scale: 2);
    var output = provider.CreateParameter("label", DbType.String, direction: ParameterDirection.Output, size: 20);
    var status = provider.CreateParameter("code", DbType.Int32, direction: ParameterDirection.ReturnValue);
    provider.OnExecute = _ =>
    {
      var command = Assert.Single(provider.Commands);
      Assert.Equal(CommandType.StoredProcedure, command.CommandType);
      Assert.Equal(Procedure, command.CommandText);
      Assert.Equal(expected, command.CommandTimeout);
      Assert.Equal(4, command.Parameters.Count);
      Assert.Same(input, command.Parameters[0]);
      Assert.Same(amount, command.Parameters[1]);
      Assert.Same(output, command.Parameters[2]);
      Assert.Same(status, command.Parameters[3]);
      Assert.Equal(0, input.Value);
      Assert.Equal(ParameterDirection.InputOutput, amount.Direction);
      Assert.Equal(12, amount.Precision);
      Assert.Equal(2, amount.Scale);
      Assert.Equal(ParameterDirection.Output, output.Direction);
      Assert.Equal(20, output.Size);
      Assert.Equal(ParameterDirection.ReturnValue, status.Direction);
      command.Parameters[1].Value = 2.50m;
      command.Parameters[2].Value = "done";
      command.Parameters[3].Value = 9;
    };

    var result = await provider.ExecuteProcedureListAsync<Item>(Procedure,
      [input, amount, output, status], commandTimeoutSeconds: timeout);

    Assert.True(result.Success, result.Error?.ToString());
    Assert.Equal(new Item(1, "One"), Assert.Single(result.Data!));
    Assert.Equal(2.50m, amount.Value);
    Assert.Equal("done", output.Value);
    Assert.Equal(9, status.Value);
    Assert.Empty(Assert.Single(provider.Commands).Parameters);
    Assert.True(Assert.Single(provider.Connections).IsDisposed);
  }

  [Fact]
  public async Task Procedure_InvalidArgumentsDoNotOpenAConnection()
  {
    var provider = new InMemoryProvider();

    await Assert.ThrowsAsync<ArgumentNullException>("access", () =>
      DataAccessExtensions.ExecuteProcedureListAsync<Item>(null!, Procedure));
    await Assert.ThrowsAsync<ArgumentNullException>("transform", () =>
      provider.ExecuteProcedureAsync<int>(Procedure, null!));
    await Assert.ThrowsAsync<ArgumentException>(() =>
      provider.ExecuteProcedureAsync(" ", ds => ds.Tables.Count));
    await Assert.ThrowsAsync<ArgumentException>("parameters", () =>
      provider.ExecuteProcedureListAsync<Item>(Procedure, [null!]));
    await Assert.ThrowsAsync<ArgumentOutOfRangeException>("commandTimeoutSeconds", () =>
      provider.ExecuteProcedureListAsync<Item>(Procedure, commandTimeoutSeconds: -1));

    Assert.Empty(provider.Connections);
  }

  [Fact]
  public async Task Procedure_TransformErrorKeepsExceptionAndDoesNotRetry()
  {
    using var table = CreateItems();
    using var reader = table.CreateDataReader();
    var provider = new InMemoryProvider { Reader = () => reader };
    var error = new DataException("Internal details");

    var result = await provider.ExecuteProcedureAsync<int>(Procedure, _ => throw error);

    Assert.False(result.Success);
    Assert.Equal(eResultSeverity.Error, result.Severity);
    Assert.Equal("The data set could not be mapped.", result.Message);
    Assert.Same(error, result.Error);
    Assert.Single(provider.Commands);
    Assert.True(reader.IsClosed);
    Assert.True(Assert.Single(provider.Connections).IsDisposed);
  }

  [Fact]
  public async Task List_PreCanceledCallDoesNotOpenAConnection()
  {
    var provider = new InMemoryProvider();
    var token = new CancellationToken(canceled: true);

    var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
      provider.ExecuteProcedureListAsync<Item>(Procedure, cancellationToken: token));

    Assert.Equal(token, error.CancellationToken);
    Assert.Empty(provider.Connections);
  }

  [Fact]
  public async Task List_CancellationDuringExecutionDetachesParametersAndReleasesConnection()
  {
    using var cts = new CancellationTokenSource();
    var provider = new InMemoryProvider();
    var input = provider.CreateParameter("id", DbType.Int32, 7);
    provider.OnExecute = token =>
    {
      cts.Cancel();
      token.ThrowIfCancellationRequested();
    };

    var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
      provider.ExecuteProcedureListAsync<Item>(Procedure, [input], cancellationToken: cts.Token));

    Assert.Equal(cts.Token, error.CancellationToken);
    var command = Assert.Single(provider.Commands);
    Assert.True(command.IsDisposed);
    Assert.Empty(command.Parameters);
    Assert.True(Assert.Single(provider.Connections).IsDisposed);
  }

  [Fact]
  public async Task Procedure_LateCancellationDoesNotHideTimeoutOrRetry()
  {
    using var cts = new CancellationTokenSource();
    var provider = new InMemoryProvider();
    var timeout = new TimeoutException();
    provider.OnExecute = _ =>
    {
      cts.Cancel();
      throw timeout;
    };
    bool called = false;

    var result = await provider.ExecuteProcedureAsync(Procedure, _ => called = true,
      cancellationToken: cts.Token);

    Assert.False(called);
    Assert.False(result.Success);
    Assert.Same(timeout, result.Error);
    Assert.Single(provider.Commands);
  }

  [Fact]
  public async Task BothExtensions_ShareTheExistingTransactionUntilExplicitRollback()
  {
    using var table = CreateItems();
    table.Rows.Add(7, "Seven");
    var provider = new InMemoryProvider { Reader = table.CreateDataReader };
    var started = await provider.BeginTransactionAsync();
    Assert.True(started.Success);
    Assert.NotNull(started.Data);
    var connection = Assert.Single(provider.Connections);
    var native = connection.Current!;

    await using (var transaction = started.Data)
    {
      var list = await transaction.ExecuteProcedureListAsync<Item>(Procedure);
      var count = await transaction.ExecuteProcedureAsync(Procedure, ds => ds.Tables[0].Rows.Count,
        parameters: [], commandTimeoutSeconds: 30);

      Assert.True(list.Success);
      Assert.True(count.Success);
      Assert.Equal(7, Assert.Single(list.Data!).Id);
      Assert.Equal(1, count.Data);
      Assert.Equal(2, provider.Commands.Count);
      Assert.Equal(30, provider.Commands[1].CommandTimeout);
      Assert.All(provider.Commands, command =>
      {
        Assert.Same(connection, command.Connection);
        Assert.Same(native, command.Transaction);
        Assert.True(command.IsDisposed);
      });
      Assert.Equal(1, connection.Opens);
      Assert.False(connection.IsDisposed);
      Assert.Equal(0, native.Commits);
      Assert.Equal(0, native.Rollbacks);
      Assert.True((await transaction.RollbackAsync()).Success);
    }

    Assert.Single(provider.Connections);
    Assert.Equal(1, native.Rollbacks);
    Assert.True(connection.IsDisposed);
  }
}
