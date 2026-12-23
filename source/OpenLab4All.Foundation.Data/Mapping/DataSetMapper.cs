using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.CodeAnalysis;

namespace OpenLab4All.Foundation.Data.Mapping
{
  /// <summary>Maps rows by table, name or zero-based index.</summary>
  /// <remarks>Without a delegate, T needs a public constructor accepting a DataRow when a row is mapped. Row and constructor errors propagate. An absent table is always an error.</remarks>
  public static class DataSetMapper
  {
    /// <summary>Maps exactly one row.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableIndex">Zero-based table index, default 0.</param>
    /// <returns>The mapped value.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="IndexOutOfRangeException">The table index is invalid.</exception>
    /// <exception cref="InvalidOperationException">The table has zero or multiple rows.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    public static T MapSingle<T>(DataSet ds, int tableIndex = 0)
      => MapSingle<T>(GetTable(ds, tableIndex));

    /// <summary>Maps exactly one row.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableName">Table name. Exact case takes precedence.</param>
    /// <returns>The mapped value.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="ArgumentException">The name is null or blank.</exception>
    /// <exception cref="InvalidOperationException">The table is missing or ambiguous. The table has zero or multiple rows.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    public static T MapSingle<T>(DataSet ds, string tableName)
      => MapSingle<T>(GetTable(ds, tableName));

    /// <summary>Maps exactly one row.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="table">Source table.</param>
    /// <returns>The mapped value.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="InvalidOperationException">The table has zero or multiple rows.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    public static T MapSingle<T>(DataTable table)
      => One(table, true, true, DataRowActivatorCache.Create<T>)!;

    /// <summary>Maps exactly one row.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <param name="tableIndex">Zero-based table index, default 0.</param>
    /// <returns>The mapped value.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="IndexOutOfRangeException">The table index is invalid.</exception>
    /// <exception cref="InvalidOperationException">The table has zero or multiple rows.</exception>
    public static T MapSingle<T>(DataSet ds, Func<DataRow, T> map, int tableIndex = 0)
      => MapSingle<T>(GetTable(ds, tableIndex), map);

    /// <summary>Maps exactly one row.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableName">Table name. Exact case takes precedence.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <returns>The mapped value.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="ArgumentException">The name is null or blank.</exception>
    /// <exception cref="InvalidOperationException">The table is missing or ambiguous. The table has zero or multiple rows.</exception>
    public static T MapSingle<T>(DataSet ds, string tableName, Func<DataRow, T> map)
      => MapSingle<T>(GetTable(ds, tableName), map);

    /// <summary>Maps exactly one row.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="table">Source table.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <returns>The mapped value.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="InvalidOperationException">The table has zero or multiple rows.</exception>
    public static T MapSingle<T>(DataTable table, Func<DataRow, T> map)
      => One(table, true, true, Require(map))!;

    /// <summary>Maps the first row.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableIndex">Zero-based table index, default 0.</param>
    /// <returns>The first mapped value.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="IndexOutOfRangeException">The table index is invalid.</exception>
    /// <exception cref="InvalidOperationException">The table is empty.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    public static T MapFirst<T>(DataSet ds, int tableIndex = 0)
      => MapFirst<T>(GetTable(ds, tableIndex));

    /// <summary>Maps the first row.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableName">Table name. Exact case takes precedence.</param>
    /// <returns>The first mapped value.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="ArgumentException">The name is null or blank.</exception>
    /// <exception cref="InvalidOperationException">The table is missing or ambiguous. The table is empty.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    public static T MapFirst<T>(DataSet ds, string tableName)
      => MapFirst<T>(GetTable(ds, tableName));

    /// <summary>Maps the first row.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="table">Source table.</param>
    /// <returns>The first mapped value.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="InvalidOperationException">The table is empty.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    public static T MapFirst<T>(DataTable table)
      => One(table, true, false, DataRowActivatorCache.Create<T>)!;

    /// <summary>Maps the first row.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <param name="tableIndex">Zero-based table index, default 0.</param>
    /// <returns>The first mapped value.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="IndexOutOfRangeException">The table index is invalid.</exception>
    /// <exception cref="InvalidOperationException">The table is empty.</exception>
    public static T MapFirst<T>(DataSet ds, Func<DataRow, T> map, int tableIndex = 0)
      => MapFirst<T>(GetTable(ds, tableIndex), map);

    /// <summary>Maps the first row.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableName">Table name. Exact case takes precedence.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <returns>The first mapped value.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="ArgumentException">The name is null or blank.</exception>
    /// <exception cref="InvalidOperationException">The table is missing or ambiguous. The table is empty.</exception>
    public static T MapFirst<T>(DataSet ds, string tableName, Func<DataRow, T> map)
      => MapFirst<T>(GetTable(ds, tableName), map);

    /// <summary>Maps the first row.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="table">Source table.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <returns>The first mapped value.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="InvalidOperationException">The table is empty.</exception>
    public static T MapFirst<T>(DataTable table, Func<DataRow, T> map)
      => One(table, true, false, Require(map))!;

    /// <summary>Maps at most one row.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableIndex">Zero-based table index, default 0.</param>
    /// <returns>The mapped value or default(T) for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="IndexOutOfRangeException">The table index is invalid.</exception>
    /// <exception cref="InvalidOperationException">The table has multiple rows.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    [return: MaybeNull]
    public static T MapOptional<T>(DataSet ds, int tableIndex = 0)
      => MapOptional<T>(GetTable(ds, tableIndex));

    /// <summary>Maps at most one row.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableName">Table name. Exact case takes precedence.</param>
    /// <returns>The mapped value or default(T) for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="ArgumentException">The name is null or blank.</exception>
    /// <exception cref="InvalidOperationException">The table is missing or ambiguous. The table has multiple rows.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    [return: MaybeNull]
    public static T MapOptional<T>(DataSet ds, string tableName)
      => MapOptional<T>(GetTable(ds, tableName));

    /// <summary>Maps at most one row.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="table">Source table.</param>
    /// <returns>The mapped value or default(T) for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="InvalidOperationException">The table has multiple rows.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    [return: MaybeNull]
    public static T MapOptional<T>(DataTable table)
      => One(table, false, true, DataRowActivatorCache.Create<T>);

    /// <summary>Maps at most one row.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <param name="tableIndex">Zero-based table index, default 0.</param>
    /// <returns>The mapped value or default(T) for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="IndexOutOfRangeException">The table index is invalid.</exception>
    /// <exception cref="InvalidOperationException">The table has multiple rows.</exception>
    [return: MaybeNull]
    public static T MapOptional<T>(DataSet ds, Func<DataRow, T> map, int tableIndex = 0)
      => MapOptional<T>(GetTable(ds, tableIndex), map);

    /// <summary>Maps at most one row.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableName">Table name. Exact case takes precedence.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <returns>The mapped value or default(T) for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="ArgumentException">The name is null or blank.</exception>
    /// <exception cref="InvalidOperationException">The table is missing or ambiguous. The table has multiple rows.</exception>
    [return: MaybeNull]
    public static T MapOptional<T>(DataSet ds, string tableName, Func<DataRow, T> map)
      => MapOptional<T>(GetTable(ds, tableName), map);

    /// <summary>Maps at most one row.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="table">Source table.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <returns>The mapped value or default(T) for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="InvalidOperationException">The table has multiple rows.</exception>
    [return: MaybeNull]
    public static T MapOptional<T>(DataTable table, Func<DataRow, T> map)
      => One(table, false, true, Require(map));

    /// <summary>Maps the first row if present.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableIndex">Zero-based table index, default 0.</param>
    /// <returns>The first mapped value or default(T) for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="IndexOutOfRangeException">The table index is invalid.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    [return: MaybeNull]
    public static T MapFirstOrDefault<T>(DataSet ds, int tableIndex = 0)
      => MapFirstOrDefault<T>(GetTable(ds, tableIndex));

    /// <summary>Maps the first row if present.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableName">Table name. Exact case takes precedence.</param>
    /// <returns>The first mapped value or default(T) for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="ArgumentException">The name is null or blank.</exception>
    /// <exception cref="InvalidOperationException">The table is missing or ambiguous.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    [return: MaybeNull]
    public static T MapFirstOrDefault<T>(DataSet ds, string tableName)
      => MapFirstOrDefault<T>(GetTable(ds, tableName));

    /// <summary>Maps the first row if present.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="table">Source table.</param>
    /// <returns>The first mapped value or default(T) for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    [return: MaybeNull]
    public static T MapFirstOrDefault<T>(DataTable table)
      => One(table, false, false, DataRowActivatorCache.Create<T>);

    /// <summary>Maps the first row if present.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <param name="tableIndex">Zero-based table index, default 0.</param>
    /// <returns>The first mapped value or default(T) for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="IndexOutOfRangeException">The table index is invalid.</exception>
    [return: MaybeNull]
    public static T MapFirstOrDefault<T>(DataSet ds, Func<DataRow, T> map, int tableIndex = 0)
      => MapFirstOrDefault<T>(GetTable(ds, tableIndex), map);

    /// <summary>Maps the first row if present.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableName">Table name. Exact case takes precedence.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <returns>The first mapped value or default(T) for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="ArgumentException">The name is null or blank.</exception>
    /// <exception cref="InvalidOperationException">The table is missing or ambiguous.</exception>
    [return: MaybeNull]
    public static T MapFirstOrDefault<T>(DataSet ds, string tableName, Func<DataRow, T> map)
      => MapFirstOrDefault<T>(GetTable(ds, tableName), map);

    /// <summary>Maps the first row if present.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="table">Source table.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <returns>The first mapped value or default(T) for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    [return: MaybeNull]
    public static T MapFirstOrDefault<T>(DataTable table, Func<DataRow, T> map)
      => One(table, false, false, Require(map));

    /// <summary>Tries to map a unique row.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="value">The mapped value on success or default(T) on absence.</param>
    /// <param name="tableIndex">Zero-based table index, default 0.</param>
    /// <returns>True for one row and false for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="IndexOutOfRangeException">The table index is invalid.</exception>
    /// <exception cref="InvalidOperationException">The table has multiple rows.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    public static bool TryMapSingle<T>(DataSet ds, [MaybeNullWhen(false)] out T value, int tableIndex = 0)
      => TryMapSingle<T>(GetTable(ds, tableIndex), out value);

    /// <summary>Tries to map a unique row.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableName">Table name. Exact case takes precedence.</param>
    /// <param name="value">The mapped value on success or default(T) on absence.</param>
    /// <returns>True for one row and false for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="ArgumentException">The name is null or blank.</exception>
    /// <exception cref="InvalidOperationException">The table is missing or ambiguous. The table has multiple rows.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    public static bool TryMapSingle<T>(DataSet ds, string tableName, [MaybeNullWhen(false)] out T value)
      => TryMapSingle<T>(GetTable(ds, tableName), out value);

    /// <summary>Tries to map a unique row.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="table">Source table.</param>
    /// <param name="value">The mapped value on success or default(T) on absence.</param>
    /// <returns>True for one row and false for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="InvalidOperationException">The table has multiple rows.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    public static bool TryMapSingle<T>(DataTable table, [MaybeNullWhen(false)] out T value)
      => TryOne(table, DataRowActivatorCache.Create<T>, out value);

    /// <summary>Tries to map a unique row.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <param name="value">The mapped value on success or default(T) on absence.</param>
    /// <param name="tableIndex">Zero-based table index, default 0.</param>
    /// <returns>True for one row and false for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="IndexOutOfRangeException">The table index is invalid.</exception>
    /// <exception cref="InvalidOperationException">The table has multiple rows.</exception>
    public static bool TryMapSingle<T>(DataSet ds, Func<DataRow, T> map, [MaybeNullWhen(false)] out T value, int tableIndex = 0)
      => TryMapSingle<T>(GetTable(ds, tableIndex), map, out value);

    /// <summary>Tries to map a unique row.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableName">Table name. Exact case takes precedence.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <param name="value">The mapped value on success or default(T) on absence.</param>
    /// <returns>True for one row and false for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="ArgumentException">The name is null or blank.</exception>
    /// <exception cref="InvalidOperationException">The table is missing or ambiguous. The table has multiple rows.</exception>
    public static bool TryMapSingle<T>(DataSet ds, string tableName, Func<DataRow, T> map, [MaybeNullWhen(false)] out T value)
      => TryMapSingle<T>(GetTable(ds, tableName), map, out value);

    /// <summary>Tries to map a unique row.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="table">Source table.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <param name="value">The mapped value on success or default(T) on absence.</param>
    /// <returns>True for one row and false for an empty table.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="InvalidOperationException">The table has multiple rows.</exception>
    public static bool TryMapSingle<T>(DataTable table, Func<DataRow, T> map, [MaybeNullWhen(false)] out T value)
      => TryOne(table, Require(map), out value);

    /// <summary>Maps every row in order.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableIndex">Zero-based table index, default 0.</param>
    /// <returns>A list that is empty when there are no rows.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="IndexOutOfRangeException">The table index is invalid.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    public static List<T> MapList<T>(DataSet ds, int tableIndex = 0)
      => MapList<T>(GetTable(ds, tableIndex));

    /// <summary>Maps every row in order.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableName">Table name. Exact case takes precedence.</param>
    /// <returns>A list that is empty when there are no rows.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="ArgumentException">The name is null or blank.</exception>
    /// <exception cref="InvalidOperationException">The table is missing or ambiguous.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    public static List<T> MapList<T>(DataSet ds, string tableName)
      => MapList<T>(GetTable(ds, tableName));

    /// <summary>Maps every row in order.</summary>
    /// <typeparam name="T">Row type.</typeparam>
    /// <param name="table">Source table.</param>
    /// <returns>A list that is empty when there are no rows.</returns>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    /// <exception cref="MissingMethodException">A row requires a public DataRow constructor.</exception>
    public static List<T> MapList<T>(DataTable table)
      => Many(table, DataRowActivatorCache.Create<T>);

    /// <summary>Maps every row in order.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <param name="tableIndex">Zero-based table index, default 0.</param>
    /// <returns>A list that is empty when there are no rows.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="IndexOutOfRangeException">The table index is invalid.</exception>
    public static List<T> MapList<T>(DataSet ds, Func<DataRow, T> map, int tableIndex = 0)
      => MapList<T>(GetTable(ds, tableIndex), map);

    /// <summary>Maps every row in order.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="ds">Source data set.</param>
    /// <param name="tableName">Table name. Exact case takes precedence.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <returns>A list that is empty when there are no rows.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    /// <exception cref="ArgumentException">The name is null or blank.</exception>
    /// <exception cref="InvalidOperationException">The table is missing or ambiguous.</exception>
    public static List<T> MapList<T>(DataSet ds, string tableName, Func<DataRow, T> map)
      => MapList<T>(GetTable(ds, tableName), map);

    /// <summary>Maps every row in order.</summary>
    /// <typeparam name="T">Mapped type.</typeparam>
    /// <param name="table">Source table.</param>
    /// <param name="map">Function applied to each selected row.</param>
    /// <returns>A list that is empty when there are no rows.</returns>
    /// <exception cref="ArgumentNullException">The source or mapper is null.</exception>
    public static List<T> MapList<T>(DataTable table, Func<DataRow, T> map)
      => Many(table, Require(map));

    private static Func<DataRow, T> Require<T>(Func<DataRow, T> map)
      => map ?? throw new ArgumentNullException(nameof(map), "A row mapping function is required.");

    [return: MaybeNull]
    private static T One<T>(DataTable table, bool required, bool unique, Func<DataRow, T> map)
    {
      if (table == null)
        throw new ArgumentNullException(nameof(table), "A data table is required.");
      if (table.Rows.Count == 0)
      {
        if (required)
          throw new InvalidOperationException($"Table '{table.TableName}' contains no rows.");
        return default;
      }
      if (unique && table.Rows.Count > 1)
        throw new InvalidOperationException($"Table '{table.TableName}' contains more than one row.");

      return map(table.Rows[0]);
    }

    private static bool TryOne<T>(DataTable table, Func<DataRow, T> map, [MaybeNullWhen(false)] out T value)
    {
      value = One(table, false, true, map)!;
      return table.Rows.Count > 0;
    }

    private static List<T> Many<T>(DataTable table, Func<DataRow, T> map)
    {
      if (table == null)
        throw new ArgumentNullException(nameof(table), "A data table is required.");

      var items = new List<T>(table.Rows.Count);
      foreach (DataRow row in table.Rows)
        items.Add(map(row));
      return items;
    }

    private static DataTable GetTable(DataSet ds, int tableIndex)
    {
      if (ds == null)
        throw new ArgumentNullException(nameof(ds), "A data set is required.");
      if (tableIndex < 0 || tableIndex >= ds.Tables.Count)
        throw new IndexOutOfRangeException($"The data set has no table at index {tableIndex}. Table count: {ds.Tables.Count}.");
      return ds.Tables[tableIndex];
    }

    private static DataTable GetTable(DataSet ds, string tableName)
    {
      if (ds == null)
        throw new ArgumentNullException(nameof(ds), "A data set is required.");
      if (string.IsNullOrWhiteSpace(tableName))
        throw new ArgumentException("A table name is required.", nameof(tableName));

      DataTable? match = null;
      int matches = 0;
      int exact = 0;
      foreach (DataTable table in ds.Tables)
      {
        if (!string.Equals(table.TableName, tableName, StringComparison.OrdinalIgnoreCase))
          continue;

        matches++;
        if (table.TableName == tableName)
          exact++;
        if (match == null || table.TableName == tableName)
          match = table;
      }

      if (match == null)
        throw new InvalidOperationException($"The data set has no table named '{tableName}'.");
      if (matches == 1 || exact == 1)
        return match;
      throw new InvalidOperationException($"The table name '{tableName}' is ambiguous. Use its index.");
    }
  }
}
