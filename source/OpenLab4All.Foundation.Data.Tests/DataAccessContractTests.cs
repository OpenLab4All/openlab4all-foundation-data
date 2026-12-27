using System.Data;
using System.Data.Common;
using System.Reflection;
using OpenLab4All.Foundation.Core;
using OpenLab4All.Foundation.Data.Abstractions;
using OpenLab4All.Foundation.Data.Commands;
using OpenLab4All.Foundation.Data.Conversion;
using OpenLab4All.Foundation.Data.Extensions;
using OpenLab4All.Foundation.Data.Mapping;

namespace OpenLab4All.Foundation.Data.Tests;

public class DataAccessContractTests
{
  private static readonly DataCommand Command = DataCommand.Text("items");

  [Theory]
  [InlineData(nameof(IDataAccess.ExecuteDataSet), typeof(Result<DataSet>))]
  [InlineData(nameof(IDataAccess.ExecuteNonQuery), typeof(Result<int>))]
  [InlineData(nameof(IDataAccess.ExecuteScalar), typeof(Result<int>))]
  [InlineData(nameof(IDataAccess.ExecuteScalarOptional), typeof(Result<ScalarValue<int>>))]
  [InlineData(nameof(IDataAccess.TestConnection), typeof(Result))]
  public void SyncAndAsyncOperations_ReturnMatchingCoreResults(string name, Type expected)
  {
    var sync = GetMethod(name);
    var asyncMethod = GetMethod(name + "Async");
    Assert.Equal(expected, sync.ReturnType);
    Assert.Equal(typeof(Task<>).MakeGenericType(expected), asyncMethod.ReturnType);
    var parameters = sync.GetParameters();
    if (name == nameof(IDataAccess.TestConnection))
      Assert.Empty(parameters);
    else
      Assert.Equal(typeof(DataCommand), Assert.Single(parameters).ParameterType);
    var asyncParameters = asyncMethod.GetParameters();
    Assert.Equal(parameters.Select(p => p.ParameterType), asyncParameters.SkipLast(1).Select(p => p.ParameterType));
    Assert.Equal(typeof(CancellationToken), asyncParameters[^1].ParameterType);
    Assert.True(asyncParameters[^1].IsOptional);

    static MethodInfo GetMethod(string methodName)
    {
      var method = typeof(IDataAccess).GetMethod(methodName)!;
      return method.IsGenericMethodDefinition ? method.MakeGenericMethod(typeof(int)) : method;
    }
  }

  [Fact]
  public void BaseContract_DoesNotRequireReaderOrTransactions()
  {
    Assert.False(typeof(IDataReaderAccess).IsAssignableFrom(typeof(IDataAccess)));
    Assert.False(typeof(ITransactionalDataAccess).IsAssignableFrom(typeof(IDataAccess)));
    Assert.Equal(typeof(DbParameter), typeof(IDataAccess).GetMethod(nameof(IDataAccess.CreateParameter))!.ReturnType);
    Assert.DoesNotContain(typeof(IDataAccess).Assembly.GetReferencedAssemblies(),
      reference => reference.Name is not null && reference.Name != "netstandard" &&
        reference.Name != "OpenLab4All.Foundation.Core" && !reference.Name.StartsWith("System."));
  }

  [Fact]
  public async Task Warning_PreservesSeverityAndMessageWhenMapping()
  {
    using var ds = new DataSet();
    var table = ds.Tables.Add("Items");
    table.Columns.Add("Id", typeof(int));
    table.Rows.Add(42);
    var access = CreateAccess(Result<DataSet>.Warning(ds, "Partial results"));

    var result = await access.ExecuteDataSetAsync(Command, data => DataSetMapper.MapSingle(data, row => row.Field<int>("Id")));
    Assert.True(result.Success);
    Assert.Equal(eResultSeverity.Warning, result.Severity);
    Assert.Equal("Partial results", result.Message);
    Assert.Equal(42, result.Data);
    Assert.Equal(eResultSeverity.Warning, access.ExecuteDataSet(Command, data => data.Tables.Count).Severity);
  }

  [Theory]
  [InlineData(eResultSeverity.Error)]
  [InlineData(eResultSeverity.Critical)]
  public async Task Failure_PreservesTheOriginalErrorAndSkipsTheMapper(eResultSeverity severity)
  {
    var error = new InvalidOperationException();
    var access = CreateAccess(Result<DataSet>.Fail("Query failed.", severity, error));
    bool called = false;
    int Map(DataSet _) { called = true; return 1; }

    var sync = access.ExecuteDataSet(Command, Map);
    var asyncResult = await access.ExecuteDataSetAsync(Command, Map);
    Assert.False(called);
    foreach (var result in new[] { sync, asyncResult })
    {
      Assert.False(result.Success);
      Assert.Equal(severity, result.Severity);
      Assert.Equal("Query failed.", result.Message);
      Assert.Same(error, result.Error);
    }
  }

  [Fact]
  public async Task MappingErrors_PreserveTheExceptionAndCancellation()
  {
    using var ds = new DataSet();
    var access = CreateAccess(Result<DataSet>.Ok(ds));
    var error = new DataException();
    var result = access.ExecuteDataSet<int>(Command, _ => throw error);
    Assert.False(result.Success);
    Assert.Same(error, result.Error);
    Assert.Throws<ArgumentNullException>(() => access.ExecuteDataSet<int>(Command, null!));
    Assert.Throws<ArgumentNullException>(() => access.ExecuteDataSet(null!, _ => 0));
    Assert.Throws<ArgumentNullException>(() => DataAccessExtensions.ExecuteDataSet(null!, Command, _ => 0));
    Assert.False(CreateAccess(Result<DataSet>.Ok(null!)).ExecuteDataSet(Command, _ => 0).Success);
    using var source = new CancellationTokenSource();
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
      access.ExecuteDataSetAsync<int>(Command, _ =>
      {
        source.Cancel();
        throw new OperationCanceledException(source.Token);
      }, source.Token));
  }

  private sealed class Product(DataRow row)
  {
    public int Id { get; } = row.Field<int>("Id");
  }

  [Fact]
  public async Task ProcedureExtensions_KeepWarningAndSuccessfulData()
  {
    using var ds = new DataSet();
    var table = ds.Tables.Add("Products");
    table.Columns.Add("Id", typeof(int));
    table.Rows.Add(0);
    var access = CreateAccess(Result<DataSet>.Warning(ds, "Partial results"));

    var mapped = await access.ExecuteProcedureAsync("ReadProducts", data => data.Tables.Count);
    var list = await access.ExecuteProcedureListAsync<Product>("ReadProducts");

    foreach (var result in new IResult[] { mapped, list })
    {
      Assert.True(result.Success);
      Assert.Equal(eResultSeverity.Warning, result.Severity);
      Assert.Equal("Partial results", result.Message);
      Assert.Null(result.Error);
    }
    Assert.Equal(1, mapped.Data);
    Assert.Equal(0, Assert.Single(list.Data!).Id);
  }

  [Theory]
  [InlineData(eResultSeverity.Error)]
  [InlineData(eResultSeverity.Critical)]
  public async Task ProcedureExtensions_ForwardFailureWithoutCallingTheMapper(eResultSeverity severity)
  {
    var error = new TimeoutException();
    var access = CreateAccess(Result<DataSet>.Fail("Procedure failed.", severity, error));
    bool called = false;

    var mapped = await access.ExecuteProcedureAsync("ReadProducts", _ => called = true);
    var list = await access.ExecuteProcedureListAsync<Product>("ReadProducts");

    Assert.False(called);
    Assert.Null(list.Data);
    foreach (var result in new IResult[] { mapped, list })
    {
      Assert.False(result.Success);
      Assert.Equal(severity, result.Severity);
      Assert.Equal("Procedure failed.", result.Message);
      Assert.Same(error, result.Error);
    }
  }

  [Fact]
  public async Task ProcedureExtensions_RejectMissingDataSetBeforeMapping()
  {
    var access = CreateAccess(Result<DataSet>.Ok(null!));

    var mapped = await access.ExecuteProcedureAsync("ReadProducts", _ => 1);
    var list = await access.ExecuteProcedureListAsync<Product>("ReadProducts");

    Assert.False(mapped.Success);
    Assert.Equal("The provider returned no data set.", mapped.Message);
    Assert.False(list.Success);
    Assert.Equal(mapped.Message, list.Message);
  }

  [Fact]
  public void ConnectionString_DiagnosticsOmitSecretsAndUnknownSettings()
  {
    IConnectionString settings = new TestSettings();
    Assert.Equal("Memory", settings.ProviderName);
    Assert.Contains("private-value", settings.Build());
    var safe = settings.GetKeyValues();
    Assert.Equal("Pooling", Assert.Single(safe).Key, ignoreCase: true);
    var redacted = new DbConnectionStringBuilder { ConnectionString = settings.BuildRedacted() };
    Assert.True(redacted.ContainsKey("Pooling"));
    Assert.DoesNotContain("private-value", settings.BuildRedacted());
    Assert.Contains("private-value", settings.Build());
  }

  private sealed class TestSettings : ConnectionStringBase
  {
    public override string ProviderName => "Memory";
    protected override DbConnectionStringBuilder Builder { get; } = new()
    {
      ["Pooling"] = true,
      ["Password"] = "private-value",
      ["User ID"] = "private-value",
      ["CustomProviderKey"] = "private-value"
    };
  }

  private static IDataAccess CreateAccess(Result<DataSet> response)
  {
    var access = DispatchProxy.Create<IDataAccess, QueryProxy>();
    ((QueryProxy)access).Response = response;
    return access;
  }

  public class QueryProxy : DispatchProxy
  {
    public Result<DataSet> Response { get; set; } = null!;

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
      => targetMethod?.Name switch
      {
        nameof(IDataAccess.ExecuteDataSet) => Response,
        nameof(IDataAccess.ExecuteDataSetAsync) => Task.FromResult(Response),
        _ => throw new NotSupportedException()
      };
  }
}
