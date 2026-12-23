using System;

namespace OpenLab4All.Foundation.Data.Conversion
{
  /// <summary>Identifies the contents of the first cell in a scalar result.</summary>
  public enum ScalarState
  {
    /// <summary>No row supplied a scalar value.</summary>
    NoRow,
    /// <summary>The first cell contained database NULL.</summary>
    DbNull,
    /// <summary>The first cell contained a value, which can be zero or false.</summary>
    Value
  }

  /// <summary>Represents a missing row, database NULL or a converted value.</summary>
  /// <typeparam name="T">The requested scalar type.</typeparam>
  /// <remarks>The default instance represents a missing row.</remarks>
  public readonly struct ScalarValue<T>
  {
    private readonly T _value;

    /// <summary>Gets the state of the first cell.</summary>
    public ScalarState State { get; }
    /// <summary>Gets whether Value can be read.</summary>
    public bool HasValue => State == ScalarState.Value;

    /// <summary>Gets the converted scalar value.</summary>
    /// <exception cref="InvalidOperationException">There was no row or the first cell contained database NULL.</exception>
    public T Value => State switch
    {
      ScalarState.Value => _value,
      ScalarState.DbNull => throw new InvalidOperationException("The scalar value is database NULL."),
      _ => throw new InvalidOperationException("The query returned no rows.")
    };

    internal ScalarValue(ScalarState state, T value)
    {
      State = state;
      _value = value;
    }
  }
}
