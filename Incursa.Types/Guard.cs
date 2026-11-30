namespace CommunityToolkit.Diagnostics;

using System.Diagnostics.CodeAnalysis;

internal static class Guard
{
    public static void IsNotNullOrWhiteSpace([NotNull] string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", nameof(value));
        }
    }
}
