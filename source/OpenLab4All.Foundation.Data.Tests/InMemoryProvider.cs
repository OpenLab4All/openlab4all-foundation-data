using System.Collections;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using OpenLab4All.Foundation.Data.Execution;

namespace OpenLab4All.Foundation.Data.Tests;

internal sealed class InMemoryProvider : TransactionalDbDataAccess
{
  public List<TestConnection> Connections { get; } = new();
  public List<TestCommand> Commands { get; } = new();
  public Func<DbDataReader> Reader { get; set; } = () => new DataTable().CreateDataReader();
  public object? Scalar { get; set; }
  public Func<TestCommand, int> NonQuery { get; set; } = _ => 1;
  public Exception? OpenError { get; set; }
  public Exception? BeginError { get; set; }
  public Action<CancellationToken>? OnOpen { get; set; }
  public Action<CancellationToken>? OnExecute { get; set; }
  public int ParameterCount { get; private set; }

  protected override DbConnection CreateConnection()
  {
    var connection = new TestConnection(this);
    Connections.Add(connection);
    return connection;
  }

  public override DbParameter CreateParameter()
  {
    ParameterCount++;
    return new TestParameter();
  }
}

internal sealed class TestConnection(InMemoryProvider provider) : DbConnection
{
  private ConnectionState _state;
  public int Opens { get; private set; }
  public bool IsDisposed { get; private set; }
  public TestTransaction? Current { get; private set; }
  [AllowNull] public override string ConnectionString { get; set; } = "";
  public override string Database => "Memory";
  public override string DataSource => "Memory";
  public override string ServerVersion => "1";
  public override ConnectionState State => _state;

  public override void Open()
  {
    if (provider.OpenError != null)
      throw provider.OpenError;
    Opens++;
    _state = ConnectionState.Open;
  }

  public override Task OpenAsync(CancellationToken cancellationToken)
  {
    provider.OnOpen?.Invoke(cancellationToken);
    return base.OpenAsync(cancellationToken);
  }

  public override void Close() => _state = ConnectionState.Closed;
  public override void ChangeDatabase(string databaseName) => throw new NotSupportedException();

  protected override DbCommand CreateDbCommand()
  {
    var command = new TestCommand(provider, this);
    provider.Commands.Add(command);
    return command;
  }

  protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel)
  {
    if (provider.BeginError != null)
      throw provider.BeginError;
    return Current = new TestTransaction(this, isolationLevel);
  }

  protected override void Dispose(bool disposing)
  {
    IsDisposed = true;
    Close();
    base.Dispose(disposing);
  }
}

internal sealed class TestTransaction(TestConnection connection, IsolationLevel level) : DbTransaction
{
  public override IsolationLevel IsolationLevel => level;
  protected override DbConnection DbConnection => connection;
  public int Commits { get; private set; }
  public int Rollbacks { get; private set; }
  public bool IsDisposed { get; private set; }
  public Action<CancellationToken>? OnCommit { get; set; }

  public override Task CommitAsync(CancellationToken cancellationToken = default)
  {
    OnCommit?.Invoke(cancellationToken);
    return base.CommitAsync(cancellationToken);
  }

  public Exception? CommitError { get; set; }
  public Exception? RollbackError { get; set; }

  public override void Commit()
  {
    Commits++;
    if (CommitError != null)
      throw CommitError;
  }

  public override void Rollback()
  {
    Rollbacks++;
    if (RollbackError != null)
      throw RollbackError;
  }

  protected override void Dispose(bool disposing)
  {
    IsDisposed = true;
    base.Dispose(disposing);
  }
}

internal sealed class TestCommand(InMemoryProvider provider, DbConnection connection) : DbCommand
{
  public bool IsDisposed { get; private set; }
  [AllowNull] public override string CommandText { get; set; } = "";
  public override int CommandTimeout { get; set; } = 71;
  public override CommandType CommandType { get; set; }
  public override bool DesignTimeVisible { get; set; }
  public override UpdateRowSource UpdatedRowSource { get; set; }
  protected override DbConnection? DbConnection { get; set; } = connection;
  protected override DbParameterCollection DbParameterCollection { get; } = new TestParameters();
  protected override DbTransaction? DbTransaction { get; set; }

  public override void Cancel() { }
  public override void Prepare() { }
  protected override DbParameter CreateDbParameter() => provider.CreateParameter();
  public override int ExecuteNonQuery() => provider.NonQuery(this);
  public override object? ExecuteScalar() => provider.Scalar;
  protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => provider.Reader();

  public override Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken)
  {
    provider.OnExecute?.Invoke(cancellationToken);
    return base.ExecuteNonQueryAsync(cancellationToken);
  }

  protected override Task<DbDataReader> ExecuteDbDataReaderAsync(CommandBehavior behavior, CancellationToken token)
  {
    provider.OnExecute?.Invoke(token);
    return base.ExecuteDbDataReaderAsync(behavior, token);
  }

  protected override void Dispose(bool disposing)
  {
    IsDisposed = true;
    base.Dispose(disposing);
  }
}

internal sealed class TestParameter : DbParameter
{
  public override DbType DbType { get; set; }
  public override ParameterDirection Direction { get; set; }
  public override bool IsNullable { get; set; }
  [AllowNull] public override string ParameterName { get; set; } = "";
  public override int Size { get; set; }
  public override byte Precision { get; set; }
  public override byte Scale { get; set; }
  [AllowNull] public override string SourceColumn { get; set; } = "";
  public override bool SourceColumnNullMapping { get; set; }
  public override object? Value { get; set; }
  public override void ResetDbType() => DbType = DbType.Object;
}

internal sealed class TestParameters : DbParameterCollection
{
  private readonly List<DbParameter> _items = new();
  public override int Count => _items.Count;
  public override object SyncRoot => this;

  public override int Add(object value)
  {
    if (value is not TestParameter parameter)
      throw new ArgumentException("Unexpected parameter type.", nameof(value));
    _items.Add(parameter);
    return Count - 1;
  }

  public override void AddRange(Array values)
  {
    foreach (var value in values)
      Add(value);
  }

  public override void Clear() => _items.Clear();
  public override bool Contains(object value) => IndexOf(value) >= 0;
  public override bool Contains(string value) => IndexOf(value) >= 0;
  public override void CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);
  public override IEnumerator GetEnumerator() => _items.GetEnumerator();
  public override int IndexOf(object value) => _items.IndexOf((DbParameter)value);
  public override int IndexOf(string parameterName) => _items.FindIndex(p => p.ParameterName == parameterName);
  public override void Insert(int index, object value) => _items.Insert(index, (DbParameter)value);
  public override void Remove(object value) => _items.Remove((DbParameter)value);
  public override void RemoveAt(int index) => _items.RemoveAt(index);
  public override void RemoveAt(string parameterName) => RemoveAt(IndexOf(parameterName));
  protected override DbParameter GetParameter(int index) => _items[index];
  protected override DbParameter GetParameter(string parameterName) => GetParameter(IndexOf(parameterName));
  protected override void SetParameter(int index, DbParameter value) => _items[index] = value;
  protected override void SetParameter(string parameterName, DbParameter value) => SetParameter(IndexOf(parameterName), value);
}
