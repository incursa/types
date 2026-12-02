// Copyright (c) Samuel McAravey
// Licensed under the Apache License, Version 2.0 (the "License");

using System.Globalization;
using System.Numerics;

namespace Incursa;

/// <summary>Finalized money stored as a checked signed 64-bit count of currency minor units.</summary>
[JsonConverter(typeof(MoneyJsonConverter))]
public readonly struct Money : IEquatable<Money>, IComparable<Money>, IComparable
{
    public const int MaximumSupportedScale = MoneyContract.MaximumSupportedScale;
    private readonly long minorUnits;
    private readonly CurrencyCode currency;

    private Money(long minorUnits, CurrencyCode currency)
    {
        MoneyContract.ValidateCurrency(currency);
        this.minorUnits = minorUnits;
        this.currency = currency;
    }

    public bool IsValid => currency != default;
    public CurrencyCode Currency => IsValid ? currency : throw InvalidDefault();
    public long MinorUnits { get { EnsureValid(); return minorUnits; } }
    public int Scale => Currency.MinorUnit;

    public static Money FromMinorUnits(long minorUnits, CurrencyCode currency) => new(minorUnits, currency);

    public static Money FromDecimal(decimal value, CurrencyCode currency, BigDecimalRoundingMode roundingMode) =>
        FromBigDecimal(BigDecimal.FromDecimalExact(value), currency, roundingMode);

    public static Money FromDecimalExact(decimal value, CurrencyCode currency) =>
        FromBigDecimalExact(BigDecimal.FromDecimalExact(value), currency);

    public static Money FromBigDecimal(BigDecimal value, CurrencyCode currency, BigDecimalRoundingMode roundingMode) =>
        new(checked((long)MoneyContract.FinalizeMinorUnits(value, currency, roundingMode)), currency);

    public static Money FromBigDecimalExact(BigDecimal value, CurrencyCode currency) =>
        new(checked((long)MoneyContract.FinalizeMinorUnitsExact(value, currency)), currency);

    public BigDecimal ToBigDecimalExact()
    {
        EnsureValid();
        return MoneyContract.ToBigDecimal(minorUnits, currency);
    }

    public decimal ToDecimalExact() => ToBigDecimalExact().ToDecimalExact();

    public Money MultiplyAndFinalize(BigDecimal multiplier, BigDecimalRoundingMode roundingMode)
    {
        EnsureValid();
        return FromBigDecimal(ToBigDecimalExact() * multiplier, currency, roundingMode);
    }

    public Money DivideAndFinalize(BigDecimal divisor, BigDecimalRoundingMode roundingMode)
    {
        EnsureValid();
        MoneyContract.ValidateRoundingMode(roundingMode);
        BigDecimal finalized = ToBigDecimalExact().DivideRounded(divisor, currency.MinorUnit, roundingMode);
        return FromBigDecimalExact(finalized, currency);
    }

    public static Money Sum(IEnumerable<Money> values, CurrencyCode currency)
    {
        CompatGuard.ThrowIfNull(values);
        MoneyContract.ValidateCurrency(currency);
        BigInteger total = BigInteger.Zero;
        foreach (Money value in values)
        {
            value.EnsureCompatible(currency);
            total += value.minorUnits;
        }

        return new Money(checked((long)total), currency);
    }

    public static Money ParseCanonical(string text)
    {
        CompatGuard.ThrowIfNull(text);
        if (!MoneyContract.TrySplitCanonical(text, out CurrencyCode parsedCurrency, out BigDecimal exact))
        {
            throw new FormatException("Money canonical text must use strict invariant 'CCC amount' form.");
        }

        Money result;
        try
        {
            result = FromBigDecimalExact(exact, parsedCurrency);
        }
        catch (InvalidOperationException exception)
        {
            throw new FormatException("Money canonical amount is not exact at the currency scale.", exception);
        }

        if (!string.Equals(result.ToString(), text, StringComparison.Ordinal))
        {
            throw new FormatException("Money canonical text is not normalized.");
        }

        return result;
    }

    public static bool TryParseCanonical([NotNullWhen(true)] string? text, out Money result)
    {
        try { result = ParseCanonical(text!); return true; }
        catch (Exception exception) when (exception is ArgumentNullException or FormatException or OverflowException or ArgumentException)
        { result = default; return false; }
    }

    public static Money ParseLocalized(string text, CurrencyCode currency, CultureInfo culture, BigDecimalRoundingMode roundingMode)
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

    public bool Equals(Money other) => minorUnits == other.minorUnits && currency == other.currency;
    public override bool Equals(object? obj) => obj is Money other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(minorUnits, currency);

    public int CompareTo(Money other)
    {
        EnsureCompatible(other);
        return minorUnits.CompareTo(other.minorUnits);
    }

    public int CompareTo(object? obj) => obj is Money other
        ? CompareTo(other)
        : throw new ArgumentException($"Object must be of type {nameof(Money)}.", nameof(obj));

    public static Money operator +(Money left, Money right)
    { left.EnsureCompatible(right); return new Money(checked(left.minorUnits + right.minorUnits), left.currency); }

    public static Money operator -(Money left, Money right)
    { left.EnsureCompatible(right); return new Money(checked(left.minorUnits - right.minorUnits), left.currency); }

    public static Money operator -(Money value)
    { value.EnsureValid(); return new Money(checked(-value.minorUnits), value.currency); }

    public static Money operator +(Money value)
    { value.EnsureValid(); return value; }

    public static implicit operator BigMoney(Money value)
    { value.EnsureValid(); return BigMoney.FromMinorUnits(value.minorUnits, value.currency); }

#if NET7_0_OR_GREATER
    public static implicit operator Money128(Money value)
    { value.EnsureValid(); return Money128.FromMinorUnits(value.minorUnits, value.currency); }
#endif

    public static bool operator ==(Money left, Money right) => left.Equals(right);
    public static bool operator !=(Money left, Money right) => !left.Equals(right);
    public static bool operator <(Money left, Money right) => left.CompareTo(right) < 0;
    public static bool operator <=(Money left, Money right) => left.CompareTo(right) <= 0;
    public static bool operator >(Money left, Money right) => left.CompareTo(right) > 0;
    public static bool operator >=(Money left, Money right) => left.CompareTo(right) >= 0;

    private void EnsureValid()
    { if (!IsValid) throw InvalidDefault(); }

    private void EnsureCompatible(Money other)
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
        new("The default Money value is invalid because it has no currency.");

    public sealed class MoneyJsonConverter : JsonConverter<Money>
    {
        public override Money Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (!MoneyContract.TryReadJson(ref reader, out string amount, out CurrencyCode currency))
            {
                throw new JsonException("Money JSON requires string amount and currency properties.");
            }

            try { return ParseCanonical(string.Concat(currency.Code, " ", amount)); }
            catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentException)
            { throw new JsonException("Money JSON is not a valid lossless canonical value.", exception); }
        }

        public override void Write(Utf8JsonWriter writer, Money value, JsonSerializerOptions options)
        { value.EnsureValid(); MoneyContract.WriteJson(writer, value.minorUnits, value.currency); }
    }
}
