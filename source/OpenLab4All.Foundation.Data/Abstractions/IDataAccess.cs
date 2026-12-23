using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using OpenLab4All.Foundation.Core;
using OpenLab4All.Foundation.Data.Commands;
using OpenLab4All.Foundation.Data.Conversion;

namespace OpenLab4All.Foundation.Data.Abstractions
{
  /// <summary>Executes ADO.NET commands and reports outcomes through Core results.</summary>
  /// <remarks>Check Success before reading Data. A warning carries a successful result. The provider determines supported commands, parameter syntax and types.</remarks>
  public interface IDataAccess
  {
    /// <summary>Creates a new parameter for this provider.</summary>
    /// <returns>An unattached parameter. Set its type, direction and value before execution.</returns>
    DbParameter CreateParameter();

    /// <summary>Checks whether the provider can open a connection or use the current transaction connection.</summary>
    /// <returns>The connection outcome, including the original exception on failure.</returns>
    Result TestConnection();
    /// <summary>Checks whether the provider can open a connection or use the current transaction connection.</summary>
    /// <param name="cancellationToken">Optional token from the caller. The default token does not request cancellation.</param>
    /// <returns>The connection outcome, including the original exception on failure.</returns>
    /// <exception cref="System.OperationCanceledException">The operation observes a cancellation requested by the caller.</exception>
    Task<Result> TestConnectionAsync(CancellationToken cancellationToken = default);

    /// <summary>Loads all tabular results in order.</summary>
    /// <param name="command">Command with ordered provider parameters and an optional timeout.</param>
    /// <returns>A data set on success. A table can contain zero rows.</returns>
    /// <exception cref="System.ArgumentNullException">The command is null.</exception>
    Result<DataSet> ExecuteDataSet(DataCommand command);
    /// <summary>Loads all tabular results in order.</summary>
    /// <param name="command">Command with ordered provider parameters and an optional timeout.</param>
    /// <param name="cancellationToken">Optional token from the caller. The default token does not request cancellation.</param>
    /// <returns>A data set on success. A table can contain zero rows.</returns>
    /// <exception cref="System.ArgumentNullException">The command is null.</exception>
    /// <exception cref="System.OperationCanceledException">The operation observes a cancellation requested by the caller.</exception>
    Task<Result<DataSet>> ExecuteDataSetAsync(DataCommand command, CancellationToken cancellationToken = default);

    /// <summary>Executes a command and returns the row count reported by the provider.</summary>
    /// <param name="command">Command with ordered provider parameters and an optional timeout.</param>
    /// <returns>The original count, including zero or a provider-specific sentinel such as -1.</returns>
    /// <remarks>A successful command can affect zero rows. Check Success before interpreting the count.</remarks>
    /// <exception cref="System.ArgumentNullException">The command is null.</exception>
    Result<int> ExecuteNonQuery(DataCommand command);
    /// <summary>Executes a command and returns the row count reported by the provider.</summary>
    /// <param name="command">Command with ordered provider parameters and an optional timeout.</param>
    /// <param name="cancellationToken">Optional token from the caller. The default token does not request cancellation.</param>
    /// <returns>The original count, including zero or a provider-specific sentinel such as -1.</returns>
    /// <remarks>A successful command can affect zero rows. Check Success before interpreting the count.</remarks>
    /// <exception cref="System.ArgumentNullException">The command is null.</exception>
    /// <exception cref="System.OperationCanceledException">The operation observes a cancellation requested by the caller.</exception>
    Task<Result<int>> ExecuteNonQueryAsync(DataCommand command, CancellationToken cancellationToken = default);

    /// <summary>Reads a required value from the first column of the first row.</summary>
    /// <typeparam name="T">The requested CLR value type, which can be nullable.</typeparam>
    /// <param name="command">Command with ordered provider parameters and an optional timeout.</param>
    /// <returns>A converted value. Missing rows, database NULL and conversion errors produce a failed result.</returns>
    /// <remarks>Use the optional operation when absence is valid.</remarks>
    /// <exception cref="System.ArgumentNullException">The command is null.</exception>
    Result<T> ExecuteScalar<T>(DataCommand command);
    /// <summary>Reads a required value from the first column of the first row.</summary>
    /// <typeparam name="T">The requested CLR value type, which can be nullable.</typeparam>
    /// <param name="command">Command with ordered provider parameters and an optional timeout.</param>
    /// <param name="cancellationToken">Optional token from the caller. The default token does not request cancellation.</param>
    /// <returns>A converted value. Missing rows, database NULL and conversion errors produce a failed result.</returns>
    /// <remarks>Use the optional operation when absence is valid.</remarks>
    /// <exception cref="System.ArgumentNullException">The command is null.</exception>
    /// <exception cref="System.OperationCanceledException">The operation observes a cancellation requested by the caller.</exception>
    Task<Result<T>> ExecuteScalarAsync<T>(DataCommand command, CancellationToken cancellationToken = default);

    /// <summary>Reads the first scalar while distinguishing a missing row from database NULL.</summary>
    /// <typeparam name="T">The requested CLR value type, which can be nullable.</typeparam>
    /// <param name="command">Command with ordered provider parameters and an optional timeout.</param>
    /// <returns>A scalar state and its converted value, or a failed result if conversion or execution fails.</returns>
    /// <remarks>Inspect State or HasValue before accessing Value.</remarks>
    /// <exception cref="System.ArgumentNullException">The command is null.</exception>
    Result<ScalarValue<T>> ExecuteScalarOptional<T>(DataCommand command);
    /// <summary>Reads the first scalar while distinguishing a missing row from database NULL.</summary>
    /// <typeparam name="T">The requested CLR value type, which can be nullable.</typeparam>
    /// <param name="command">Command with ordered provider parameters and an optional timeout.</param>
    /// <param name="cancellationToken">Optional token from the caller. The default token does not request cancellation.</param>
    /// <returns>A scalar state and its converted value, or a failed result if conversion or execution fails.</returns>
    /// <remarks>Inspect State or HasValue before accessing Value.</remarks>
    /// <exception cref="System.ArgumentNullException">The command is null.</exception>
    /// <exception cref="System.OperationCanceledException">The operation observes a cancellation requested by the caller.</exception>
    Task<Result<ScalarValue<T>>> ExecuteScalarOptionalAsync<T>(DataCommand command, CancellationToken cancellationToken = default);
  }
}
