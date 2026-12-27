# Integrating OpenLab4All.Foundation.Data 2.x

**English** · [Español](USAGE.es.md) · [Installation and quick start](README.md)

Data targets .NET Standard 2.1. The examples use a .NET 10 project with nullable analysis enabled. Put these imports at the top of the file and the methods inside a service class. The application supplies a configured provider, commands and the cancellation token.

```csharp
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using OpenLab4All.Foundation.Core;
using OpenLab4All.Foundation.Data.Abstractions;
using OpenLab4All.Foundation.Data.Commands;
using OpenLab4All.Foundation.Data.Conversion;
using OpenLab4All.Foundation.Data.Execution;
using OpenLab4All.Foundation.Data.Extensions;
using OpenLab4All.Foundation.Data.Mapping;
```

## Choose the provider contract

Inject `IDataAccess` for connection checks, scalar values, writes and queries that return tables. Ask for `IDataReaderAccess` when the service consumes a live reader, or `ITransactionalDataAccess` when several commands must share a local transaction. A provider can implement the interfaces directly.

For an adapter, derive from `DbDataAccess` to reuse command execution and reader management. Choose `TransactionalDbDataAccess` if the driver also supports local transactions. The example below is a separate class. Pass it a matching ADO.NET factory and settings object. Each call must create a fresh, closed connection or a new parameter.

```csharp
sealed class InventoryAccess : TransactionalDbDataAccess
{
  private readonly DbProviderFactory _factory;
  private readonly IConnectionString _settings;

  public InventoryAccess(DbProviderFactory factory, IConnectionString settings)
  {
    _factory = factory;
    _settings = settings;
  }

  protected override DbConnection CreateConnection()
  {
    var connection = _factory.CreateConnection()
      ?? throw new NotSupportedException("This factory cannot create a connection.");
    try
    {
      connection.ConnectionString = _settings.Build();
      return connection;
    }
    catch
    {
      connection.Dispose();
      throw;
    }
  }

  public override DbParameter CreateParameter()
    => _factory.CreateParameter()
      ?? throw new NotSupportedException("This factory cannot create a parameter.");
}
```

Use `IConnectionString.Build()` only to configure the connection. Keep credentials and connection strings out of messages and logs. For diagnostics, `ConnectionStringBase` provides `BuildRedacted()` and `GetKeyValues()` using a fixed list of explicitly set options. An independent implementation must also exclude secrets. Treat provider exceptions as potentially sensitive.

## Bind parameters and read a scalar

This query assumes an integer quantity and a provider that accepts named placeholders. Adapt the SQL and binding syntax to the driver. For positional binding, omit the name by passing `null` to `CreateParameter` and supply parameters in placeholder order.

```csharp
static async Task ShowStockAsync(IDataAccess db, int id, CancellationToken token)
{
  var parameter = db.CreateParameter("@id", DbType.Int32, id);
  var query = DataCommand.Text(
    "SELECT Quantity FROM Stock WHERE ProductId = @id",
    new[] { parameter }, commandTimeoutSeconds: 30);

  var result = await db.ExecuteScalarOptionalAsync<int>(query, token);
  if (!result.Success)
  {
    Console.Error.WriteLine(result.Message);
    return;
  }
  if (result.Severity == eResultSeverity.Warning)
    Console.WriteLine(result.Message);

  var cell = result.Data;
  Console.WriteLine(cell.State switch
  {
    ScalarState.NoRow => "Product not found.",
    ScalarState.DbNull => "Quantity not recorded.",
    _ => $"Quantity = {cell.Value}"
  });
}
```

| Successful optional result | Meaning |
|---|---|
| `ScalarState.NoRow` | The provider returned a null reference. |
| `ScalarState.DbNull` | The first cell contained `DBNull.Value`. |
| `ScalarState.Value` | Read `Value`. Zero and false are valid. |

Accessing `Value` without `HasValue` throws. Use `ExecuteScalarAsync<T>` when a value is required. The shared executor treats both absence states as failures even for nullable targets. `ScalarConverter` uses invariant culture for conversions. A conversion error becomes a failed execution result. Calling the converter directly lets the exception propagate.

### Command and parameter ownership

- Use `DataCommand.Text` for SQL and `DataCommand.Procedure` for a procedure name if the driver supports it. Bind user input as parameter values. The adapter receives the command text unchanged.
- Create parameters with the executing provider. The extension maps a null input to `DBNull.Value`. Set direction, size, precision and scale as required by the database contract. The default direction is `Input`.
- A command copies the sequence and keeps the native parameter objects. Read output and return values after the operation finishes. Use fresh parameters for concurrent calls.
- A null command timeout keeps the driver's default. Zero is passed through and negative values are rejected. A connection timeout is a separate setting.

## Call a stored procedure

Import `OpenLab4All.Foundation.Data.Extensions`. Both extensions work on `IDataAccess` and on an active `IDataTransaction`. They use `CommandType.StoredProcedure`, so the provider must support it. Use the procedure name expected by the provider and pass values through parameters.

### Read a typed list

Use `ExecuteProcedureListAsync<T>` when each row in the first table represents one item. These examples expect an integer `Id` and a nullable string `Name`. The public `Item(DataRow)` constructor decides how to read each column.

```csharp
sealed record Item(int Id, string? Name)
{
  public Item(DataRow row)
    : this(row.Field<int>("Id"), row.Field<string?>("Name")) { }
}

static Task<Result<List<Item>>> ReadItemsAsync(IDataAccess db, CancellationToken token)
  => db.ExecuteProcedureListAsync<Item>("inventory.ReadItems", cancellationToken: token);

static Task<Result<List<Item>>> ReadByCategoryAsync(
  IDataAccess db, int categoryId, CancellationToken token)
  => db.ExecuteProcedureListAsync<Item>("inventory.ReadByCategory",
    [db.CreateParameter("@categoryId", DbType.Int32, categoryId)],
    commandTimeoutSeconds: 30, cancellationToken: token);
```

The list preserves row order and duplicates. An empty first table gives a successful empty list even if another table contains rows. A missing first table, a missing constructor when mapping a row or an incompatible column value gives a failed result. Check `Success` before using the list.

### Apply a custom mapping

Use `ExecuteProcedureAsync` to select a different table, combine tables or apply a rule to several rows. Here the procedure returns batches in order. The last row must contain a summary, and zero inserted rows is valid.

```csharp
static Task<Result<(int Batch, int Inserted)>> ReadSummaryAsync(
  IDataAccess db, int importId, CancellationToken token)
  => db.ExecuteProcedureAsync("inventory.ReadImportSummary", ReadLastBatch,
    [db.CreateParameter("@importId", DbType.Int32, importId)],
    cancellationToken: token);

static (int Batch, int Inserted) ReadLastBatch(DataSet data)
{
  if (data.Tables.Count == 0 || data.Tables[0].Rows.Count == 0)
    throw new DataException("Expected a batch summary.");

  var row = data.Tables[0].Rows[^1];
  return (row.Field<int>("Batch"), row.Field<int>("Inserted"));
}
```

A provider failure skips the mapping function and keeps the original severity, message and exception. A successful mapping preserves any warning. If the function throws a mapping exception, the result fails and `Error` holds that exception. The extension does not repeat the call. A mapping failure can occur after the procedure has written data.

Both extensions load the entire `DataSet` before mapping. For large results, consider a reader. For a procedure that only reports an affected row count, pass `DataCommand.Procedure(...)` to `ExecuteNonQueryAsync`.

## Map tables and rows

The following query must return a first table with an integer `ProductId` column. The extension invokes the mapper only after a successful load. It keeps the severity and message on success, forwards the original failure and wraps mapping exceptions in a failed result.

```csharp
static Task<Result<List<int>>> ReadProductIdsAsync(
  IDataAccess db, DataCommand query, CancellationToken token)
{
  return db.ExecuteDataSetAsync(query,
    data => DataSetMapper.MapList(data, row => row.Field<int>("ProductId")),
    token);
}
```

Select a table by zero-based index (default 0), by name or by passing a `DataTable`. An exact name takes precedence. Use the index for ambiguous names. A missing table is an error even when empty rows are allowed. Supply a delegate such as `row => row.Field<int>("ProductId")` or give the model a public constructor that accepts a `DataRow`.

| Mapper | Empty table | One row | Multiple rows |
|---|---|---|---|
| `MapSingle<T>` | Throws | Value | Throws |
| `MapFirst<T>` | Throws | Value | First |
| `MapOptional<T>` | `default(T)` | Value | Throws |
| `MapFirstOrDefault<T>` | `default(T)` | Value | First |
| `TryMapSingle<T>` | false | true and value | Throws |
| `MapList<T>` | Empty list | One item | All in order |

Use `TryMapSingle` to distinguish no row from a valid default value. Direct mapper calls propagate schema, cardinality and conversion errors.

`DataSetLoader.LoadAsync` starts before the first row of the current result. It keeps tables with columns even when they have no rows, skips results without columns and names the tables `Table`, `Table1`, `Table2`, and so on. The caller owns the reader when using the loader directly.

## Process a reader

Use a callback for large results. This example reads the first result and expects a non-null decimal `Amount` column. For additional results, advance once with `NextResultAsync` after each result. Finish reading before returning. The shared executor disposes the reader when the callback ends.

```csharp
static Task<Result<decimal>> SumAmountsAsync(
  IDataReaderAccess db, DataCommand query, CancellationToken token)
{
  return db.ExecuteReaderAsync(query, async (reader, ct) =>
  {
    int column = reader.GetOrdinal("Amount");
    decimal total = 0m;
    while (await reader.ReadAsync(ct))
      total += reader.GetDecimal(column);
    return total;
  }, token);
}
```

## Write and commit

`ExecuteNonQueryAsync` keeps the row count reported by the provider. Zero can be a successful outcome and −1 can mean the count is unavailable. The following business rule requires exactly one affected row per command. Use it only with commands that report reliable counts.

```csharp
static async Task<Result> SavePairAsync(ITransactionalDataAccess db,
  DataCommand first, DataCommand second, CancellationToken token)
{
  var started = await db.BeginTransactionAsync(token);
  if (!started.Success)
    return started.WithoutData();

  await using var transaction = started.Data
    ?? throw new InvalidOperationException("The provider returned no transaction.");
  if (started.Severity == eResultSeverity.Warning)
    Console.WriteLine(started.Message);

  foreach (var command in new[] { first, second })
  {
    var write = await transaction.ExecuteNonQueryAsync(command, token);
    if (!write.Success)
      return write.WithoutData();
    if (write.Severity == eResultSeverity.Warning)
      Console.WriteLine(write.Message);
    if (write.Data != 1)
      return Result.Fail("Expected exactly one affected row.");
  }

  return await transaction.CommitAsync(token);
}
```

Check the returned commit result before reporting success. Use the transaction instance for every related command and run them sequentially. The default isolation level is `IsolationLevel.Unspecified`. Explicitly call `RollbackAsync` when its outcome matters. The shared implementation rolls back a pending transaction on disposal. A rollback or disposal failure can throw.

Once the provider receives a completion request, the shared implementation rejects further commands and completion attempts. A timeout or cancellation during commit can leave the database outcome uncertain. Reconcile the operation before attempting another write.

## Handle results and cancellation

- Check `Success` before using `Data`. `Info` (1) and `Warning` (2) mean success. Surface the warning message. `Error` (3) and `Critical` (4) mean failure. Keep the original severity, message and exception when translating a result.
- Invalid command arguments can throw before execution. The shared executor returns a failure with the original exception for a provider error or timeout. A successful result can contain an empty table or a zero count.
- Pass the caller's token through each asynchronous operation. Let requested cancellation propagate as `OperationCanceledException`. Cancellation is separate from result severity. Driver support determines when a running command can stop.

## Moving from Data 1.x

For text queries, pair `DataCommand.Text` with `ExecuteDataSet` or `ExecuteDataSetAsync`. For stored procedures, choose `ExecuteProcedureListAsync<T>` or `ExecuteProcedureAsync` based on the mapping. To get the original `DataSet` or run synchronously, use `DataCommand.Procedure` with `ExecuteDataSetAsync` or `ExecuteDataSet`. Use `MapFirst` or `MapFirstOrDefault` where the first row previously won. Review scalar calls that used a default value for missing data. The provider adapter must implement the 2.x contracts.

## Find this guide from another project

Run `dotnet nuget locals global-packages --list`. In that directory, open `openlab4all.foundation.data/<version>/USAGE.md` for the installed version. Both README and USAGE language pairs are in the package root. IntelliSense reads the XML beside the DLL in `lib/netstandard2.1/`. The consuming project controls whether the separate XML file is copied to its output.

For a coding agent, add this instruction to the consuming project's `AGENTS.md`.

> Before using OpenLab4All.Foundation.Data, read USAGE.md from the installed package. Follow its rules for parameter ownership, scalar states, row counts, transaction completion and cancellation.
