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

    // Expected values below are derived by hand from the .NET 10 algorithm (VarDecFromR8/R4: scale to a 15 (7) digit
    // integer in double arithmetic, round half to even, drop trailing zeros); no .NET 10 host was available to capture
    // them. The scale is compared through the text, because decimal equality ignores it.
    [Theory]
    // x * 1e15 lands exactly on N + 0.5 in double arithmetic; half to even decides, not the exact binary value
    [InlineData(0.1000000000000005, "0.1")]
    [InlineData(0.1000000000000015, "0.100000000000002")]
    [InlineData(0.1000000000000025, "0.100000000000002")]
    [InlineData(123456789012345678.0, "123456789012346000")]
    [InlineData(1234567890123456789.0, "1234567890123460000")]
    [InlineData(0.5, "0.5")]
    [InlineData(100.0, "100")]
    [InlineData(0.125, "0.125")]
    [InlineData(-2.675, "-2.675")]
    [InlineData(1234.5678, "1234.5678")]
    public void ToDecimal_Double_FollowsTheNet10Algorithm(double value, string expected) =>
        Assert.Equal(expected, LegacyNumeric.ToDecimal(value).ToString(CultureInfo.InvariantCulture));

    [Theory]
    [InlineData(0.075f, "0.075")]
    [InlineData(1.1f, "1.1")]
    [InlineData(-2.675f, "-2.675")]
    [InlineData(16777216f, "16777220")]
    public void ToDecimal_Float_FollowsTheNet10Algorithm(float value, string expected) =>
        Assert.Equal(expected, LegacyNumeric.ToDecimal(value).ToString(CultureInfo.InvariantCulture));

    [Fact]
    public void ToDecimal_NegativeZero_IsPositiveZeroWithoutScale()
    {
        Assert.Equal(new[] { 0, 0, 0, 0 }, decimal.GetBits(LegacyNumeric.ToDecimal(-0.0)));
        Assert.Equal(new[] { 0, 0, 0, 0 }, decimal.GetBits(LegacyNumeric.ToDecimal(0.0)));
    }

    [Fact]
    public void ToDecimal_Double_ValueAtTheScaleLimitKeepsTwentyEightDigitsAtMost()
    {
        var bits = decimal.GetBits(LegacyNumeric.ToDecimal(1.5e-14));
        Assert.Equal("0.000000000000015", LegacyNumeric.ToDecimal(1.5e-14).ToString(CultureInfo.InvariantCulture));
        Assert.InRange((bits[3] >> 16) & 0xFF, 0, 28);
    }

    [Fact]
    public void ToDecimal_Double_RandomValues_StayWithinFifteenDigitsOfTheInput()
    {
        var random = new Random(20261227);
        for (var i = 0; i < 5000; i++)
        {
            var value = (random.NextDouble() - 0.5) * Math.Pow(10, random.Next(-12, 14));
            var result = LegacyNumeric.ToDecimal(value);
            var difference = Math.Abs((double)result - value);
            Assert.True(difference <= Math.Abs(value) * 1e-14 + 1e-28, $"{value:R} -> {result}");
        }
    }

    [Fact]
    public void Round_UndefinedMode_ThrowsEvenWhenTheValueIsTooLargeToRound()
    {
        Assert.Throws<ArgumentException>(() => LegacyNumeric.Round(1e17, 2, (MidpointRounding)99));
        Assert.Throws<ArgumentException>(() => LegacyNumeric.Round(double.NaN, 2, (MidpointRounding)99));
    }
}
