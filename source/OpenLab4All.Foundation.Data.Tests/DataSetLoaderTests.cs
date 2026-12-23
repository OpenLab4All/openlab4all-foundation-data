using System.Collections;
using System.Data;
using System.Data.Common;
using OpenLab4All.Foundation.Data.Commands;
using OpenLab4All.Foundation.Data.Extensions;
using OpenLab4All.Foundation.Data.Mapping;

namespace OpenLab4All.Foundation.Data.Tests;

public class DataSetLoaderTests
{
  private static readonly DataCommand Command = DataCommand.Text("read");

  private static DataSet CreateResults(int count)
  {
    var ds = new DataSet();
    for (int i = 0; i < count; i++)
    {
      var table = ds.Tables.Add();
      table.Columns.Add("Id", typeof(int)).AllowDBNull = false;
      table.Columns.Add("Name", typeof(string)).MaxLength = 42;
      if (i == 1)
        continue;

      table.Rows.Add(i, DBNull.Value);
      table.Rows.Add(i + 10, "item");
    }
    return ds;
  }

  [Theory]
  [InlineData(1)]
  [InlineData(2)]
  [InlineData(3)]
  [InlineData(4)]
  [InlineData(9)]
  public async Task MultipleResults_KeepOrderTypesRowsAndEmptyTables(int count)
  {
    using var input = CreateResults(count);
    var provider = new InMemoryProvider { Reader = () => input.CreateDataReader() };
    var sync = provider.ExecuteDataSet(Command);
    var asyncResult = await provider.ExecuteDataSetAsync(Command);
    foreach (var result in new[] { sync, asyncResult })
    {
      Assert.True(result.Success, result.Error?.ToString());
      using var output = result.Data;
      Assert.NotNull(output);
      Assert.Equal(count, output.Tables.Count);
      for (int i = 0; i < count; i++)
      {
        var table = output.Tables[i];
        Assert.Equal(i == 0 ? "Table" : $"Table{i}", table.TableName);
        Assert.Equal(typeof(int), table.Columns["Id"]!.DataType);
        Assert.Equal(typeof(string), table.Columns["Name"]!.DataType);
        Assert.False(table.Columns["Id"]!.AllowDBNull);
        Assert.True(table.Columns["Name"]!.AllowDBNull);
        Assert.Equal(42, table.Columns["Name"]!.MaxLength);
        Assert.Equal(input.Tables[i].Rows.Count, table.Rows.Count);
        if (i == 1)
          continue;

        Assert.Equal(i, table.Rows[0]["Id"]);
        Assert.Equal(DBNull.Value, table.Rows[0]["Name"]);
        Assert.Equal(i + 10, table.Rows[1]["Id"]);
        Assert.Equal("item", table.Rows[1]["Name"]);
        Assert.Equal(DataRowState.Unchanged, table.Rows[0].RowState);
      }
    }
    Assert.All(provider.Connections, connection => Assert.True(connection.IsDisposed));
  }

  [Fact]
  public async Task NonTabularResults_AreSkippedEvenBetweenTwoTables()
  {
    using var ds = CreateResults(3);
    ds.Tables[1].Columns.Clear();
    using var sync = ds.CreateDataReader();
    using var asyncReader = ds.CreateDataReader();
    using var first = DataSetLoader.Load(sync);
    using var second = await DataSetLoader.LoadAsync(asyncReader);
    Assert.Equal(2, first.Tables.Count);
    Assert.Equal(2, second.Tables.Count);
    Assert.Equal(2, first.Tables[1].Rows[0][0]);
    Assert.Equal(2, second.Tables[1].Rows[0][0]);
    Assert.False(sync.IsClosed);
    Assert.False(asyncReader.IsClosed);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public async Task MissingOptionalSchema_DoesNotDiscardRows(bool throws)
  {
    using var reader = new TestReader("Id")
    {
      GetSchema = () => throws ? throw new NotImplementedException() : null
    };
    using var data = await DataSetLoader.LoadAsync(reader);
    Assert.Equal(0, DataSetMapper.MapSingle(data, row => row.Field<int>("Id")));
  }

  [Fact]
  public async Task RepeatedAndUnnamedColumns_GetUniqueNames()
  {
    using var reader = new TestReader("", "Id", "Id", "id", "Column1");
    using var ds = await DataSetLoader.LoadAsync(reader);
    var table = ds.Tables[0];
    Assert.Equal(new[] { "Column1", "Id", "Id1", "id2", "Column11" },
      table.Columns.Cast<DataColumn>().Select(c => c.ColumnName));
    Assert.Equal(5, table.Rows[0].ItemArray.Length);
    Assert.Equal(0, reader.SyncReads);
    Assert.Equal(2, reader.AsyncReads);
    Assert.Equal(1, reader.AsyncAdvances);
  }

  [Fact]
  public async Task CancellationDuringRead_PropagatesEvenIfTheProviderIgnoresTheToken()
  {
    using var source = new CancellationTokenSource();
    using var reader = new TestReader("Value") { OnRead = source.Cancel };
    var provider = new InMemoryProvider { Reader = () => reader };
    var task = provider.ExecuteDataSetAsync(Command, source.Token);
    var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    Assert.Equal(source.Token, error.CancellationToken);
    Assert.True(task.IsCanceled);
    Assert.True(reader.IsClosed);
    Assert.True(Assert.Single(provider.Commands).IsDisposed);
    Assert.True(Assert.Single(provider.Connections).IsDisposed);
  }

  [Fact]
  public async Task MalformedRow_FailsWithoutReusingPreviousValues()
  {
    using var reader = new TestReader("Value") { Incomplete = true };
    var provider = new InMemoryProvider { Reader = () => reader };
    var result = await provider.ExecuteDataSetAsync(Command);
    Assert.False(result.Success);
    Assert.IsType<DataException>(result.Error);
    Assert.True(reader.IsClosed);
  }

  [Fact]
  public async Task ReaderCallback_UsesLiveReaderAndDisposesItAfterwards()
  {
    using var ds = CreateResults(1);
    using var source = new CancellationTokenSource();
    var readers = new List<DbDataReader>();
    var provider = new InMemoryProvider
    {
      Reader = () =>
      {
        var reader = ds.CreateDataReader();
        readers.Add(reader);
        return reader;
      }
    };
    var sync = provider.ExecuteReader(Command, reader => reader.Read() ? reader.GetInt32(0) : -1);
    var asyncResult = await provider.ExecuteReaderAsync(Command, async (reader, token) =>
    {
      Assert.Equal(source.Token, token);
      Assert.False(reader.IsClosed);
      var total = 0;
      while (await reader.ReadAsync(token))
        total += reader.GetInt32(0);
      return total;
    }, source.Token);
    Assert.True(sync.Success);
    Assert.Equal(0, sync.Data);
    Assert.True(asyncResult.Success, asyncResult.Error?.ToString());
    Assert.Equal(10, asyncResult.Data);
    var error = new DataException();
    var failed = await provider.ExecuteReaderAsync<int>(Command, (_, _) => throw error);
    Assert.False(failed.Success);
    Assert.Same(error, failed.Error);
    Assert.All(readers, reader => Assert.True(reader.IsClosed));
    Assert.All(provider.Connections, connection => Assert.True(connection.IsDisposed));
  }

  [Fact]
  public async Task ReaderAndMapper_ValidateInputsBeforeOpening()
  {
    var provider = new InMemoryProvider();
    Assert.Throws<ArgumentNullException>("reader", () => DataSetLoader.Load(null!));
    await Assert.ThrowsAsync<ArgumentNullException>("reader", () => DataSetLoader.LoadAsync(null!));
    await Assert.ThrowsAsync<ArgumentNullException>("transform", () => provider.ExecuteReaderAsync<int>(Command, null!));
    await Assert.ThrowsAsync<ArgumentNullException>("command", () => provider.ExecuteDataSetAsync(null!));
    Assert.Empty(provider.Connections);
  }

  [Fact]
  public async Task TransformExtension_MapsMultipleTablesAfterRelease()
  {
    using var input = CreateResults(3);
    var provider = new InMemoryProvider { Reader = () => input.CreateDataReader() };
    var result = await provider.ExecuteDataSetAsync(Command, ds =>
    {
      Assert.True(Assert.Single(provider.Connections).IsDisposed);
      return DataSetMapper.MapList(ds, "Table2", row => row.Field<int>("Id"));
    });
    Assert.True(result.Success, result.Error?.ToString());
    Assert.Equal(new[] { 2, 12 }, result.Data);
  }

  private sealed class TestReader(params string[] names) : DbDataReader
  {
    private bool _closed;
    public int AsyncReads { get; private set; }
    public int SyncReads { get; private set; }
    public int AsyncAdvances { get; private set; }
    public Action? OnRead { get; init; }
    public bool Incomplete { get; init; }
    public Func<DataTable?>? GetSchema { get; init; }
    public override DataTable? GetSchemaTable() => GetSchema == null ? base.GetSchemaTable() : GetSchema();
    public override int FieldCount => names.Length;
    public override bool IsClosed => _closed;
    public override bool HasRows => true;
    public override int Depth => 0;
    public override int RecordsAffected => -1;
    public override object this[int ordinal] => GetValue(ordinal);
    public override object this[string name] => GetValue(GetOrdinal(name));
    public override string GetName(int ordinal) => names[ordinal];
    public override Type GetFieldType(int ordinal) => typeof(int);
    public override int GetOrdinal(string name) => Array.IndexOf(names, name);
    public override string GetDataTypeName(int ordinal) => "Int32";
    public override object GetValue(int ordinal) => ordinal;
    public override void Close() => _closed = true;
    public override bool NextResult() => false;
    public override bool Read() => ++SyncReads == 1;

    public override Task<bool> NextResultAsync(CancellationToken cancellationToken)
    {
      AsyncAdvances++;
      return Task.FromResult(false);
    }

    public override Task<bool> ReadAsync(CancellationToken cancellationToken)
    {
      OnRead?.Invoke();
      return Task.FromResult(++AsyncReads == 1);
    }

    public override int GetValues(object[] values)
    {
      for (int i = 0; i < FieldCount; i++)
        values[i] = i;
      return Incomplete ? FieldCount - 1 : FieldCount;
    }

    public override int GetInt32(int ordinal) => ordinal;
    public override IEnumerator GetEnumerator() => throw new NotSupportedException();
    public override bool GetBoolean(int ordinal) => throw new NotSupportedException();
    public override byte GetByte(int ordinal) => throw new NotSupportedException();
    public override long GetBytes(int ordinal, long offset, byte[]? buffer, int index, int length) => throw new NotSupportedException();
    public override char GetChar(int ordinal) => throw new NotSupportedException();
    public override long GetChars(int ordinal, long offset, char[]? buffer, int index, int length) => throw new NotSupportedException();
    public override DateTime GetDateTime(int ordinal) => throw new NotSupportedException();
    public override decimal GetDecimal(int ordinal) => throw new NotSupportedException();
    public override double GetDouble(int ordinal) => throw new NotSupportedException();
    public override float GetFloat(int ordinal) => throw new NotSupportedException();
    public override Guid GetGuid(int ordinal) => throw new NotSupportedException();
    public override short GetInt16(int ordinal) => throw new NotSupportedException();
    public override long GetInt64(int ordinal) => throw new NotSupportedException();
    public override string GetString(int ordinal) => throw new NotSupportedException();
    public override bool IsDBNull(int ordinal) => false;
  }
}
