using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.Common;

namespace OpenLab4All.Foundation.Data.Abstractions
{
  /// <summary>Builds connection strings and exposes a limited set of diagnostic settings.</summary>
  /// <remarks>The diagnostic view includes only explicitly set pooling, timeout, encryption and integrated security options from a fixed allowlist. Other settings are omitted.</remarks>
  public abstract class ConnectionStringBase : IConnectionString
  {
    private static readonly HashSet<string> DiagnosticKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
      "Pooling", "Min Pool Size", "Max Pool Size", "Connection Timeout", "Connect Timeout",
      "Command Timeout", "Encrypt", "Integrated Security"
    };

    /// <summary>Gets the provider builder that holds the current connection settings.</summary>
    protected abstract DbConnectionStringBuilder Builder { get; }
    /// <inheritdoc />
    public abstract string ProviderName { get; }

    /// <inheritdoc />
    public string Build() => Builder.ConnectionString;

    /// <inheritdoc />
    public string BuildRedacted()
    {
      var safe = new DbConnectionStringBuilder();
      foreach (var entry in GetKeyValues())
        safe[entry.Key] = entry.Value;
      return safe.ConnectionString;
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, object?> GetKeyValues()
    {
      var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
      var builder = Builder;
      foreach (string key in builder.Keys)
      {
        if (DiagnosticKeys.Contains(key) && builder.ShouldSerialize(key))
          values[key] = builder[key];
      }
      return new ReadOnlyDictionary<string, object?>(values);
    }
  }
}
