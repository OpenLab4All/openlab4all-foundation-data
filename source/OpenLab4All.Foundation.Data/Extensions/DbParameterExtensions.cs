using System;
using System.Data;
using System.Data.Common;
using OpenLab4All.Foundation.Data.Abstractions;

namespace OpenLab4All.Foundation.Data.Extensions
{
  /// <summary>Creates typed parameters through the current provider.</summary>
  public static class DbParameterExtensions
  {
    /// <summary>Creates an unattached parameter using the provider factory.</summary>
    /// <param name="access">The provider or transaction that will execute the command.</param>
    /// <param name="name">The provider name including any required prefix. Null or empty leaves the native name unset.</param>
    /// <param name="type">ADO.NET type for the value.</param>
    /// <param name="value">The input value. Null becomes DBNull.Value.</param>
    /// <param name="direction">Binding direction. Defaults to Input.</param>
    /// <param name="size">Optional size in provider units.</param>
    /// <param name="precision">Optional numeric precision.</param>
    /// <param name="scale">Optional numeric scale.</param>
    /// <returns>A native parameter that can also receive an output value.</returns>
    /// <remarks>Provider restrictions on names, sizes and output directions still apply.</remarks>
    /// <exception cref="ArgumentNullException">The access instance is null.</exception>
    /// <exception cref="ArgumentException">The name consists only of whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The direction is undefined.</exception>
    public static DbParameter CreateParameter(this IDataAccess access, string? name, DbType type,
      object? value = null, ParameterDirection direction = ParameterDirection.Input,
      int? size = null, byte? precision = null, byte? scale = null)
    {
      if (access == null)
        throw new ArgumentNullException(nameof(access), "A data access provider is required.");
      if (name != null && name.Length > 0 && string.IsNullOrWhiteSpace(name))
        throw new ArgumentException("A parameter name cannot contain only whitespace.", nameof(name));
      if (!Enum.IsDefined(typeof(ParameterDirection), direction))
        throw new ArgumentOutOfRangeException(nameof(direction), "Invalid parameter direction.");

      var parameter = access.CreateParameter();
      if (!string.IsNullOrEmpty(name))
        parameter.ParameterName = name;
      parameter.DbType = type;
      parameter.Direction = direction;
      if (size.HasValue)
        parameter.Size = size.Value;
      if (precision.HasValue)
        parameter.Precision = precision.Value;
      if (scale.HasValue)
        parameter.Scale = scale.Value;
      parameter.Value = value ?? DBNull.Value;
      return parameter;
    }
  }
}
