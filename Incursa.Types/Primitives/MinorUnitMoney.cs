// Copyright (c) Samuel McAravey
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System.Globalization;
using System.Numerics;

#nullable enable

namespace Incursa;

/// <summary>
/// Provisional finalized monetary value represented as a checked signed count
/// of the currency's minor units.
/// </summary>
/// <remarks>
/// This proving type is intentionally parallel to <see cref="Money"/>. It is
/// not an arbitrary-precision calculation accumulator and does not perform
/// exchange, allocation, tax, cash-increment, or other business-policy work.
/// </remarks>
[JsonConverter(typeof(MinorUnitMoneyJsonConverter))]
public readonly struct MinorUnitMoney : IEquatable<MinorUnitMoney>, IComparable<MinorUnitMoney>, IComparable
{
    /// <summary>
    /// Gets the greatest currency minor-unit scale accepted by this proving
    /// contract. The current canonical ISO catalog uses scales from zero
    /// through four.
    /// </summary>
    public const int MaximumSupportedScale = 4;

    private readonly long minorUnits;
    private readonly CurrencyCode currency;

    private MinorUnitMoney(long minorUnits, CurrencyCode currency)
    {
        ValidateCurrency(currency);
        this.minorUnits = minorUnits;
        this.currency = currency;
    }

    /// <summary>Gets whether this value has a defined currency and is valid.</summary>
    public bool IsValid => currency != default;

    /// <summary>Gets the currency, throwing when this is <c>default</c>.</summary>
    public CurrencyCode Currency => IsValid
        ? currency
        : throw new InvalidOperationException("The default MinorUnitMoney value is invalid because it has no currency.");

    /// <summary>Gets the finalized signed count of currency minor units.</summary>
    public long MinorUnits
    {
        get
        {
            EnsureValid();
            return minorUnits;
        }
    }

    /// <summary>Gets the currency-defined scale of this finalized value.</summary>
    public int Scale => Currency.MinorUnit;

    /// <summary>Creates a finalized value from an exact minor-unit count.</summary>
    public static MinorUnitMoney FromMinorUnits(long minorUnits, CurrencyCode currency) =>
        new(minorUnits, currency);

    /// <summary>
    /// Creates a finalized value from a native decimal using an explicit
    /// rounding policy.
    /// </summary>
    public static MinorUnitMoney FromDecimal(
        decimal value,
        CurrencyCode currency,
        BigDecimalRoundingMode roundingMode) =>
        FromBigDecimal(BigDecimal.FromDecimalExact(value), currency, roundingMode);

    /// <summary>
    /// Creates a finalized value only when the native decimal is already
    /// exactly representable at the currency's minor-unit scale.
    /// </summary>
    public static MinorUnitMoney FromDecimalExact(decimal value, CurrencyCode currency) =>
        FromBigDecimalExact(BigDecimal.FromDecimalExact(value), currency);

    /// <summary>
    /// Finalizes an exact widened value using an explicit rounding policy.
    /// </summary>
    public static MinorUnitMoney FromBigDecimal(
        BigDecimal value,
        CurrencyCode currency,
        BigDecimalRoundingMode roundingMode)
    {
        ValidateCurrency(currency);
        ValidateRoundingMode(roundingMode);
        BigDecimal quantized = value.Quantize(currency.MinorUnit, roundingMode);
        return new MinorUnitMoney(ToMinorUnits(quantized, currency.MinorUnit), currency);
    }

    /// <summary>
    /// Finalizes an exact widened value only when no rounding is required.
    /// </summary>
    public static MinorUnitMoney FromBigDecimalExact(BigDecimal value, CurrencyCode currency)
    {
        ValidateCurrency(currency);
        BigDecimal quantized = value.Quantize(currency.MinorUnit, BigDecimalRoundingMode.TowardZero);
        if (quantized != value)
        {
            throw new InvalidOperationException(
                $"The value is not exactly representable at currency scale {currency.MinorUnit}.");
        }

        return new MinorUnitMoney(ToMinorUnits(quantized, currency.MinorUnit), currency);
    }

    /// <summary>Returns the exact widened decimal value.</summary>
    public BigDecimal ToBigDecimalExact()
    {
        EnsureValid();
        return new BigDecimal(minorUnits, -currency.MinorUnit);
    }

    /// <summary>Returns the exact native decimal value.</summary>
    public decimal ToDecimalExact() => ToBigDecimalExact().ToDecimalExact();

    /// <summary>
    /// Multiplies through an exact widened intermediate and finalizes once
    /// with the selected rounding policy.
    /// </summary>
    public MinorUnitMoney MultiplyAndFinalize(BigDecimal multiplier, BigDecimalRoundingMode roundingMode)
    {
        EnsureValid();
        return FromBigDecimal(ToBigDecimalExact() * multiplier, currency, roundingMode);
    }

    /// <summary>
    /// Divides using an exact widened input and rounds only at the currency
    /// finalization scale.
    /// </summary>
    public MinorUnitMoney DivideAndFinalize(BigDecimal divisor, BigDecimalRoundingMode roundingMode)
    {
        EnsureValid();
        ValidateRoundingMode(roundingMode);
        BigDecimal finalized = ToBigDecimalExact().DivideRounded(divisor, currency.MinorUnit, roundingMode);
        return FromBigDecimalExact(finalized, currency);
    }

    /// <summary>
    /// Sums values through a widened integer accumulator so intermediate
    /// cancellation cannot cause false <see cref="long"/> overflow.
    /// </summary>
    public static MinorUnitMoney Sum(IEnumerable<MinorUnitMoney> values, CurrencyCode currency)
    {
        CompatGuard.ThrowIfNull(values);
        ValidateCurrency(currency);
        BigInteger total = BigInteger.Zero;
        foreach (MinorUnitMoney value in values)
        {
            value.EnsureCompatible(currency);
            total += value.minorUnits;
        }

        return new MinorUnitMoney(checked((long)total), currency);
    }

    /// <summary>Parses the strict canonical form <c>CCC amount</c>.</summary>
    public static MinorUnitMoney ParseCanonical(string text)
    {
        CompatGuard.ThrowIfNull(text);
        if (text.Length < 5 || text[3] != ' ' || !CurrencyCode.TryParse(text.Substring(0, 3), out CurrencyCode parsedCurrency))
        {
            throw new FormatException("MinorUnitMoney canonical text must use 'CCC amount'.");
        }

        string amount = text.Substring(4);
        if (!BigDecimal.TryParse(amount, out BigDecimal exact))
        {
            throw new FormatException("MinorUnitMoney canonical amount must be strict invariant decimal text.");
        }

        MinorUnitMoney result;
        try
        {
            result = FromBigDecimalExact(exact, parsedCurrency);
        }
        catch (InvalidOperationException exception)
        {
            throw new FormatException("MinorUnitMoney canonical amount is not exact at the currency scale.", exception);
        }

        if (!string.Equals(result.ToString(), text, StringComparison.Ordinal))
        {
            throw new FormatException("MinorUnitMoney canonical text is not in its normalized persistence form.");
        }

        return result;
    }

    /// <summary>Attempts to parse the strict canonical persistence form.</summary>
    public static bool TryParseCanonical([NotNullWhen(true)] string? text, out MinorUnitMoney result)
    {
        try
        {
            result = ParseCanonical(text!);
            return true;
        }
        catch (Exception exception) when (exception is ArgumentNullException or FormatException or OverflowException or ArgumentException)
        {
            result = default;
            return false;
        }
    }

    /// <summary>
    /// Parses a localized amount using exactly the supplied culture and
    /// currency, then applies the explicit rounding policy.
    /// </summary>
    public static MinorUnitMoney ParseLocalized(
        string text,
        CurrencyCode currency,
        CultureInfo culture,
        BigDecimalRoundingMode roundingMode)
    {
        CompatGuard.ThrowIfNull(text);
        CompatGuard.ThrowIfNull(culture);
        if (!decimal.TryParse(text, NumberStyles.Number, culture, out decimal value))
        {
            throw new FormatException($"The value is not valid for culture '{culture.Name}'.");
        }

        return FromDecimal(value, currency, roundingMode);
    }

    /// <summary>Formats a display amount using exactly the supplied culture.</summary>
    public string ToLocalizedString(CultureInfo culture)
    {
        CompatGuard.ThrowIfNull(culture);
        return ToDecimalExact().ToString($"N{Scale}", culture);
    }

    /// <summary>Returns the lossless canonical persistence form.</summary>
    public override string ToString()
    {
        EnsureValid();
        return string.Concat(currency.Code, " ", FormatInvariantAmount(minorUnits, currency.MinorUnit));
    }

    /// <inheritdoc/>
    public bool Equals(MinorUnitMoney other) =>
        minorUnits == other.minorUnits && currency == other.currency;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MinorUnitMoney other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(minorUnits, currency);

    /// <inheritdoc/>
    public int CompareTo(MinorUnitMoney other)
    {
        EnsureCompatible(other);
        return minorUnits.CompareTo(other.minorUnits);
    }

    /// <inheritdoc/>
    public int CompareTo(object? obj) => obj is MinorUnitMoney other
        ? CompareTo(other)
        : throw new ArgumentException($"Object must be of type {nameof(MinorUnitMoney)}.", nameof(obj));

    public static MinorUnitMoney operator +(MinorUnitMoney left, MinorUnitMoney right)
    {
        left.EnsureCompatible(right);
        return new MinorUnitMoney(checked(left.minorUnits + right.minorUnits), left.currency);
    }

    public static MinorUnitMoney operator -(MinorUnitMoney left, MinorUnitMoney right)
    {
        left.EnsureCompatible(right);
        return new MinorUnitMoney(checked(left.minorUnits - right.minorUnits), left.currency);
    }

    public static MinorUnitMoney operator -(MinorUnitMoney value)
    {
        value.EnsureValid();
        return new MinorUnitMoney(checked(-value.minorUnits), value.currency);
    }

    public static MinorUnitMoney operator +(MinorUnitMoney value)
    {
        value.EnsureValid();
        return value;
    }

    public static bool operator ==(MinorUnitMoney left, MinorUnitMoney right) => left.Equals(right);

    public static bool operator !=(MinorUnitMoney left, MinorUnitMoney right) => !left.Equals(right);

    public static bool operator <(MinorUnitMoney left, MinorUnitMoney right) => left.CompareTo(right) < 0;

    public static bool operator <=(MinorUnitMoney left, MinorUnitMoney right) => left.CompareTo(right) <= 0;

    public static bool operator >(MinorUnitMoney left, MinorUnitMoney right) => left.CompareTo(right) > 0;

    public static bool operator >=(MinorUnitMoney left, MinorUnitMoney right) => left.CompareTo(right) >= 0;

    private static long ToMinorUnits(BigDecimal quantized, int scale)
    {
        BigDecimal scaled = new(quantized.Coefficient, checked(quantized.Exponent + scale));
        return scaled.ToInt64Exact();
    }

    private static string FormatInvariantAmount(long value, int scale)
    {
        bool negative = value < 0;
        string digits = BigInteger.Abs(new BigInteger(value)).ToString(CultureInfo.InvariantCulture);
        if (scale > 0)
        {
            digits = digits.PadLeft(scale + 1, '0');
            digits = digits.Insert(digits.Length - scale, ".");
        }

        return negative ? "-" + digits : digits;
    }

    private static void ValidateCurrency(CurrencyCode currency)
    {
        if (currency == default)
        {
            throw new ArgumentException("A defined currency is required.", nameof(currency));
        }

        if (currency.MinorUnit < 0 || currency.MinorUnit > MaximumSupportedScale)
        {
            throw new ArgumentOutOfRangeException(
                nameof(currency),
                $"Currency scale {currency.MinorUnit} is outside the supported range 0..{MaximumSupportedScale}.");
        }
    }

    private static void ValidateRoundingMode(BigDecimalRoundingMode roundingMode)
    {
        if (!Enum.IsDefined(typeof(BigDecimalRoundingMode), roundingMode))
        {
            throw new ArgumentOutOfRangeException(nameof(roundingMode));
        }
    }

    private void EnsureValid()
    {
        if (!IsValid)
        {
            throw new InvalidOperationException("The default MinorUnitMoney value is invalid because it has no currency.");
        }
    }

    private void EnsureCompatible(MinorUnitMoney other)
    {
        EnsureValid();
        other.EnsureValid();
        EnsureCompatible(other.currency);
    }

    private void EnsureCompatible(CurrencyCode expectedCurrency)
    {
        EnsureValid();
        if (currency != expectedCurrency)
        {
            throw new InvalidOperationException(
                $"Mixed-currency monetary operations are not allowed: {currency.Code} and {expectedCurrency.Code}.");
        }
    }

    /// <summary>Provides the explicit lossless JSON boundary.</summary>
    public sealed class MinorUnitMoneyJsonConverter : JsonConverter<MinorUnitMoney>
    {
        public override MinorUnitMoney Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException("MinorUnitMoney JSON must be an object containing string amount and currency properties.");
            }

            using JsonDocument document = JsonDocument.ParseValue(ref reader);
            JsonElement root = document.RootElement;
            if (!root.TryGetProperty("amount", out JsonElement amountElement) ||
                amountElement.ValueKind != JsonValueKind.String ||
                !root.TryGetProperty("currency", out JsonElement currencyElement) ||
                currencyElement.ValueKind != JsonValueKind.String)
            {
                throw new JsonException("MinorUnitMoney JSON requires string amount and currency properties.");
            }

            string canonical = string.Concat(currencyElement.GetString(), " ", amountElement.GetString());
            try
            {
                return ParseCanonical(canonical);
            }
            catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentException)
            {
                throw new JsonException("MinorUnitMoney JSON is not a valid lossless canonical value.", exception);
            }
        }

        public override void Write(Utf8JsonWriter writer, MinorUnitMoney value, JsonSerializerOptions options)
        {
            value.EnsureValid();
            writer.WriteStartObject();
            writer.WriteString("amount", FormatInvariantAmount(value.minorUnits, value.currency.MinorUnit));
            writer.WriteString("currency", value.currency.Code);
            writer.WriteEndObject();
        }
    }
}
