using System.Globalization;
using Meshmakers.Common.Shared;
using Xunit;

namespace Meshmakers.Common.SharedTests;

public class LegacyNumericTests
{
    [Theory]
    [InlineData(2.675, 2, 2.68)]
    [InlineData(-2.675, 2, -2.68)]
    [InlineData(1.005, 2, 1.0)]
    [InlineData(0.005, 2, 0.0)]
    [InlineData(2.665, 2, 2.66)]
    [InlineData(0.12345, 4, 0.1234)]
    [InlineData(0.075, 2, 0.08)]
    [InlineData(2.5, 0, 2.0)]
    [InlineData(3.5, 0, 4.0)]
    [InlineData(-2.5, 0, -2.0)]
    [InlineData(1.5, 15, 1.5)]
    [InlineData(123456.789, 15, 123456.78900000002)] // scaling by 1e15 and back is not exact, as in .NET 10
    [InlineData(0.0, 6, 0.0)]
    public void Round_Default_ScalesThenRoundsToEven(double value, int digits, double expected) =>
        Assert.Equal(expected, LegacyNumeric.Round(value, digits));

    [Theory]
    [InlineData(2.675, 2, 2.68)]
    [InlineData(-2.675, 2, -2.68)]
    [InlineData(1.0000005, 0, 1.0)]
    [InlineData(2.5, 0, 3.0)]
    [InlineData(-2.5, 0, -3.0)]
    public void Round_AwayFromZero_ScalesThenRoundsAwayFromZero(double value, int digits, double expected) =>
        Assert.Equal(expected, LegacyNumeric.Round(value, digits, MidpointRounding.AwayFromZero));

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(1e16)]
    [InlineData(-1.5e300)]
    public void Round_NonFiniteOrHuge_IsReturnedUnchanged(double value) =>
        Assert.Equal(value, LegacyNumeric.Round(value, 2));

    [Theory]
    [InlineData(-1)]
    [InlineData(16)]
    public void Round_DigitsOutsideRange_Throws(int digits) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => LegacyNumeric.Round(1.5, digits));

    [Theory]
    [InlineData(1.23, "1.23")]
    [InlineData(0.1, "0.1")]
    [InlineData(0.2, "0.2")]
    [InlineData(0.3, "0.3")]
    [InlineData(0.075, "0.075")]
    [InlineData(2.675, "2.675")]
    [InlineData(-1.005, "-1.005")]
    [InlineData(1234567890123456789.0, "1234567890123460000")]
    [InlineData(0.0, "0")]
    public void ToDecimal_Double_KeepsFifteenSignificantDigits(double value, string expected) =>
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), LegacyNumeric.ToDecimal(value));

    [Theory]
    [InlineData(1.1f, "1.1")]
    [InlineData(0.075f, "0.075")]
    [InlineData(-2.675f, "-2.675")]
    public void ToDecimal_Float_KeepsSevenSignificantDigits(float value, string expected) =>
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), LegacyNumeric.ToDecimal(value));

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(1e29)]
    [InlineData(-1e29)]
    public void ToDecimal_Double_OutsideDecimalRange_ThrowsOverflow(double value) =>
        Assert.Throws<OverflowException>(() => LegacyNumeric.ToDecimal(value));

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void ToDecimal_Float_NonFinite_ThrowsOverflow(float value) =>
        Assert.Throws<OverflowException>(() => LegacyNumeric.ToDecimal(value));

    [Fact]
    public void ToDecimal_Object_BoxedDoubleAndFloatKeepTheLegacyDigits()
    {
        Assert.Equal(1.23m, LegacyNumeric.ToDecimal((object)1.23d, CultureInfo.InvariantCulture));
        Assert.Equal(2.675m, LegacyNumeric.ToDecimal((object)2.675d, CultureInfo.InvariantCulture));
        Assert.Equal(1.1m, LegacyNumeric.ToDecimal((object)1.1f, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ToDecimal_Object_OtherTypesGoThroughConvert()
    {
        Assert.Equal(7m, LegacyNumeric.ToDecimal((object)7, CultureInfo.InvariantCulture));
        Assert.Equal(0.1m, LegacyNumeric.ToDecimal((object)0.1m, CultureInfo.InvariantCulture));
        Assert.Equal(12.5m, LegacyNumeric.ToDecimal("12.5", CultureInfo.InvariantCulture));
        Assert.Equal(0m, LegacyNumeric.ToDecimal(null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ToDecimal_Object_DoubleOutsideDecimalRange_ThrowsOverflow() =>
        Assert.Throws<OverflowException>(() => LegacyNumeric.ToDecimal((object)1e29d, CultureInfo.InvariantCulture));

    [Fact]
    public void ToDecimal_TinyValue_BecomesZero() =>
        Assert.Equal(0m, LegacyNumeric.ToDecimal(1e-30));
}
