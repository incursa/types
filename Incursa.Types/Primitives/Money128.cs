#if NET7_0_OR_GREATER
// Copyright (c) Samuel McAravey
// Licensed under the Apache License, Version 2.0 (the "License");

using System.Globalization;
using System.Numerics;

namespace Incursa;

/// <summary>Finalized money stored as a checked signed 128-bit count of currency minor units.</summary>
[JsonConverter(typeof(Money128JsonConverter))]
public readonly struct Money128 : IEquatable<Money128>, IComparable<Money128>, IComparable
{
    public const int MaximumSupportedScale = MoneyContract.MaximumSupportedScale;
    private readonly Int128 minorUnits;
    private readonly CurrencyCode currency;

    private Money128(Int128 minorUnits, CurrencyCode currency)
    {
        MoneyContract.ValidateCurrency(currency);
        this.minorUnits = minorUnits;
        this.currency = currency;
    }

    public bool IsValid => currency != default;
    public CurrencyCode Currency => IsValid ? currency : throw InvalidDefault();
    public Int128 MinorUnits { get { EnsureValid(); return minorUnits; } }
    public int Scale => Currency.MinorUnit;

    public static Money128 FromMinorUnits(Int128 minorUnits, CurrencyCode currency) => new(minorUnits, currency);

    public static Money128 FromDecimal(decimal value, CurrencyCode currency, BigDecimalRoundingMode roundingMode) =>
        FromBigDecimal(BigDecimal.FromDecimalExact(value), currency, roundingMode);

    public static Money128 FromDecimalExact(decimal value, CurrencyCode currency) =>
        FromBigDecimalExact(BigDecimal.FromDecimalExact(value), currency);

    public static Money128 FromBigDecimal(BigDecimal value, CurrencyCode currency, BigDecimalRoundingMode roundingMode) =>
        new(checked((Int128)MoneyContract.FinalizeMinorUnits(value, currency, roundingMode)), currency);

    public static Money128 FromBigDecimalExact(BigDecimal value, CurrencyCode currency) =>
        new(checked((Int128)MoneyContract.FinalizeMinorUnitsExact(value, currency)), currency);

    public BigDecimal ToBigDecimalExact()
    {
        EnsureValid();
        return MoneyContract.ToBigDecimal((BigInteger)minorUnits, currency);
    }

    public decimal ToDecimalExact() => ToBigDecimalExact().ToDecimalExact();

    public Money128 MultiplyAndFinalize(BigDecimal multiplier, BigDecimalRoundingMode roundingMode)
    {
        EnsureValid();
        return FromBigDecimal(ToBigDecimalExact() * multiplier, currency, roundingMode);
    }

    public Money128 DivideAndFinalize(BigDecimal divisor, BigDecimalRoundingMode roundingMode)
    {
        EnsureValid();
        MoneyContract.ValidateRoundingMode(roundingMode);
        BigDecimal finalized = ToBigDecimalExact().DivideRounded(divisor, currency.MinorUnit, roundingMode);
        return FromBigDecimalExact(finalized, currency);
    }

    public static Money128 Sum(IEnumerable<Money128> values, CurrencyCode currency)
    {
        CompatGuard.ThrowIfNull(values);
        MoneyContract.ValidateCurrency(currency);
        BigInteger total = BigInteger.Zero;
        foreach (Money128 value in values)
        {
            value.EnsureCompatible(currency);
            total += (BigInteger)value.minorUnits;
        }

        return new Money128(checked((Int128)total), currency);
    }

    public static Money128 ParseCanonical(string text)
    {
        CompatGuard.ThrowIfNull(text);
        if (!MoneyContract.TrySplitCanonical(text, out CurrencyCode parsedCurrency, out BigDecimal exact))
        {
            throw new FormatException("Money128 canonical text must use strict invariant 'CCC amount' form.");
        }

        Money128 result;
        try { result = FromBigDecimalExact(exact, parsedCurrency); }
        catch (InvalidOperationException exception)
        { throw new FormatException("Money128 canonical amount is not exact at the currency scale.", exception); }

        if (!string.Equals(result.ToString(), text, StringComparison.Ordinal))
        {
            throw new FormatException("Money128 canonical text is not normalized.");
        }

        return result;
    }

    public static bool TryParseCanonical([NotNullWhen(true)] string? text, out Money128 result)
    {
        try { result = ParseCanonical(text!); return true; }
        catch (Exception exception) when (exception is ArgumentNullException or FormatException or OverflowException or ArgumentException)
        { result = default; return false; }
    }

    public static Money128 ParseLocalized(string text, CurrencyCode currency, CultureInfo culture, BigDecimalRoundingMode roundingMode)
    {
        CompatGuard.ThrowIfNull(text);
        CompatGuard.ThrowIfNull(culture);
        return FromBigDecimal(MoneyContract.ParseLocalizedAmount(text, culture), currency, roundingMode);
    }

    public string ToLocalizedString(CultureInfo culture)
    {
        CompatGuard.ThrowIfNull(culture);
        return MoneyContract.FormatLocalizedAmount((BigInteger)minorUnits, Scale, culture);
    }

    public override string ToString()
    {
        EnsureValid();
        return string.Concat(currency.Code, " ", MoneyContract.FormatInvariantAmount((BigInteger)minorUnits, currency.MinorUnit));
    }

    public bool Equals(Money128 other) => minorUnits == other.minorUnits && currency == other.currency;
    public override bool Equals(object? obj) => obj is Money128 other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(minorUnits, currency);

    public int CompareTo(Money128 other)
    { EnsureCompatible(other); return minorUnits.CompareTo(other.minorUnits); }

    public int CompareTo(object? obj) => obj is Money128 other
        ? CompareTo(other)
        : throw new ArgumentException($"Object must be of type {nameof(Money128)}.", nameof(obj));

    public static Money128 operator +(Money128 left, Money128 right)
    { left.EnsureCompatible(right); return new Money128(checked(left.minorUnits + right.minorUnits), left.currency); }

    public static Money128 operator -(Money128 left, Money128 right)
    { left.EnsureCompatible(right); return new Money128(checked(left.minorUnits - right.minorUnits), left.currency); }

    public static Money128 operator -(Money128 value)
    { value.EnsureValid(); return new Money128(checked(-value.minorUnits), value.currency); }

    public static Money128 operator +(Money128 value)
    { value.EnsureValid(); return value; }

    public static explicit operator Money(Money128 value)
    { value.EnsureValid(); return Money.FromMinorUnits(checked((long)value.minorUnits), value.currency); }

    public static implicit operator BigMoney(Money128 value)
    { value.EnsureValid(); return BigMoney.FromMinorUnits((BigInteger)value.minorUnits, value.currency); }

    public static bool operator ==(Money128 left, Money128 right) => left.Equals(right);
    public static bool operator !=(Money128 left, Money128 right) => !left.Equals(right);
    public static bool operator <(Money128 left, Money128 right) => left.CompareTo(right) < 0;
    public static bool operator <=(Money128 left, Money128 right) => left.CompareTo(right) <= 0;
    public static bool operator >(Money128 left, Money128 right) => left.CompareTo(right) > 0;
    public static bool operator >=(Money128 left, Money128 right) => left.CompareTo(right) >= 0;

    private void EnsureValid()
    { if (!IsValid) throw InvalidDefault(); }

    private void EnsureCompatible(Money128 other)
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
        new("The default Money128 value is invalid because it has no currency.");

    public sealed class Money128JsonConverter : JsonConverter<Money128>
    {
        public override Money128 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (!MoneyContract.TryReadJson(ref reader, out string amount, out CurrencyCode currency))
            {
                throw new JsonException("Money128 JSON requires string amount and currency properties.");
            }

            try { return ParseCanonical(string.Concat(currency.Code, " ", amount)); }
            catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentException)
            { throw new JsonException("Money128 JSON is not a valid lossless canonical value.", exception); }
        }

        public override void Write(Utf8JsonWriter writer, Money128 value, JsonSerializerOptions options)
        { value.EnsureValid(); MoneyContract.WriteJson(writer, (BigInteger)value.minorUnits, value.currency); }
    }
}
#endif
