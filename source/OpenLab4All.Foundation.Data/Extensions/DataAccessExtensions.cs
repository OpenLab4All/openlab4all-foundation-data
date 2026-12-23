using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using OpenLab4All.Foundation.Core;
using OpenLab4All.Foundation.Data.Abstractions;
using OpenLab4All.Foundation.Data.Commands;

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
        return Result<T>.Fail(source.Message, source.Severity, source.Error);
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
