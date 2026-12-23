using System;
using System.Data;
using System.Linq.Expressions;

namespace OpenLab4All.Foundation.Data.Mapping
{
  internal static class DataRowActivatorCache
  {
    private static class Cache<T>
    {
      internal static readonly Lazy<Func<DataRow, T>> Activator = new Lazy<Func<DataRow, T>>(Compile<T>);
    }

    internal static T Create<T>(DataRow row) => Cache<T>.Activator.Value(row);

    private static Func<DataRow, T> Compile<T>()
    {
      var type = typeof(T);
      var constructor = type.GetConstructor(new[] { typeof(DataRow) });
      if (constructor == null)
        throw new MissingMethodException($"Type '{type.FullName}' requires a public constructor accepting a DataRow.");

      var row = Expression.Parameter(typeof(DataRow), "row");
      return Expression.Lambda<Func<DataRow, T>>(Expression.New(constructor, row), row).Compile();
    }
  }
}
