using System.Runtime.CompilerServices;
using System.Diagnostics.CodeAnalysis;

namespace Incursa;

internal static class CompatGuard
{
    public static void ThrowIfNull([NotNull] object? argument, [CallerArgumentExpression(nameof(argument))] string? paramName = null)
    {
        if (argument is null)
        {
            throw new ArgumentNullException(paramName);
        }
    }

    public static void ThrowIfNullOrWhiteSpace([NotNull] string? argument, [CallerArgumentExpression(nameof(argument))] string? paramName = null)
    {
        if (string.IsNullOrWhiteSpace(argument))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", paramName);
        }
    }

    public static void ThrowIfNegative(int value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (value < 0) throw new ArgumentOutOfRangeException(paramName);
    }

    public static void ThrowIfNegativeOrZero(int value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (value <= 0) throw new ArgumentOutOfRangeException(paramName);
    }

    public static void ThrowIfLessThan(int value, int other, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (value < other) throw new ArgumentOutOfRangeException(paramName);
    }

    public static void ThrowIfGreaterThan(int value, int other, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (value > other) throw new ArgumentOutOfRangeException(paramName);
    }

    public static void ThrowIfGreaterThanOrEqual(int value, int other, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (value >= other) throw new ArgumentOutOfRangeException(paramName);
    }

    public static void ThrowIfGreaterThanOrEqual(long value, long other, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (value >= other) throw new ArgumentOutOfRangeException(paramName);
    }
}
