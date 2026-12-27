namespace Meshmakers.Common.Shared;

/// <summary>
///     Number conversions and rounding that behave as .NET 10 and earlier did.
/// </summary>
/// <remarks>
///     .NET 11 changed two framework operations whose results reach stored and displayed numbers:
///     <list type="bullet">
///         <item>
///             <c>Math.Round(double, int, MidpointRounding)</c> used to scale by 10^n, round and scale back
///             (<c>Math.cs</c> of dotnet/runtime v10.0.0, lines 1393-1407). It now rounds the exact binary value
///             (v11.0.1, lines 1404-1438), so 2.675 rounds to 2.67 and no longer to 2.68.
///         </item>
///         <item>
///             <c>(decimal)double</c>, <c>(decimal)float</c> and <c>Convert.ToDecimal(double)</c> used to scale the
///             value to a 15 (7) digit integer in double arithmetic, round it half to even and drop trailing zeros
///             (<c>Decimal.DecCalc.cs</c> v10.0.0, <c>VarDecFromR8</c> and <c>VarDecFromR4</c>). They now convert
///             the exact binary value (v11.0.1, lines 1563-1581), so 0.2 becomes 0.2000000000000000111.
///         </item>
///     </list>
///     Product code that must give the same numbers as before uses these helpers instead.
///     <para>
///         The conversion code is derived from dotnet/runtime, tag v10.0.0,
///         <c>src/libraries/System.Private.CoreLib/src/System/Decimal.DecCalc.cs</c>.
///         Copyright (c) .NET Foundation and Contributors. The .NET Foundation licenses that file to us under the
///         MIT license (https://github.com/dotnet/runtime/blob/v10.0.0/LICENSE.TXT). Changes: the result is built
///         with checked integer arithmetic instead of the internal <c>DecCalc</c> struct, the trailing zeros are
///         removed in a loop (same result as the staged division of the original), and the SSE4.1 branch and its
///         fallback are replaced by <see cref="Math.Round(double, MidpointRounding)" />, which rounds half to even
///         in both.
///     </para>
/// </remarks>
public static class LegacyNumeric
{
    /// <summary>Largest number of decimal places the rounding of .NET 10 and earlier accepted.</summary>
    public const int MaxRoundDigits = 15;

    /// <summary>Values at or above this magnitude have no fractional digits left to round.</summary>
    private const double RoundLimit = 1e16;

    private const int DecimalScaleMax = 28;

    private static readonly double[] DoublePowers10 =
    {
        1, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 1e10, 1e11, 1e12, 1e13, 1e14, 1e15, 1e16, 1e17, 1e18, 1e19,
        1e20, 1e21, 1e22, 1e23, 1e24, 1e25, 1e26, 1e27, 1e28, 1e29, 1e30, 1e31, 1e32, 1e33, 1e34, 1e35, 1e36, 1e37,
        1e38, 1e39, 1e40, 1e41, 1e42, 1e43
    };

    private static readonly double[] Power10 =
    {
        1e0, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 1e10, 1e11, 1e12, 1e13, 1e14, 1e15
    };

    private const int MaxMidpointRoundingMode = 4;

    /// <summary>
    ///     Rounds <paramref name="value" /> to <paramref name="digits" /> decimal places as <c>Math.Round(double, int,
    ///     MidpointRounding)</c> did in .NET 10: scale by 10^digits, round, scale back. NaN, infinity and values of
    ///     1e16 or more are returned unchanged.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="digits" /> is below 0 or above <see cref="MaxRoundDigits" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="mode" /> is not a defined rounding mode.</exception>
    public static double Round(double value, int digits, MidpointRounding mode = MidpointRounding.ToEven)
    {
        if ((uint)digits > MaxRoundDigits)
        {
            throw new ArgumentOutOfRangeException(nameof(digits), digits,
                $"The number of decimal places must be between 0 and {MaxRoundDigits}.");
        }

        // MidpointRounding.ToPositiveInfinity (4) does not exist in the netstandard2.0 build; the highest defined
        // value of the runtime the package runs on (net11.0) is 4.
        if ((int)mode < (int)MidpointRounding.ToEven || (int)mode > MaxMidpointRoundingMode)
        {
            throw new ArgumentException($"The value '{mode}' is not a valid MidpointRounding.", nameof(mode));
        }

        if (Math.Abs(value) < RoundLimit)
        {
            var power10 = Power10[digits];
            value = Math.Round(value * power10, mode) / power10;
        }

        return value;
    }

    /// <summary>
    ///     Converts a double to decimal as <c>(decimal)double</c> did in .NET 10: the value is scaled in double
    ///     arithmetic to a 15-digit integer, rounded half to even and the trailing zeros are removed
    ///     (port of <c>VarDecFromR8</c>, see the remarks of the class).
    /// </summary>
    /// <exception cref="OverflowException">The value is NaN, infinite or outside the decimal range.</exception>
    public static decimal ToDecimal(double value)
    {
        const uint doubleBias = 1022;
        var exp = (int)(((uint)((ulong)BitConverter.DoubleToInt64Bits(value) >> 52) & 0x7FFu) - doubleBias);
        if (exp < -94)
        {
            return 0m;
        }

        if (exp > 96)
        {
            throw new OverflowException("Value was either too large or too small for a Decimal.");
        }

        var negative = false;
        if (value < 0)
        {
            value = -value;
            negative = true;
        }

        var dbl = value;
        var power = 14 - ((exp * 19728) >> 16);
        if (power >= 0)
        {
            if (power > DecimalScaleMax)
            {
                power = DecimalScaleMax;
            }

            dbl *= DoublePowers10[power];
        }
        else if (power != -1 || dbl >= 1E15)
        {
            dbl /= DoublePowers10[-power];
        }
        else
        {
            power = 0;
        }

        if (dbl < 1E14 && power < DecimalScaleMax)
        {
            dbl *= 10;
            power++;
        }

        var mant = (ulong)(long)Math.Round(dbl, MidpointRounding.ToEven);
        return BuildDecimal(mant, power, negative, 14);
    }

    /// <summary>
    ///     Converts a float to decimal as <c>(decimal)float</c> did in .NET 10: the value is scaled to a 7-digit
    ///     integer, rounded half to even and the trailing zeros are removed (port of <c>VarDecFromR4</c>).
    /// </summary>
    /// <exception cref="OverflowException">The value is NaN, infinite or outside the decimal range.</exception>
    public static decimal ToDecimal(float value)
    {
        const uint singleBias = 126;
        var exp = (int)((byte)((uint)BitConverter.ToInt32(BitConverter.GetBytes(value), 0) >> 23) - singleBias);
        if (exp < -94)
        {
            return 0m;
        }

        if (exp > 96)
        {
            throw new OverflowException("Value was either too large or too small for a Decimal.");
        }

        var negative = false;
        if (value < 0)
        {
            value = -value;
            negative = true;
        }

        double dbl = value;
        var power = 6 - ((exp * 19728) >> 16);
        if (power >= 0)
        {
            if (power > DecimalScaleMax)
            {
                power = DecimalScaleMax;
            }

            dbl *= DoublePowers10[power];
        }
        else if (power != -1 || dbl >= 1E7)
        {
            dbl /= DoublePowers10[-power];
        }
        else
        {
            power = 0;
        }

        if (dbl < 1E6 && power < DecimalScaleMax)
        {
            dbl *= 10;
            power++;
        }

        var mant = (uint)(int)Math.Round(dbl, MidpointRounding.ToEven);
        return BuildDecimal(mant, power, negative, 6);
    }

    /// <summary>
    ///     Drop-in for <c>Convert.ToDecimal(object, IFormatProvider)</c> that converts a boxed <see cref="double" />
    ///     or <see cref="float" /> as .NET 10 did (15 or 7 significant digits); every other type goes through
    ///     <see cref="Convert.ToDecimal(object, IFormatProvider)" /> unchanged.
    /// </summary>
    /// <exception cref="OverflowException">The value does not fit into a decimal.</exception>
    public static decimal ToDecimal(object? value, IFormatProvider? provider) =>
        value switch
        {
            double d => ToDecimal(d),
            float f => ToDecimal(f),
            _ => Convert.ToDecimal(value, provider)
        };

    private static decimal BuildDecimal(ulong mant, int power, bool negative, int maxTrailingZeros)
    {
        if (mant == 0)
        {
            return 0m;
        }

        if (power < 0)
        {
            // mant * 10^-power with scale 0; the multiplication throws OverflowException when 96 bits do not fit,
            // as the framework did.
            var big = (decimal)mant;
            for (var i = 0; i < -power; i++)
            {
                big *= 10;
            }

            return negative ? -big : big;
        }

        // Remove trailing zeros, at most as many as the scale holds and the digits allow (15 or 7 digits).
        var remove = Math.Min(power, maxTrailingZeros);
        while (remove > 0 && mant % 10 == 0)
        {
            mant /= 10;
            power--;
            remove--;
        }

        return new decimal((int)(uint)mant, (int)(uint)(mant >> 32), 0, negative, (byte)power);
    }
}
