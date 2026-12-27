using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using OpenLab4All.Foundation.Core;
using OpenLab4All.Foundation.Data.Abstractions;
using OpenLab4All.Foundation.Data.Commands;
using OpenLab4All.Foundation.Data.Mapping;

namespace OpenLab4All.Foundation.Data.Extensions
{
  /// <summary>Maps a successful data set while preserving the original Core result metadata.</summary>
  public static class DataAccessExtensions
  {
    /// <summary>Loads the data set and applies a synchronous mapping function on success.</summary>
    /// <typeparam name="T">The mapped result type.</typeparam>
    /// <param name="access">The provider or transaction that executes the command.</param>
    /// <param name="command">The prepared command description.</param>
    /// <param name="transform">A function that maps the complete data set to a value.</param>
    /// <returns>The mapped value with its original severity and message, or a failure with the exception when available.</returns>
    /// <remarks>Provider failures bypass the mapper. A missing data set or an exception from the mapper produces a failed result.</remarks>
    /// <exception cref="ArgumentNullException">The access instance, command or mapping function is null.</exception>
    public static Result<T> ExecuteDataSet<T>(this IDataAccess access, DataCommand command,
      Func<DataSet, T> transform)
    {
      Validate(access, command, transform);
      return Map(access.ExecuteDataSet(command), transform, default);
    }

    /// <summary>Loads the data set and applies a synchronous mapping function on success.</summary>
    /// <typeparam name="T">The mapped result type.</typeparam>
    /// <param name="access">The provider or transaction that executes the command.</param>
    /// <param name="command">The prepared command description.</param>
    /// <param name="transform">A function that maps the complete data set to a value.</param>
    /// <param name="cancellationToken">Optional token from the caller. The default token does not request cancellation.</param>
    /// <returns>The mapped value with its original severity and message, or a failure with the exception when available.</returns>
    /// <remarks>Provider failures bypass the mapper. A missing data set or an exception from the mapper produces a failed result.</remarks>
    /// <exception cref="ArgumentNullException">The access instance, command or mapping function is null.</exception>
    /// <exception cref="OperationCanceledException">The operation observes a cancellation requested by the caller.</exception>
    public static async Task<Result<T>> ExecuteDataSetAsync<T>(this IDataAccess access, DataCommand command,
      Func<DataSet, T> transform, CancellationToken cancellationToken = default)
    {
      Validate(access, command, transform);
      cancellationToken.ThrowIfCancellationRequested();
      var result = await access.ExecuteDataSetAsync(command, cancellationToken).ConfigureAwait(false);
      return Map(result, transform, cancellationToken);
    }

    /// <summary>Executes a stored procedure asynchronously and maps its complete <see cref="DataSet"/> on success.</summary>
    /// <typeparam name="T">The value returned by the mapping function.</typeparam>
    /// <param name="access">The provider or transaction that executes the procedure.</param>
    /// <param name="procedureName">The stored procedure name accepted by the provider.</param>
    /// <param name="transform">A synchronous function that maps the returned tables to a value.</param>
    /// <param name="parameters">Optional native parameters in binding order. Read output values after awaiting the call.</param>
    /// <param name="commandTimeoutSeconds">Timeout in seconds. Null keeps the provider default. Zero is passed through.</param>
    /// <param name="cancellationToken">The caller's optional cancellation token.</param>
    /// <returns>The mapped value with the original severity and message, or a failed result.</returns>
    /// <remarks>Provider failures bypass the mapper and retain the original error. A missing data set or a mapping error produces a failed result.</remarks>
    /// <exception cref="ArgumentNullException">The access instance or mapping function is null.</exception>
    /// <exception cref="ArgumentException">The procedure name is blank or the parameter sequence contains a null entry.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The timeout is negative.</exception>
    /// <exception cref="OperationCanceledException">The operation observes cancellation requested by the caller.</exception>
    public static Task<Result<T>> ExecuteProcedureAsync<T>(this IDataAccess access, string procedureName,
      Func<DataSet, T> transform, IEnumerable<DbParameter>? parameters = null,
      int? commandTimeoutSeconds = null, CancellationToken cancellationToken = default)
      => access.ExecuteDataSetAsync(DataCommand.Procedure(procedureName, parameters, commandTimeoutSeconds),
        transform, cancellationToken);

    /// <summary>Executes a stored procedure asynchronously and maps the first table to a list in row order.</summary>
    /// <typeparam name="T">The element type with a public constructor that accepts a <see cref="DataRow"/>.</typeparam>
    /// <param name="access">The provider or transaction that executes the procedure.</param>
    /// <param name="procedureName">The stored procedure name accepted by the provider.</param>
    /// <param name="parameters">Optional native parameters in binding order. Read output values after awaiting the call.</param>
    /// <param name="commandTimeoutSeconds">Timeout in seconds. Null keeps the provider default. Zero is passed through.</param>
    /// <param name="cancellationToken">The caller's optional cancellation token.</param>
    /// <returns>The mapped list with the original severity and message, or a failed result.</returns>
    /// <remarks>An empty first table yields an empty list. Later tables are ignored. A missing first table or a row mapping error produces a failed result.</remarks>
    /// <exception cref="ArgumentNullException">The access instance is null.</exception>
    /// <exception cref="ArgumentException">The procedure name is blank or the parameter sequence contains a null entry.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The timeout is negative.</exception>
    /// <exception cref="OperationCanceledException">The operation observes cancellation requested by the caller.</exception>
    public static Task<Result<List<T>>> ExecuteProcedureListAsync<T>(this IDataAccess access, string procedureName,
      IEnumerable<DbParameter>? parameters = null, int? commandTimeoutSeconds = null,
      CancellationToken cancellationToken = default)
      => access.ExecuteProcedureAsync(procedureName, ds => DataSetMapper.MapList<T>(ds),
        parameters, commandTimeoutSeconds, cancellationToken);

    private static void Validate<T>(IDataAccess access, DataCommand command, Func<DataSet, T> transform)
    {
      if (access == null)
        throw new ArgumentNullException(nameof(access), "A data access provider is required.");
      if (command == null)
        throw new ArgumentNullException(nameof(command), "A data command is required.");
      if (transform == null)
        throw new ArgumentNullException(nameof(transform), "A transform function is required.");
    }

    private static Result<T> Map<T>(Result<DataSet> source, Func<DataSet, T> transform, CancellationToken token)
    {
      if (!source.Success)
        return source.AsFailure<T>();
      if (source.Data == null)
        return Result<T>.Fail("The provider returned no data set.");

      token.ThrowIfCancellationRequested();
      try
      {
        return Result<T>.Ok(transform(source.Data), source.Message, source.Severity);
      }
      catch (OperationCanceledException) when (token.IsCancellationRequested)
      {
        throw;
      }
      catch (Exception ex)
      {
        return Result<T>.Fail("The data set could not be mapped.", ex);
      }
    }
  }
}
