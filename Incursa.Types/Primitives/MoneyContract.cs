// Copyright (c) Samuel McAravey
//
// Licensed under the Apache License, Version 2.0 (the "License");

using System.Globalization;
using System.Numerics;

namespace Incursa;

internal static class MoneyContract
{
    internal const int MaximumSupportedScale = 4;

    internal static void ValidateCurrency(CurrencyCode currency)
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

    internal static void ValidateRoundingMode(BigDecimalRoundingMode roundingMode)
    {
        if (!Enum.IsDefined(typeof(BigDecimalRoundingMode), roundingMode))
        {
            throw new ArgumentOutOfRangeException(nameof(roundingMode));
        }
    }

    internal static BigInteger ToMinorUnits(BigDecimal value, CurrencyCode currency)
    {
        BigDecimal scaled = new(value.Coefficient, checked(value.Exponent + currency.MinorUnit));
        return scaled.ToBigIntegerExact();
    }

    internal static BigInteger FinalizeMinorUnits(
        BigDecimal value,
        CurrencyCode currency,
        BigDecimalRoundingMode roundingMode)
    {
        ValidateCurrency(currency);
        ValidateRoundingMode(roundingMode);
        return ToMinorUnits(value.Quantize(currency.MinorUnit, roundingMode), currency);
    }

    internal static BigInteger FinalizeMinorUnitsExact(BigDecimal value, CurrencyCode currency)
    {
        ValidateCurrency(currency);
        BigDecimal quantized = value.Quantize(currency.MinorUnit, BigDecimalRoundingMode.TowardZero);
        if (quantized != value)
        {
            throw new InvalidOperationException(
                $"The value is not exactly representable at currency scale {currency.MinorUnit}.");
        }

        return ToMinorUnits(quantized, currency);
    }

    internal static BigDecimal ToBigDecimal(BigInteger minorUnits, CurrencyCode currency) =>
        new(minorUnits, -currency.MinorUnit);

    internal static string FormatInvariantAmount(BigInteger value, int scale)
    {
        bool negative = value.Sign < 0;
        string digits = BigInteger.Abs(value).ToString(CultureInfo.InvariantCulture);
        if (scale > 0)
        {
            digits = digits.PadLeft(scale + 1, '0');
            digits = digits.Insert(digits.Length - scale, ".");
        }

        return negative ? "-" + digits : digits;
    }

    internal static BigDecimal ParseLocalizedAmount(string text, CultureInfo culture)
    {
        CompatGuard.ThrowIfNull(text);
        CompatGuard.ThrowIfNull(culture);
        NumberFormatInfo format = culture.NumberFormat;
        string normalized = text.Trim();
        bool negative = normalized.StartsWith(format.NegativeSign, StringComparison.Ordinal);
        if (negative)
        {
            normalized = normalized.Substring(format.NegativeSign.Length);
        }

        int decimalIndex = normalized.IndexOf(format.NumberDecimalSeparator, StringComparison.Ordinal);
        if (decimalIndex >= 0 &&
            normalized.IndexOf(format.NumberDecimalSeparator, decimalIndex + format.NumberDecimalSeparator.Length, StringComparison.Ordinal) >= 0)
        {
            throw new FormatException($"The value is not valid for culture '{culture.Name}'.");
        }

        int groupAfterDecimal = decimalIndex < 0
            ? -1
            : normalized.IndexOf(format.NumberGroupSeparator, decimalIndex + format.NumberDecimalSeparator.Length, StringComparison.Ordinal);
        if (groupAfterDecimal >= 0)
        {
            throw new FormatException($"The value is not valid for culture '{culture.Name}'.");
        }

        normalized = normalized.Replace(format.NumberGroupSeparator, string.Empty);
        if (decimalIndex >= 0)
        {
            normalized = normalized.Replace(format.NumberDecimalSeparator, ".");
        }

        if (negative)
        {
            normalized = "-" + normalized;
        }

        return BigDecimal.TryParse(normalized, out BigDecimal value)
            ? value
            : throw new FormatException($"The value is not valid for culture '{culture.Name}'.");
    }

    internal static string FormatLocalizedAmount(BigInteger value, int scale, CultureInfo culture)
    {
        CompatGuard.ThrowIfNull(culture);
        BigInteger divisor = BigInteger.Pow(10, scale);
        BigInteger magnitude = BigInteger.Abs(value);
        BigInteger integer = BigInteger.DivRem(magnitude, divisor, out BigInteger fractional);
        string result = integer.ToString("N0", culture);
        if (scale > 0)
        {
            result = string.Concat(
                result,
                culture.NumberFormat.NumberDecimalSeparator,
                fractional.ToString(CultureInfo.InvariantCulture).PadLeft(scale, '0'));
        }

        return value.Sign < 0 ? culture.NumberFormat.NegativeSign + result : result;
    }

    internal static bool TryReadJson(
        ref Utf8JsonReader reader,
        out string amount,
        out CurrencyCode currency)
    {
        amount = string.Empty;
        currency = default;
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            return false;
        }

        using JsonDocument document = JsonDocument.ParseValue(ref reader);
        JsonElement root = document.RootElement;
        if (!root.TryGetProperty("amount", out JsonElement amountElement) ||
            amountElement.ValueKind != JsonValueKind.String ||
            !root.TryGetProperty("currency", out JsonElement currencyElement) ||
            currencyElement.ValueKind != JsonValueKind.String ||
            !CurrencyCode.TryParse(currencyElement.GetString(), out currency))
        {
            return false;
        }

        amount = amountElement.GetString()!;
        return true;
    }

    internal static void WriteJson(
        Utf8JsonWriter writer,
        BigInteger minorUnits,
        CurrencyCode currency)
    {
        writer.WriteStartObject();
        writer.WriteString("amount", FormatInvariantAmount(minorUnits, currency.MinorUnit));
        writer.WriteString("currency", currency.Code);
        writer.WriteEndObject();
    }

    internal static bool TrySplitCanonical(
        string? text,
        out CurrencyCode currency,
        out BigDecimal amount)
    {
        currency = default;
        amount = default;
        return text is not null &&
            text.Length >= 5 &&
            text[3] == ' ' &&
            CurrencyCode.TryParse(text.Substring(0, 3), out currency) &&
            BigDecimal.TryParse(text.Substring(4), out amount);
    }
}
