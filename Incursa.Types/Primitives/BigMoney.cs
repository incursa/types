// Copyright (c) Samuel McAravey
// Licensed under the Apache License, Version 2.0 (the "License");

using System.Globalization;
using System.Numerics;

namespace Incursa;

/// <summary>Finalized arbitrary-precision money stored as a signed count of currency minor units.</summary>
[JsonConverter(typeof(BigMoneyJsonConverter))]
public readonly struct BigMoney : IEquatable<BigMoney>, IComparable<BigMoney>, IComparable
{
    public const int MaximumSupportedScale = MoneyContract.MaximumSupportedScale;
    private readonly BigInteger minorUnits;
    private readonly CurrencyCode currency;

    private BigMoney(BigInteger minorUnits, CurrencyCode currency)
    {
        MoneyContract.ValidateCurrency(currency);
        this.minorUnits = minorUnits;
        this.currency = currency;
    }

    public bool IsValid => currency != default;
    public CurrencyCode Currency => IsValid ? currency : throw InvalidDefault();
    public BigInteger MinorUnits { get { EnsureValid(); return minorUnits; } }
    public int Scale => Currency.MinorUnit;

    public static BigMoney FromMinorUnits(BigInteger minorUnits, CurrencyCode currency) => new(minorUnits, currency);

    public static BigMoney FromDecimal(decimal value, CurrencyCode currency, BigDecimalRoundingMode roundingMode) =>
        FromBigDecimal(BigDecimal.FromDecimalExact(value), currency, roundingMode);

    public static BigMoney FromDecimalExact(decimal value, CurrencyCode currency) =>
        FromBigDecimalExact(BigDecimal.FromDecimalExact(value), currency);

    public static BigMoney FromBigDecimal(BigDecimal value, CurrencyCode currency, BigDecimalRoundingMode roundingMode) =>
        new(MoneyContract.FinalizeMinorUnits(value, currency, roundingMode), currency);

    public static BigMoney FromBigDecimalExact(BigDecimal value, CurrencyCode currency) =>
        new(MoneyContract.FinalizeMinorUnitsExact(value, currency), currency);

    public BigDecimal ToBigDecimalExact()
    {
        EnsureValid();
        return MoneyContract.ToBigDecimal(minorUnits, currency);
    }

    public decimal ToDecimalExact() => ToBigDecimalExact().ToDecimalExact();

    public BigMoney MultiplyAndFinalize(BigDecimal multiplier, BigDecimalRoundingMode roundingMode)
    {
        EnsureValid();
        return FromBigDecimal(ToBigDecimalExact() * multiplier, currency, roundingMode);
    }

    public BigMoney DivideAndFinalize(BigDecimal divisor, BigDecimalRoundingMode roundingMode)
    {
        EnsureValid();
        MoneyContract.ValidateRoundingMode(roundingMode);
        BigDecimal finalized = ToBigDecimalExact().DivideRounded(divisor, currency.MinorUnit, roundingMode);
        return FromBigDecimalExact(finalized, currency);
    }

    public static BigMoney Sum(IEnumerable<BigMoney> values, CurrencyCode currency)
    {
        CompatGuard.ThrowIfNull(values);
        MoneyContract.ValidateCurrency(currency);
        BigInteger total = BigInteger.Zero;
        foreach (BigMoney value in values)
        {
            value.EnsureCompatible(currency);
            total += value.minorUnits;
        }

        return new BigMoney(total, currency);
    }

    public static BigMoney ParseCanonical(string text)
    {
        CompatGuard.ThrowIfNull(text);
        if (!MoneyContract.TrySplitCanonical(text, out CurrencyCode parsedCurrency, out BigDecimal exact))
        {
            throw new FormatException("BigMoney canonical text must use strict invariant 'CCC amount' form.");
        }

        BigMoney result;
        try { result = FromBigDecimalExact(exact, parsedCurrency); }
        catch (InvalidOperationException exception)
        { throw new FormatException("BigMoney canonical amount is not exact at the currency scale.", exception); }

        if (!string.Equals(result.ToString(), text, StringComparison.Ordinal))
        {
            throw new FormatException("BigMoney canonical text is not normalized.");
        }

        return result;
    }

    public static bool TryParseCanonical([NotNullWhen(true)] string? text, out BigMoney result)
    {
        try { result = ParseCanonical(text!); return true; }
        catch (Exception exception) when (exception is ArgumentNullException or FormatException or OverflowException or ArgumentException)
        { result = default; return false; }
    }

    public static BigMoney ParseLocalized(string text, CurrencyCode currency, CultureInfo culture, BigDecimalRoundingMode roundingMode)
    {
        CompatGuard.ThrowIfNull(text);
        CompatGuard.ThrowIfNull(culture);
        return FromBigDecimal(MoneyContract.ParseLocalizedAmount(text, culture), currency, roundingMode);
    }

    public string ToLocalizedString(CultureInfo culture)
    {
        CompatGuard.ThrowIfNull(culture);
        return MoneyContract.FormatLocalizedAmount(minorUnits, Scale, culture);
    }

    public override string ToString()
    {
        EnsureValid();
        return string.Concat(currency.Code, " ", MoneyContract.FormatInvariantAmount(minorUnits, currency.MinorUnit));
    }

    public bool Equals(BigMoney other) => minorUnits == other.minorUnits && currency == other.currency;
    public override bool Equals(object? obj) => obj is BigMoney other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(minorUnits, currency);

    public int CompareTo(BigMoney other)
    { EnsureCompatible(other); return minorUnits.CompareTo(other.minorUnits); }

    public int CompareTo(object? obj) => obj is BigMoney other
        ? CompareTo(other)
        : throw new ArgumentException($"Object must be of type {nameof(BigMoney)}.", nameof(obj));

    public static BigMoney operator +(BigMoney left, BigMoney right)
    { left.EnsureCompatible(right); return new BigMoney(left.minorUnits + right.minorUnits, left.currency); }

    public static BigMoney operator -(BigMoney left, BigMoney right)
    { left.EnsureCompatible(right); return new BigMoney(left.minorUnits - right.minorUnits, left.currency); }

    public static BigMoney operator -(BigMoney value)
    { value.EnsureValid(); return new BigMoney(-value.minorUnits, value.currency); }

    public static BigMoney operator +(BigMoney value)
    { value.EnsureValid(); return value; }

    public static explicit operator Money(BigMoney value)
    { value.EnsureValid(); return Money.FromMinorUnits(checked((long)value.minorUnits), value.currency); }

#if NET7_0_OR_GREATER
    public static explicit operator Money128(BigMoney value)
    { value.EnsureValid(); return Money128.FromMinorUnits(checked((Int128)value.minorUnits), value.currency); }
#endif

    public static bool operator ==(BigMoney left, BigMoney right) => left.Equals(right);
    public static bool operator !=(BigMoney left, BigMoney right) => !left.Equals(right);
    public static bool operator <(BigMoney left, BigMoney right) => left.CompareTo(right) < 0;
    public static bool operator <=(BigMoney left, BigMoney right) => left.CompareTo(right) <= 0;
    public static bool operator >(BigMoney left, BigMoney right) => left.CompareTo(right) > 0;
    public static bool operator >=(BigMoney left, BigMoney right) => left.CompareTo(right) >= 0;

    private void EnsureValid()
    { if (!IsValid) throw InvalidDefault(); }

    private void EnsureCompatible(BigMoney other)
    { EnsureValid(); other.EnsureValid(); EnsureCompatible(other.currency); }

    private void EnsureCompatible(CurrencyCode expectedCurrency)
    {
        EnsureValid();
        if (currency != expectedCurrency)
        {
            throw new InvalidOperationException($"Mixed-currency monetary operations are not allowed: {currency.Code} and {expectedCurrency.Code}.");
        }
    }

    private static InvalidOperationException InvalidDefault() =>
        new("The default BigMoney value is invalid because it has no currency.");

    public sealed class BigMoneyJsonConverter : JsonConverter<BigMoney>
    {
        public override BigMoney Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (!MoneyContract.TryReadJson(ref reader, out string amount, out CurrencyCode currency))
            {
                throw new JsonException("BigMoney JSON requires string amount and currency properties.");
            }

            try { return ParseCanonical(string.Concat(currency.Code, " ", amount)); }
            catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentException)
            { throw new JsonException("BigMoney JSON is not a valid lossless canonical value.", exception); }
        }

        public override void Write(Utf8JsonWriter writer, BigMoney value, JsonSerializerOptions options)
        { value.EnsureValid(); MoneyContract.WriteJson(writer, value.minorUnits, value.currency); }
    }
}
