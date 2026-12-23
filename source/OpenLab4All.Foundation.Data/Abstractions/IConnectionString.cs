using System.Collections.Generic;

namespace OpenLab4All.Foundation.Data.Abstractions
{
  /// <summary>Builds connection settings and provides a separate view for diagnostics.</summary>
  public interface IConnectionString
  {
    /// <summary>Gets the provider identifier used by the implementation.</summary>
    string ProviderName { get; }
    /// <summary>Builds the full connection string.</summary>
    /// <returns>Connection settings that may contain secrets. Keep them out of logs.</returns>
    string Build();
    /// <summary>Formats the diagnostic settings without credentials.</summary>
    /// <returns>A redacted representation for diagnostics.</returns>
    string BuildRedacted();
    /// <summary>Selects connection properties suitable for diagnostics.</summary>
    /// <returns>A read-only collection that excludes credentials and other sensitive values.</returns>
    IReadOnlyDictionary<string, object?> GetKeyValues();
  }
}
