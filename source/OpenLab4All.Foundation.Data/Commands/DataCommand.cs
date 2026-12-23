using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;

namespace OpenLab4All.Foundation.Data.Commands
{
  /// <summary>Describes a text command or stored procedure with an ordered parameter list.</summary>
  /// <remarks>The list is copied, but the parameter objects keep their identity so that output values are available after execution. Do not share them between concurrent calls.</remarks>
  public sealed class DataCommand
  {
    /// <summary>Gets the SQL text or procedure name exactly as supplied.</summary>
    public string CommandText { get; }
    /// <summary>Gets the ADO.NET command kind.</summary>
    public CommandType CommandType { get; }
    /// <summary>Gets the parameter references in binding order, or an empty list.</summary>
    public IReadOnlyList<DbParameter> Parameters { get; }
    /// <summary>Gets the timeout in seconds. Null leaves the provider default unchanged. Zero is passed through.</summary>
    public int? CommandTimeoutSeconds { get; }

    private DataCommand(string commandText, CommandType commandType,
      IEnumerable<DbParameter>? parameters, int? commandTimeoutSeconds)
    {
      if (string.IsNullOrWhiteSpace(commandText))
        throw new ArgumentException("Command text is required.", nameof(commandText));
      if (commandTimeoutSeconds < 0)
        throw new ArgumentOutOfRangeException(nameof(commandTimeoutSeconds), "The timeout cannot be negative.");

      var items = parameters?.ToArray() ?? Array.Empty<DbParameter>();
      if (Array.Exists(items, p => p == null))
        throw new ArgumentException("Parameters cannot contain null entries.", nameof(parameters));

      CommandText = commandText;
      CommandType = commandType;
      Parameters = Array.AsReadOnly(items);
      CommandTimeoutSeconds = commandTimeoutSeconds;
    }

    /// <summary>Creates a command with provider-specific SQL text.</summary>
    /// <param name="commandText">Nonblank SQL with the placeholders required by the provider.</param>
    /// <param name="parameters">Optional sequence of native parameters in binding order.</param>
    /// <param name="commandTimeoutSeconds">Optional nonnegative timeout in seconds. Null uses the provider default.</param>
    /// <returns>A description that can be passed to the executor.</returns>
    /// <exception cref="ArgumentException">The text is blank or the parameter sequence contains a null entry.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The timeout is negative.</exception>
    public static DataCommand Text(string commandText, IEnumerable<DbParameter>? parameters = null,
      int? commandTimeoutSeconds = null)
      => new DataCommand(commandText, CommandType.Text, parameters, commandTimeoutSeconds);

    /// <summary>Creates a stored procedure command for providers that support it.</summary>
    /// <param name="commandText">Nonblank procedure name accepted by the provider.</param>
    /// <param name="parameters">Optional sequence of native parameters in binding order.</param>
    /// <param name="commandTimeoutSeconds">Optional nonnegative timeout in seconds. Null uses the provider default.</param>
    /// <returns>A description that can be passed to the executor.</returns>
    /// <exception cref="ArgumentException">The text is blank or the parameter sequence contains a null entry.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The timeout is negative.</exception>
    public static DataCommand Procedure(string commandText, IEnumerable<DbParameter>? parameters = null,
      int? commandTimeoutSeconds = null)
      => new DataCommand(commandText, CommandType.StoredProcedure, parameters, commandTimeoutSeconds);
  }
}
