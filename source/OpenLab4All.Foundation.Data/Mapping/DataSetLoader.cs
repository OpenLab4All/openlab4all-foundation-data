using System;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace OpenLab4All.Foundation.Data.Mapping
{
  /// <summary>Loads tabular results from an open reader and leaves disposal to the caller.</summary>
  public static class DataSetLoader
  {
    /// <summary>Reads all tables, including empty ones, in result order.</summary>
    /// <param name="reader">An open reader positioned before the first row of the current result.</param>
    /// <returns>A data set with unchanged rows. Results without columns are skipped.</returns>
    /// <remarks>Tables are named Table, Table1 and so on. Duplicate or blank column names are disambiguated.</remarks>
    /// <exception cref="ArgumentNullException">The reader is null.</exception>
    /// <exception cref="DataException">The reader supplied an incomplete row or the data violated the reported schema.</exception>
    public static DataSet Load(DbDataReader reader)
    {
      if (reader == null)
        throw new ArgumentNullException(nameof(reader), "A data reader is required.");

      var result = new DataSet();
      do
      {
        if (reader.FieldCount == 0)
          continue;
        var table = AddTable(result, reader);
        var values = new object[reader.FieldCount];
        while (reader.Read())
          AddRow(table, reader, values);
      } while (reader.NextResult());

      result.AcceptChanges();
      return result;
    }

    /// <summary>Reads all tables, including empty ones, in result order.</summary>
    /// <param name="reader">An open reader positioned before the first row of the current result.</param>
    /// <param name="cancellationToken">Optional token from the caller. The default token does not request cancellation.</param>
    /// <returns>A data set with unchanged rows. Results without columns are skipped.</returns>
    /// <remarks>Tables are named Table, Table1 and so on. Duplicate or blank column names are disambiguated.</remarks>
    /// <exception cref="ArgumentNullException">The reader is null.</exception>
    /// <exception cref="DataException">The reader supplied an incomplete row or the data violated the reported schema.</exception>
    /// <exception cref="OperationCanceledException">The operation observes a cancellation requested by the caller.</exception>
    public static async Task<DataSet> LoadAsync(DbDataReader reader, CancellationToken cancellationToken = default)
    {
      if (reader == null)
        throw new ArgumentNullException(nameof(reader), "A data reader is required.");

      cancellationToken.ThrowIfCancellationRequested();
      var result = new DataSet();
      do
      {
        cancellationToken.ThrowIfCancellationRequested();
        if (reader.FieldCount == 0)
          continue;
        var table = AddTable(result, reader);
        var values = new object[reader.FieldCount];
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
          cancellationToken.ThrowIfCancellationRequested();
          AddRow(table, reader, values);
        }
      } while (await reader.NextResultAsync(cancellationToken).ConfigureAwait(false));

      cancellationToken.ThrowIfCancellationRequested();
      result.AcceptChanges();
      return result;
    }

    private static DataTable AddTable(DataSet result, DbDataReader reader)
    {
      int index = result.Tables.Count;
      var table = result.Tables.Add(index == 0 ? "Table" : "Table" + index.ToString(CultureInfo.InvariantCulture));
      for (int i = 0; i < reader.FieldCount; i++)
      {
        var name = reader.GetName(i);
        if (string.IsNullOrWhiteSpace(name))
          name = "Column" + (i + 1).ToString(CultureInfo.InvariantCulture);
        var unique = name;
        for (int suffix = 1; table.Columns.Contains(unique); suffix++)
          unique = name + suffix.ToString(CultureInfo.InvariantCulture);

        var type = reader.GetFieldType(i) ?? typeof(object);
        table.Columns.Add(unique, Nullable.GetUnderlyingType(type) ?? type);
      }
      ApplySchema(reader, table);
      return table;
    }

    private static void ApplySchema(DbDataReader reader, DataTable table)
    {
      DataTable? schema;
      try
      {
        schema = reader.GetSchemaTable();
      }
      catch (NotSupportedException)
      {
        return;
      }
      catch (NotImplementedException)
      {
        return;
      }

      if (schema == null || !schema.Columns.Contains("ColumnOrdinal"))
        return;

      foreach (DataRow row in schema.Rows)
      {
        if (!(row["ColumnOrdinal"] is int ordinal) || ordinal < 0 || ordinal >= table.Columns.Count)
          continue;

        var column = table.Columns[ordinal];
        if (schema.Columns.Contains("AllowDBNull") && row["AllowDBNull"] is bool nullable)
          column.AllowDBNull = nullable;
        if (column.DataType == typeof(string) && schema.Columns.Contains("ColumnSize") &&
            row["ColumnSize"] is int size && size > 0)
          column.MaxLength = size;
      }
    }

    private static void AddRow(DataTable table, DbDataReader reader, object[] values)
    {
      if (reader.GetValues(values) != values.Length)
        throw new DataException("The reader returned an incomplete row.");
      table.Rows.Add(values);
    }
  }
}
