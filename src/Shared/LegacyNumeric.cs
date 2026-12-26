using System.Globalization;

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
///             <c>(decimal)double</c> and <c>Convert.ToDecimal(double)</c> used to keep 15 significant digits
///             (<c>Decimal.DecCalc.cs</c> v10.0.0, lines 1744-1747). They now convert the exact binary value
///             (v11.0.1, lines 1563-1581), so 0.2 becomes 0.2000000000000000111.
///         </item>
///     </list>
///     Product code that must give the same numbers as before uses these helpers instead.
/// </remarks>
public static class LegacyNumeric
{
    /// <summary>Largest number of decimal places the rounding of .NET 10 and earlier accepted.</summary>
    public const int MaxRoundDigits = 15;

    /// <summary>Values at or above this magnitude have no fractional digits left to round.</summary>
    private const double RoundLimit = 1e16;

    private static readonly double[] Power10 =
    {
        1e0, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 1e10, 1e11, 1e12, 1e13, 1e14, 1e15
    };

    /// <summary>
    ///     Rounds <paramref name="value" /> to <paramref name="digits" /> decimal places as <c>Math.Round(double, int,
    ///     MidpointRounding)</c> did in .NET 10: scale by 10^digits, round, scale back. NaN, infinity and values of
    ///     1e16 or more are returned unchanged.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="digits" /> is below 0 or above <see cref="MaxRoundDigits" />.
    /// </exception>
    public static double Round(double value, int digits, MidpointRounding mode = MidpointRounding.ToEven)
    {
        if ((uint)digits > MaxRoundDigits)
        {
            throw new ArgumentOutOfRangeException(nameof(digits), digits,
                $"The number of decimal places must be between 0 and {MaxRoundDigits}.");
        }

        if (Math.Abs(value) < RoundLimit)
        {
            var power10 = Power10[digits];
            value = Math.Round(value * power10, mode) / power10;
        }

        return value;
    }

    /// <summary>
    ///     Converts a double to decimal keeping 15 significant digits, as <c>(decimal)double</c> did in .NET 10.
    /// </summary>
    /// <exception cref="OverflowException">The value is NaN, infinite or outside the decimal range.</exception>
    public static decimal ToDecimal(double value)
    {
        if (!IsFinite(value))
        {
            throw new OverflowException("Value was either too large or too small for a Decimal.");
        }

        return decimal.Parse(value.ToString("G15", CultureInfo.InvariantCulture), NumberStyles.Float,
            CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     Converts a float to decimal keeping 7 significant digits, as <c>(decimal)float</c> did in .NET 10.
    /// </summary>
    /// <exception cref="OverflowException">The value is NaN, infinite or outside the decimal range.</exception>
    public static decimal ToDecimal(float value)
    {
        if (!IsFinite(value))
        {
            throw new OverflowException("Value was either too large or too small for a Decimal.");
        }

        return decimal.Parse(value.ToString("G7", CultureInfo.InvariantCulture), NumberStyles.Float,
            CultureInfo.InvariantCulture);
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

    private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
}
