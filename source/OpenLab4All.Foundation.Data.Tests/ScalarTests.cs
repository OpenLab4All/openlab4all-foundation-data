using System.Globalization;
using OpenLab4All.Foundation.Data.Commands;
using OpenLab4All.Foundation.Data.Conversion;

namespace OpenLab4All.Foundation.Data.Tests;

public class ScalarTests
{
  private enum Status : byte { Pending = 1, Approved = 2 }

  [Theory]
  [InlineData(ScalarState.NoRow)]
  [InlineData(ScalarState.DbNull)]
  [InlineData(ScalarState.Value)]
  public async Task RequiredAndOptionalScalars_DistinguishAbsenceNullAndZero(ScalarState expected)
  {
    var provider = new InMemoryProvider
    {
      Scalar = expected switch
      {
        ScalarState.NoRow => null,
        ScalarState.DbNull => DBNull.Value,
        _ => 0L
      }
    };
    var command = DataCommand.Text("read");
    var sync = provider.ExecuteScalarOptional<int>(command);
    var asyncResult = await provider.ExecuteScalarOptionalAsync<int>(command);
    foreach (var result in new[] { sync, asyncResult })
    {
      Assert.True(result.Success);
      Assert.Equal(expected, result.Data.State);
      Assert.Equal(expected == ScalarState.Value, result.Data.HasValue);
      if (result.Data.HasValue)
        Assert.Equal(0, result.Data.Value);
      else
        Assert.Throws<InvalidOperationException>(() => result.Data.Value);
    }

    var required = provider.ExecuteScalar<int>(command);
    var requiredAsync = await provider.ExecuteScalarAsync<int>(command);
    foreach (var result in new[] { required, requiredAsync })
    {
      Assert.Equal(expected == ScalarState.Value, result.Success);
      if (result.Success)
        Assert.Equal(0, result.Data);
      else
        Assert.IsType<InvalidOperationException>(result.Error);
    }
  }

  [Fact]
  public void ScalarConversion_SupportsGuidEnumsNullableAndDateValues()
  {
    var key = Guid.NewGuid();
    Assert.Equal(key, ScalarConverter.ConvertRequired<Guid>(key.ToString()));
    Assert.Equal(key, ScalarConverter.ConvertRequired<Guid?>(key.ToByteArray()));
    Assert.Equal(Status.Approved, ScalarConverter.ConvertRequired<Status>("approved"));
    Assert.Equal(Status.Pending, ScalarConverter.ConvertRequired<Status?>(1L));
    Assert.Equal(5L, ScalarConverter.ConvertRequired<long?>(5));
    Assert.Equal(TimeSpan.FromMinutes(30), ScalarConverter.ConvertRequired<TimeSpan>("00:30:00"));
    var date = ScalarConverter.ConvertRequired<DateTime>("2026-02-03");
    Assert.Equal(new DateTime(2026, 2, 3), date);
    Assert.Equal(DateTimeKind.Unspecified, date.Kind);
    var timestamp = ScalarConverter.ConvertRequired<DateTimeOffset>("2026-02-03T06:00:00-05:00");
    Assert.Equal(TimeSpan.FromHours(-5), timestamp.Offset);
  }

  [Fact]
  public void ScalarConversion_IsInvariant()
  {
    var previous = CultureInfo.CurrentCulture;
    try
    {
      CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
      Assert.Equal(12.34m, ScalarConverter.ConvertRequired<decimal>("12.34"));
      Assert.Equal("1.5", ScalarConverter.ConvertRequired<string>(1.5m));
    }
    finally
    {
      CultureInfo.CurrentCulture = previous;
    }
  }

  [Theory]
  [InlineData("true", true)]
  [InlineData("False", false)]
  [InlineData(1, true)]
  [InlineData(0, false)]
  public void BooleanConversion_OnlyAcceptsBooleanValuesOrZeroAndOne(object raw, bool expected)
    => Assert.Equal(expected, ScalarConverter.ConvertRequired<bool>(raw));

  [Fact]
  public void InvalidConversion_DoesNotTruncateOrSubstituteDefaultValues()
  {
    Assert.Throws<InvalidCastException>(() => ScalarConverter.ConvertRequired<int>(0.5m));
    Assert.Throws<InvalidCastException>(() => ScalarConverter.ConvertRequired<bool>(2));
    Assert.Throws<OverflowException>(() => ScalarConverter.ConvertRequired<byte>(256));
    Assert.Throws<OverflowException>(() => ScalarConverter.ConvertRequired<Status>(300));
    Assert.Throws<FormatException>(() => ScalarConverter.ConvertRequired<Guid>("invalid"));
    var provider = new InMemoryProvider { Scalar = long.MaxValue };
    var result = provider.ExecuteScalarOptional<int>(DataCommand.Text("read"));
    Assert.False(result.Success);
    Assert.IsType<OverflowException>(result.Error);
  }

  [Fact]
  public void NumericConversions_AvoidSilentRoundingAndCultureDependentGrouping()
  {
    Assert.Equal(1.5f, ScalarConverter.ConvertRequired<float>("1.5"));
    Assert.Equal(1.5d, ScalarConverter.ConvertRequired<double>(1.5m));
    Assert.Equal(2, ScalarConverter.ConvertRequired<int>(2f));
    Assert.True(ScalarConverter.ConvertRequired<bool>("1"));
    Assert.False(ScalarConverter.ConvertRequired<bool>("0"));
    Assert.Throws<OverflowException>(() => ScalarConverter.ConvertRequired<float>(double.MaxValue));
    Assert.Throws<FormatException>(() => ScalarConverter.ConvertRequired<decimal>("1,25"));
    Assert.Throws<InvalidCastException>(() => ScalarConverter.ConvertRequired<int>(1e-40d));
    Assert.Throws<InvalidCastException>(() => ScalarConverter.ConvertRequired<int>(0.25f));
    Assert.Throws<InvalidCastException>(() => ScalarConverter.ConvertRequired<bool>(1.0000000000000002d));
  }
}
