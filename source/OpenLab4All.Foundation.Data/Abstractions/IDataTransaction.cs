using System;
using System.Threading;
using System.Threading.Tasks;
using OpenLab4All.Foundation.Core;

namespace OpenLab4All.Foundation.Data.Abstractions
{
  /// <summary>Executes commands on one transaction until commit, rollback or disposal.</summary>
  /// <remarks>Use operations sequentially. Commit explicitly. Disposal rolls back a pending transaction and releases resources. A failed or uncertain completion must not be retried on this instance.</remarks>
  public interface IDataTransaction : IDataAccess, IDisposable, IAsyncDisposable
  {
    /// <summary>Requests confirmation of all changes in this transaction.</summary>
    /// <returns>The outcome of the completion request.</returns>
    /// <remarks>A failed request can leave the database outcome uncertain. Dispose this transaction before reconciling its state.</remarks>
    Result Commit();
    /// <summary>Requests confirmation of all changes in this transaction.</summary>
    /// <param name="cancellationToken">Optional token from the caller. The default token does not request cancellation.</param>
    /// <returns>The outcome of the completion request.</returns>
    /// <remarks>A failed request can leave the database outcome uncertain. Dispose this transaction before reconciling its state.</remarks>
    /// <exception cref="OperationCanceledException">The operation observes a cancellation requested by the caller.</exception>
    Task<Result> CommitAsync(CancellationToken cancellationToken = default);

    /// <summary>Requests reversal of the pending changes.</summary>
    /// <returns>The outcome of the completion request.</returns>
    /// <remarks>A failed request can leave the database outcome uncertain. Dispose this transaction before reconciling its state.</remarks>
    Result Rollback();
    /// <summary>Requests reversal of the pending changes.</summary>
    /// <param name="cancellationToken">Optional token from the caller. The default token does not request cancellation.</param>
    /// <returns>The outcome of the completion request.</returns>
    /// <remarks>A failed request can leave the database outcome uncertain. Dispose this transaction before reconciling its state.</remarks>
    /// <exception cref="OperationCanceledException">The operation observes a cancellation requested by the caller.</exception>
    Task<Result> RollbackAsync(CancellationToken cancellationToken = default);
  }
}
