using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using OpenLab4All.Foundation.Core;
using OpenLab4All.Foundation.Data.Commands;

namespace OpenLab4All.Foundation.Data.Abstractions
{
  /// <summary>Provides a live reader to a callback while the connection is open.</summary>
  /// <remarks>The provider owns the reader. Consume it inside the callback and return a materialized result.</remarks>
  public interface IDataReaderAccess : IDataAccess
  {
    /// <summary>Executes a command and invokes a callback on its open reader.</summary>
    /// <typeparam name="T">The callback result type.</typeparam>
    /// <param name="command">Command with ordered provider parameters and an optional timeout.</param>
    /// <param name="transform">A callback that consumes the reader before returning.</param>
    /// <returns>The callback output, or a failure if execution or mapping fails.</returns>
    /// <remarks>The callback must finish all reads before returning.</remarks>
    /// <exception cref="ArgumentNullException">The command or callback is null.</exception>
    Result<T> ExecuteReader<T>(DataCommand command, Func<DbDataReader, T> transform);

    /// <summary>Executes a command and invokes a callback on its open reader.</summary>
    /// <typeparam name="T">The callback result type.</typeparam>
    /// <param name="command">Command with ordered provider parameters and an optional timeout.</param>
    /// <param name="transform">An asynchronous callback that consumes the reader using the supplied token.</param>
    /// <param name="cancellationToken">Optional token from the caller. The default token does not request cancellation.</param>
    /// <returns>The callback output, or a failure if execution or mapping fails.</returns>
    /// <remarks>The callback must finish all reads before returning.</remarks>
    /// <exception cref="ArgumentNullException">The command or callback is null.</exception>
    /// <exception cref="OperationCanceledException">The operation observes a cancellation requested by the caller.</exception>
    Task<Result<T>> ExecuteReaderAsync<T>(
      DataCommand command,
      Func<DbDataReader, CancellationToken, Task<T>> transform,
      CancellationToken cancellationToken = default);
  }
}
