using System.Data;
using System.Threading;
using System.Threading.Tasks;
using OpenLab4All.Foundation.Core;

namespace OpenLab4All.Foundation.Data.Abstractions
{
  /// <summary>Starts local transactions on a dedicated connection.</summary>
  public interface ITransactionalDataAccess : IDataAccess
  {
    /// <summary>Opens a connection and starts a transaction.</summary>
    /// <param name="isolationLevel">Requested isolation level. Unspecified lets the provider select its default.</param>
    /// <returns>An owned transaction on success. Dispose it even if a command fails.</returns>
    Result<IDataTransaction> BeginTransaction(IsolationLevel isolationLevel = IsolationLevel.Unspecified);

    /// <summary>Opens a connection and starts a transaction at the provider default isolation level.</summary>
    /// <param name="cancellationToken">Optional token from the caller. The default token does not request cancellation.</param>
    /// <returns>An owned transaction on success. Dispose it even if a command fails.</returns>
    /// <exception cref="System.OperationCanceledException">The operation observes a cancellation requested by the caller.</exception>
    Task<Result<IDataTransaction>> BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>Opens a connection and starts a transaction.</summary>
    /// <param name="isolationLevel">Requested isolation level. Unspecified lets the provider select its default.</param>
    /// <param name="cancellationToken">Optional token from the caller. The default token does not request cancellation.</param>
    /// <returns>An owned transaction on success. Dispose it even if a command fails.</returns>
    /// <exception cref="System.OperationCanceledException">The operation observes a cancellation requested by the caller.</exception>
    Task<Result<IDataTransaction>> BeginTransactionAsync(
      IsolationLevel isolationLevel, CancellationToken cancellationToken = default);
  }
}
