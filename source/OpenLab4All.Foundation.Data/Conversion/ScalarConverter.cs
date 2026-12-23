using System;
using System.Globalization;

namespace OpenLab4All.Foundation.Data.Conversion
{
  /// <summary>Converts ADO.NET scalar results using invariant culture.</summary>
  public static class ScalarConverter
  {
    /// <summary>Converts a required scalar, even when the requested type is nullable.</summary>
    /// <typeparam name="T">The target CLR type.</typeparam>
    /// <param name="value">The raw scalar. A null reference means no row. DBNull.Value means database NULL.</param>
    /// <returns>The converted value.</returns>
    /// <exception cref="InvalidCastException">The conversion is unsupported or would discard a fractional part.</exception>
    /// <exception cref="FormatException">The input format is invalid for the requested type.</exception>
    /// <exception cref="OverflowException">The input exceeds the supported range.</exception>
    /// <exception cref="ArgumentException">The enum name or GUID byte array is invalid.</exception>
    /// <exception cref="InvalidOperationException">There was no row or the first cell contained database NULL.</exception>
    public static T ConvertRequired<T>(object? value)
      => ConvertOptional<T>(value).Value;

    /// <summary>Converts a present value and preserves both absence states.</summary>
    /// <typeparam name="T">The target CLR type.</typeparam>
    /// <param name="value">The raw scalar. A null reference means no row. DBNull.Value means database NULL.</param>
    /// <returns>A scalar with the corresponding state.</returns>
    /// <exception cref="InvalidCastException">The conversion is unsupported or would discard a fractional part.</exception>
    /// <exception cref="FormatException">The input format is invalid for the requested type.</exception>
    /// <exception cref="OverflowException">The input exceeds the supported range.</exception>
    /// <exception cref="ArgumentException">The enum name or GUID byte array is invalid.</exception>
    public static ScalarValue<T> ConvertOptional<T>(object? value)
    {
      if (value == null)
        return default;
      if (value == DBNull.Value)
        return new ScalarValue<T>(ScalarState.DbNull, default!);

      T result = value is T typed
        ? typed
        : (T)ConvertTo(value, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T));
      return new ScalarValue<T>(ScalarState.Value, result);
    }

    private static object ConvertTo(object value, Type target)
    {
      var culture = CultureInfo.InvariantCulture;
      if (target == typeof(Guid))
        return value is byte[] bytes ? new Guid(bytes) : Guid.Parse((string)value);
      if (target == typeof(DateTimeOffset) && value is string timestamp)
        return DateTimeOffset.Parse(timestamp, culture, DateTimeStyles.AssumeUniversal);
      if (target == typeof(DateTime) && value is string date)
        return DateTime.Parse(date, culture, DateTimeStyles.RoundtripKind);
      if (target == typeof(TimeSpan) && value is string duration)
        return TimeSpan.Parse(duration, culture);
      if (target == typeof(string))
        return Convert.ToString(value, culture)!;

      if (target.IsEnum)
      {
        if (value is string name)
          return Enum.Parse(target, name, ignoreCase: true);
        return Enum.ToObject(target, ConvertTo(value, Enum.GetUnderlyingType(target)));
      }

      if (target == typeof(bool))
      {
        if (value is string text && bool.TryParse(text, out bool flag))
          return flag;
        if (value is string number)
          value = decimal.Parse(number, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, culture);
        if (!IsFractional(value))
        {
          var numeric = Convert.ToDecimal(value, culture);
          if (numeric == 0 || numeric == 1)
            return numeric == 1;
        }
        throw new InvalidCastException("A numeric Boolean must be zero or one.");
      }

      var code = Type.GetTypeCode(target);
      if (code >= TypeCode.SByte && code <= TypeCode.UInt64 && IsFractional(value))
        throw new InvalidCastException("A fractional value cannot be converted to an integer.");

      if (target == typeof(decimal) && value is string amount)
        return decimal.Parse(amount, NumberStyles.Float, culture);
      if (target == typeof(double) || target == typeof(float))
      {
        var converted = value is string input
          ? double.Parse(input, NumberStyles.Float, culture)
          : Convert.ToDouble(value, culture);
        if (double.IsInfinity(converted) || (target == typeof(float) && float.IsInfinity((float)converted)))
          throw new OverflowException("The scalar value is outside the target range.");
        if (target == typeof(float))
          return (float)converted;
        return converted;
      }
      return Convert.ChangeType(value, target, culture);
    }

    private static bool IsFractional(object value)
    {
      return value switch
      {
        decimal number => number != decimal.Truncate(number),
        double number => number != Math.Truncate(number),
        float number => number != Math.Truncate(number),
        _ => false
      };
    }
  }
}
