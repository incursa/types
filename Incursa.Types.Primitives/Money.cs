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

using System.ComponentModel;
using System.Globalization;

namespace Incursa;

/// <summary>
/// Represents either a legacy two-decimal monetary value or a finalized value
/// attributed to an explicit currency.
/// </summary>
[DebuggerDisplay("{ToAccounting(false, true)}")]
[JsonConverter(typeof(MoneyJsonConverter))]
[TypeConverter(typeof(MoneyTypeConverter))]
public readonly record struct Money
        : IComparable,
          IComparable<Money>,
          ISpanParsable<Money>,
          IDecimalBackedType<Money>
{
    private static readonly string[] SmallNumberWords =
    [
        "zero",
        "one",
        "two",
        "three",
        "four",
        "five",
        "six",
        "seven",
        "eight",
        "nine",
        "ten",
        "eleven",
        "twelve",
        "thirteen",
        "fourteen",
        "fifteen",
        "sixteen",
        "seventeen",
        "eighteen",
        "nineteen",
    ];

    private static readonly string[] TensWords =
    [
        string.Empty,
        string.Empty,
        "twenty",
        "thirty",
        "forty",
        "fifty",
        "sixty",
        "seventy",
        "eighty",
        "ninety",
    ];

    private static readonly string[] ScaleWords =
    [
        string.Empty,
        "thousand",
        "million",
        "billion",
        "trillion",
        "quadrillion",
        "quintillion",
        "sextillion",
        "septillion",
        "octillion",
    ];

    private readonly decimal rawValue;
    private readonly CurrencyCode currency;
    private readonly bool hasCurrency;

    /// <summary>
    /// Represents a zero monetary value ($0.00).
    /// </summary>
    public static readonly Money Zero = new(0);

    /// <summary>
    /// Number format info for currency formatting with group separators.
    /// </summary>
    public static readonly NumberFormatInfo MoneyFormatInfo = new()
    {
        CurrencyDecimalDigits = 2,
        CurrencyDecimalSeparator = ".",
        CurrencyGroupSeparator = ",",
        CurrencyGroupSizes = [3],
        CurrencyPositivePattern = 0, // $n
        CurrencyNegativePattern = 1, // -$n

        NumberDecimalDigits = 2,
        NumberGroupSizes = [3],
        NumberDecimalSeparator = ".",
        NumberGroupSeparator = ",",
        NumberNegativePattern = 1, // -n

        PercentDecimalDigits = 2,
        PercentGroupSizes = [3],
        PercentDecimalSeparator = ".",
        PercentGroupSeparator = ",",
        PercentPositivePattern = 1, // n%
        PercentNegativePattern = 1, // -n%

        PositiveInfinitySymbol = "∞",
        NegativeInfinitySymbol = "-∞",
        CurrencySymbol = "$",
        PercentSymbol = "%",
    };

    /// <summary>
    /// Number format info for currency formatting without group separators.
    /// </summary>
    public static readonly NumberFormatInfo MoneyNumericFormatInfo = new()
    {
        CurrencyDecimalDigits = 2,
        CurrencyDecimalSeparator = ".",
        CurrencyGroupSeparator = string.Empty,
        CurrencyGroupSizes = [3],
        CurrencyPositivePattern = 0, // $n
        CurrencyNegativePattern = 1, // -$n

        NumberDecimalDigits = 2,
        NumberGroupSizes = [3],
        NumberDecimalSeparator = ".",
        NumberGroupSeparator = string.Empty,
        NumberNegativePattern = 1, // -n

        PercentDecimalDigits = 2,
        PercentGroupSizes = [3],
        PercentDecimalSeparator = ".",
        PercentGroupSeparator = string.Empty,
        PercentPositivePattern = 1, // n%
        PercentNegativePattern = 1, // -n%

        PositiveInfinitySymbol = "∞",
        NegativeInfinitySymbol = "-∞",
        CurrencySymbol = "$",
        PercentSymbol = "%",
    };

    /// <summary>
    /// Number format info for accounting-style formatting (parentheses for negatives).
    /// </summary>
    public static readonly NumberFormatInfo MoneyAccountingFormatInfo = new()
    {
        CurrencyDecimalDigits = 2,
        CurrencyDecimalSeparator = ".",
        CurrencyGroupSeparator = ",",
        CurrencyGroupSizes = [3],
        CurrencyPositivePattern = 0, // $n
        CurrencyNegativePattern = 0, // ($n)

        NumberDecimalDigits = 2,
        NumberGroupSizes = [3],
        NumberDecimalSeparator = ".",
        NumberGroupSeparator = ",",
        NumberNegativePattern = 0, // (n)

        PercentDecimalDigits = 2,
        PercentGroupSizes = [3],
        PercentDecimalSeparator = ".",
        PercentGroupSeparator = ",",
        PercentPositivePattern = 1, // n%
        PercentNegativePattern = 1, // -n%

        PositiveInfinitySymbol = "∞",
        NegativeInfinitySymbol = "-∞",
        CurrencySymbol = "$",
        PercentSymbol = "%",
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="Money"/> struct, normalizing to two decimal places.
    /// </summary>
    /// <param name="value">The monetary value as a decimal.</param>
    public Money(decimal value)
    {
        rawValue = NormalizeToTwoDecimalPlaces(value);
        currency = default;
        hasCurrency = false;
    }

    /// <summary>
    /// Initializes a currency-attributed value using the currency minor-unit
    /// scale and midpoint-to-even rounding.
    /// </summary>
    public Money(decimal value, CurrencyCode currency)
        : this(value, currency, BigDecimalRoundingMode.ToNearestTiesToEven)
    {
    }

    /// <summary>
    /// Initializes a currency-attributed value using the currency minor-unit
    /// scale and the selected rounding mode.
    /// </summary>
    public Money(decimal value, CurrencyCode currency, BigDecimalRoundingMode roundingMode)
    {
        ValidateCurrency(currency);
        ValidateRoundingMode(roundingMode);
        rawValue = BigDecimal.FromDecimalExact(value)
            .Quantize(currency.MinorUnit, roundingMode)
            .ToDecimalExact();
        this.currency = currency;
        hasCurrency = true;
    }

    public static Money From(decimal value) => new Money(value);
    public static Money? From(decimal? value) => value.HasValue ? new Money(value.Value) : null;

    /// <summary>
    /// Finalizes an exact intermediate as currency-attributed Money.
    /// </summary>
    public static Money FromExact(
        BigDecimal value,
        CurrencyCode currency,
        BigDecimalRoundingMode roundingMode = BigDecimalRoundingMode.ToNearestTiesToEven)
    {
        ValidateCurrency(currency);
        ValidateRoundingMode(roundingMode);
        decimal finalized = value.Quantize(currency.MinorUnit, roundingMode).ToDecimalExact();
        return new Money(finalized, currency, roundingMode);
    }

    /// <summary>Gets whether this value carries an explicit currency.</summary>
    public bool HasCurrency => hasCurrency;

    /// <summary>
    /// Gets the explicit currency, or <see langword="null"/> for a legacy
    /// currency-less value.
    /// </summary>
    public CurrencyCode? Currency => hasCurrency ? currency : null;

    /// <summary>Gets the finalized fractional-digit scale.</summary>
    public int FractionalDigits => hasCurrency ? currency.MinorUnit : 2;

    /// <summary>Returns the exact finite-decimal representation of this finalized value.</summary>
    public BigDecimal ToBigDecimalExact() => BigDecimal.FromDecimalExact(rawValue);

    /// <summary>
    /// Returns the explicit currency or throws when this is a legacy
    /// currency-unspecified value.
    /// </summary>
    public CurrencyCode RequireCurrency() => hasCurrency
        ? currency
        : throw new InvalidOperationException(
            "This Money value has no explicit currency. Resolve the currency at the data boundary before continuing.");

    private static decimal NormalizeToTwoDecimalPlaces(decimal value)
    {
        return Math.Round(value, 2, MidpointRounding.ToEven);
    }

    private static void ValidateCurrency(CurrencyCode currency)
    {
        if (string.IsNullOrWhiteSpace(currency.Code))
        {
            throw new ArgumentException("A valid currency is required.", nameof(currency));
        }
    }

    private static void ValidateRoundingMode(BigDecimalRoundingMode roundingMode)
    {
        if (!Enum.IsDefined(roundingMode))
        {
            throw new ArgumentOutOfRangeException(nameof(roundingMode));
        }
    }

    private static void EnsureCompatible(Money left, Money right)
    {
        if (left.hasCurrency != right.hasCurrency ||
            left.hasCurrency && left.currency != right.currency)
        {
            string leftIdentity = left.hasCurrency ? left.currency.ToString() : "legacy currency-less";
            string rightIdentity = right.hasCurrency ? right.currency.ToString() : "legacy currency-less";
            throw new InvalidOperationException(
                $"Mixed-currency Money operations are not allowed: {leftIdentity} and {rightIdentity}.");
        }
    }

    private static Money CreateLike(Money template, decimal value) => template.hasCurrency
        ? new Money(value, template.currency)
        : new Money(value);

    public static Money operator +(Money a, Money b)
    {
        EnsureCompatible(a, b);
        return CreateLike(a, a.rawValue + b.rawValue);
    }

    public static Money operator +(Money a, decimal b) => CreateLike(a, a.rawValue + b);

    public static Money operator +(decimal a, Money b) => CreateLike(b, a + b.rawValue);

    public static Money operator +(Money a, int b) => CreateLike(a, a.rawValue + b);

    public static Money operator +(int a, Money b) => CreateLike(b, a + b.rawValue);

    public static bool operator ==(Money a, decimal b) => a.rawValue == b;

    public static bool operator ==(decimal a, Money b) => a == b.rawValue;

    public static bool operator !=(Money a, decimal b) => a.rawValue != b;

    public static bool operator !=(decimal a, Money b) => a != b.rawValue;

    public static bool operator ==(Money a, int b) => a.rawValue == b;

    public static bool operator ==(int a, Money b) => a == b.rawValue;

    public static bool operator !=(Money a, int b) => a.rawValue != b;

    public static bool operator !=(int a, Money b) => a != b.rawValue;

    public static bool operator >(Money a, Money b) => a.CompareTo(b) > 0;

    public static bool operator >(Money a, int b) => a.rawValue > b;

    public static bool operator >(Money a, decimal b) => a.rawValue > b;

    public static bool operator >=(Money a, Money b) => a.CompareTo(b) >= 0;

    public static bool operator >=(Money a, int b) => a.rawValue >= b;

    public static bool operator >=(Money a, decimal b) => a.rawValue >= b;

    public static bool operator <(Money a, Money b) => a.CompareTo(b) < 0;

    public static bool operator <(Money a, int b) => a.rawValue < b;

    public static bool operator <(Money a, decimal b) => a.rawValue < b;

    public static bool operator <=(Money a, Money b) => a.CompareTo(b) <= 0;

    public static bool operator <=(Money a, int b) => a.rawValue <= b;

    public static bool operator <=(Money a, decimal b) => a.rawValue <= b;

    public static Money operator *(Money a, Percentage b) => CreateLike(a, a.rawValue * b.Value);

    public static Money operator *(Percentage a, Money b) => CreateLike(b, a.Value * b.rawValue);

    public static Money operator *(Money a, int b) => CreateLike(a, a.rawValue * b);

    public static Money operator *(int a, Money b) => CreateLike(b, a * b.rawValue);

    public static Money operator *(Money a, decimal b) => CreateLike(a, a.rawValue * b);

    public static Money operator *(decimal a, Money b) => CreateLike(b, a * b.rawValue);

    public static Money operator /(Money a, int b) => CreateLike(a, a.rawValue / b);

    public static Money operator /(Money a, decimal b) => CreateLike(a, a.rawValue / b);

    public static decimal operator /(Money a, Money b)
    {
        EnsureCompatible(a, b);
        return a.rawValue / b.rawValue;
    }

    public static Money operator %(Money a, decimal b) => CreateLike(a, a.rawValue % b);

    public static Money operator %(Money a, Money b)
    {
        EnsureCompatible(a, b);
        return CreateLike(a, a.rawValue % b.rawValue);
    }

    public static Money operator -(Money a, Money b)
    {
        EnsureCompatible(a, b);
        return CreateLike(a, a.rawValue - b.rawValue);
    }

    public static Money operator -(Money a, decimal b) => CreateLike(a, a.rawValue - b);

    public static Money operator -(decimal a, Money b) => CreateLike(b, a - b.rawValue);

    public static Money operator -(Money a, int b) => CreateLike(a, a.rawValue - b);

    public static Money operator -(int a, Money b) => CreateLike(b, a - b.rawValue);

    public static Money operator -(Money a) => CreateLike(a, -a.rawValue);

    public static Money operator +(Money a) => a;

    public static Percentage CalculateRelativePercentage(Money? numerator, Money? denominator)
    {
        if (numerator.HasValue && denominator.HasValue)
        {
            EnsureCompatible(numerator.Value, denominator.Value);
        }

        if (!denominator.HasValue || denominator.Value.rawValue == decimal.Zero)
        {
            if (!numerator.HasValue || numerator.Value.rawValue == decimal.Zero)
            {
                return Percentage.Hundred;
            }

            return Percentage.Zero;
        }

        return new Percentage((numerator?.rawValue ?? 0) / denominator.Value.rawValue);
    }

    public static Money Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        return new Money(decimal.Parse(s, NumberStyles.Number, provider ?? CultureInfo.InvariantCulture));
    }

    public static Money Parse(string s, IFormatProvider? provider)
    {
        return new Money(decimal.Parse(s, NumberStyles.Number, provider ?? CultureInfo.InvariantCulture));
    }

    public static Money Parse(string value) => new(decimal.Parse(value, NumberStyles.Number, CultureInfo.InvariantCulture));

    /// <summary>
    /// Parses an invariant amount and finalizes it using the supplied currency.
    /// Exact ungrouped decimal text is parsed through <see cref="BigDecimal"/>;
    /// legacy invariant group separators are also accepted.
    /// </summary>
    public static Money Parse(
        string value,
        CurrencyCode currency,
        BigDecimalRoundingMode roundingMode = BigDecimalRoundingMode.ToNearestTiesToEven)
    {
        ArgumentNullException.ThrowIfNull(value);
        ValidateCurrency(currency);
        ValidateRoundingMode(roundingMode);
        if (!TryParseCurrencyAmount(value, out BigDecimal exact))
        {
            throw new FormatException("The value is not a valid invariant monetary amount.");
        }

        return FromExact(exact, currency, roundingMode);
    }

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Money result)
    {
        if (decimal.TryParse(s, NumberStyles.Number, provider ?? CultureInfo.InvariantCulture, out var id))
        {
            result = new Money(id);
            return true;
        }

        result = default;
        return false;
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Money result)
    {
        if (decimal.TryParse(s, NumberStyles.Number, provider ?? CultureInfo.InvariantCulture, out var id))
        {
            result = new Money(id);
            return true;
        }

        result = default;
        return false;
    }

    public static Money? TryParse(string value)
    {
        if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result))
        {
            return new Money(result);
        }

        return null;
    }

    public static bool TryParse(string value, out Money id)
    {
        if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result))
        {
            id = new Money(result);
            return true;
        }

        id = default;
        return false;
    }

    /// <summary>
    /// Attempts to parse and finalize an invariant amount using the supplied
    /// currency and midpoint-to-even rounding.
    /// </summary>
    public static bool TryParse(
        [NotNullWhen(true)] string? value,
        CurrencyCode currency,
        out Money result) =>
        TryParse(value, currency, BigDecimalRoundingMode.ToNearestTiesToEven, out result);

    /// <summary>
    /// Attempts to parse and finalize an invariant amount using the supplied
    /// currency and rounding mode.
    /// </summary>
    public static bool TryParse(
        [NotNullWhen(true)] string? value,
        CurrencyCode currency,
        BigDecimalRoundingMode roundingMode,
        out Money result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(currency.Code) ||
            !Enum.IsDefined(roundingMode) ||
            !TryParseCurrencyAmount(value, out BigDecimal exact))
        {
            return false;
        }

        try
        {
            result = FromExact(exact, currency, roundingMode);
            return true;
        }
        catch (OverflowException)
        {
            result = default;
            return false;
        }
    }

    private static bool TryParseCurrencyAmount(
        [NotNullWhen(true)] string? value,
        out BigDecimal result)
    {
        if (BigDecimal.TryParse(value, out result))
        {
            return true;
        }

        if (decimal.TryParse(
                value,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out decimal grouped))
        {
            result = BigDecimal.FromDecimalExact(grouped);
            return true;
        }

        result = default;
        return false;
    }

    public decimal ToDecimal() => rawValue;

    public Money Normalize() => CreateLike(this, ToDecimal());

    /// <summary>
    /// Calculates the relative percentage where the current instance is considered the numerator, and the provided denominator is the denominator.
    /// </summary>
    /// <param name="denominator"></param>
    /// <returns>The relative percentage.</returns>
    public Percentage CalculateRelativePercentageFrom(Money denominator)
    {
        EnsureCompatible(this, denominator);
        if (denominator.rawValue == decimal.Zero)
        {
            return Percentage.Zero;
        }

        return new Percentage(rawValue / denominator.rawValue);
    }

    /// <summary>
    /// Calculates the relative percentage where the current instance is considered the denominator and the provided numerator is the numerator.
    /// </summary>
    /// <param name="numerator"></param>
    /// <returns>The relative percentage.</returns>
    public Percentage CalculateRelativePercentageTo(Money numerator)
    {
        EnsureCompatible(this, numerator);
        if (rawValue == decimal.Zero)
        {
            return Percentage.Zero;
        }

        return new Percentage(numerator.rawValue / rawValue);
    }

    public int CompareTo(Money other)
    {
        EnsureCompatible(this, other);
        return rawValue.CompareTo(other.rawValue);
    }

    public int CompareTo(object? obj)
    {
        if (obj is Money id)
        {
            return CompareTo(id);
        }

        return rawValue.CompareTo(obj);
    }

    /// <summary>
    /// Gets returns the fractional (cents) part of the value as a long.
    /// </summary>
    public long FractionalValue => (long)((ToDecimal() % 1.0m) * DecimalScale(FractionalDigits));

    /// <summary>
    /// Gets returns the integer (dollars) part of the value as a long.
    /// </summary>
    public long IntegerValue => (long)ToDecimal();

    /// <summary>
    /// Gets returns the integer (dollars) part of the value as a long.
    /// </summary>
    public decimal Value => ToDecimal();

    /// <summary>
    /// Returns an unambiguous invariant representation containing the currency
    /// code for attributed values while retaining legacy numeric text.
    /// </summary>
    public string ToCurrencyCodeString() => hasCurrency
        ? $"{currency.Code} {rawValue.ToString($"F{FractionalDigits}", CultureInfo.InvariantCulture)}"
        : rawValue.ToString("F2", CultureInfo.InvariantCulture);

    /// <summary>
    /// Returns the value formatted in accounting style (optionally flipping sign and including currency symbol).
    /// </summary>
    public string ToAccounting(bool flipSign = false, bool includeCurrencySymbol = true)
    {
        var amount = ToDecimal();
        if (flipSign)
        {
            amount *= -1;
        }

        if (hasCurrency)
        {
            string numeric = amount.ToString("N", GetFormatInfo(MoneyAccountingFormatInfo));
            return includeCurrencySymbol ? $"{currency.Code} {numeric}" : numeric;
        }

        if (includeCurrencySymbol)
        {
            return amount.ToString("C", MoneyAccountingFormatInfo);
        }
        else
        {
            return amount.ToString("N", MoneyAccountingFormatInfo);
        }
    }

    /// <summary>
    /// Returns the value formatted as currency (e.g., $1,234.56).
    /// </summary>
    public string ToCurrency()
    {
        if (hasCurrency)
        {
            return ToCurrencyCodeString();
        }

        return ToDecimal().ToString("C", MoneyFormatInfo);
    }

    /// <summary>
    /// Returns the value formatted as a number string with group separators.
    /// </summary>
    public string ToNumberString() => ToDecimal().ToString("N", GetFormatInfo(MoneyFormatInfo));

    /// <summary>
    /// No group separators.
    /// </summary>
    /// <returns>Returns the value formatted without group separators.</returns>
    /// <summary>
    /// Returns the value formatted as a plain number string (no group separators).
    /// </summary>
    public string ToPlainNumberString() => ToDecimal().ToString("N", GetFormatInfo(MoneyNumericFormatInfo));

    /// <summary>
    /// Returns the value as a string.
    /// </summary>
    public override string ToString() => ToDecimal().ToString(CultureInfo.InvariantCulture);

    public bool Equals(Money other) =>
        rawValue == other.rawValue &&
        hasCurrency == other.hasCurrency &&
        (!hasCurrency || currency == other.currency);

    public override int GetHashCode() => hasCurrency
        ? HashCode.Combine(rawValue, currency)
        : rawValue.GetHashCode();

    private static decimal DecimalScale(int fractionalDigits)
    {
        decimal scale = 1m;
        for (int index = 0; index < fractionalDigits; index++)
        {
            scale *= 10m;
        }

        return scale;
    }

    private NumberFormatInfo GetFormatInfo(NumberFormatInfo template)
    {
        if (!hasCurrency)
        {
            return template;
        }

        NumberFormatInfo result = (NumberFormatInfo)template.Clone();
        result.CurrencyDecimalDigits = FractionalDigits;
        result.NumberDecimalDigits = FractionalDigits;
        return result;
    }

    /// <summary>
    /// Returns the normalized value in deterministic English words.
    /// </summary>
    /// <remarks>
    /// The result uses short-scale names through octillion, prefixes negative
    /// values with <c>minus</c>, uses singular currency labels only for exactly
    /// one unit, and omits the cents clause when cents are zero. This covers the
    /// complete <see cref="decimal"/> range without converting the amount to a
    /// floating-point or 64-bit integer representation.
    /// </remarks>
    public string ToWords()
    {
        if (hasCurrency && !string.Equals(currency.Code, "USD", StringComparison.Ordinal))
        {
            throw new NotSupportedException(
                "The legacy English dollar-and-cent formatter is only valid for legacy values or explicit USD.");
        }

        decimal amount = ToDecimal();
        bool isNegative = amount < decimal.Zero;
        decimal absoluteAmount = decimal.Abs(amount);
        decimal dollars = decimal.Truncate(absoluteAmount);
        int cents = decimal.ToInt32((absoluteAmount - dollars) * 100m);

        string dollarLabel = dollars == decimal.One ? "dollar" : "dollars";
        string result = IntegerToWords(dollars) + " " + dollarLabel;
        if (cents > 0)
        {
            string centLabel = cents == 1 ? "cent" : "cents";
            result += " and " + IntegerToWords(cents) + " " + centLabel;
        }

        return isNegative ? "minus " + result : result;
    }

    private static string IntegerToWords(decimal value)
    {
        if (value == decimal.Zero)
        {
            return SmallNumberWords[0];
        }

        var groups = new List<string>(ScaleWords.Length);
        int scaleIndex = 0;
        while (value > decimal.Zero)
        {
            int group = decimal.ToInt32(value % 1000m);
            if (group > 0)
            {
                string groupWords = UnderOneThousandToWords(group);
                if (scaleIndex > 0)
                {
                    groupWords += " " + ScaleWords[scaleIndex];
                }

                groups.Add(groupWords);
            }

            value = decimal.Truncate(value / 1000m);
            scaleIndex++;
        }

        groups.Reverse();
        return string.Join(' ', groups);
    }

    private static string UnderOneThousandToWords(int value)
    {
        int hundreds = value / 100;
        int remainder = value % 100;
        string result = string.Empty;

        if (hundreds > 0)
        {
            result = SmallNumberWords[hundreds] + " hundred";
            if (remainder > 0)
            {
                result += " and ";
            }
        }

        if (remainder < 20)
        {
            if (remainder > 0)
            {
                result += SmallNumberWords[remainder];
            }

            return result;
        }

        int tens = remainder / 10;
        int ones = remainder % 10;
        result += TensWords[tens];
        if (ones > 0)
        {
            result += "-" + SmallNumberWords[ones];
        }

        return result;
    }

    public class MoneyJsonConverter : JsonConverter<Money>
    {
        public override Money Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String)
            {
                return Parse(reader.GetString());
            }

            if (reader.TokenType == JsonTokenType.Number && reader.TryGetDecimal(out var dec))
            {
                return new Money(dec);
            }

            if (reader.TokenType == JsonTokenType.StartObject)
            {
                using JsonDocument document = JsonDocument.ParseValue(ref reader);
                JsonElement root = document.RootElement;
                if (!root.TryGetProperty("amount", out JsonElement amountElement) ||
                    !root.TryGetProperty("currency", out JsonElement currencyElement) ||
                    currencyElement.ValueKind != JsonValueKind.String)
                {
                    throw new JsonException("Currency-aware Money requires amount and currency properties.");
                }

                if (!CurrencyCode.TryParse(currencyElement.GetString(), out CurrencyCode parsedCurrency))
                {
                    throw new JsonException("Money currency must be a recognized currency code.");
                }
                if (amountElement.ValueKind == JsonValueKind.String)
                {
                    try
                    {
                        return Parse(amountElement.GetString()!, parsedCurrency);
                    }
                    catch (Exception exception) when (exception is FormatException or OverflowException)
                    {
                        throw new JsonException(
                            "Money amount must be a representable invariant decimal string.",
                            exception);
                    }
                }

                if (amountElement.ValueKind == JsonValueKind.Number &&
                    amountElement.TryGetDecimal(out decimal numeric))
                {
                    return new Money(numeric, parsedCurrency);
                }

                throw new JsonException("Money amount must be an invariant decimal string or number.");
            }

            throw new JsonException();
        }

        public override void Write(Utf8JsonWriter writer, Money value, JsonSerializerOptions options)
        {
            if (!value.hasCurrency)
            {
                writer.WriteStringValue(value.rawValue.ToString(CultureInfo.InvariantCulture));
                return;
            }

            writer.WriteStartObject();
            writer.WriteString("amount", value.rawValue.ToString(CultureInfo.InvariantCulture));
            writer.WriteString("currency", value.currency.Code);
            writer.WriteEndObject();
        }
    }

    // TypeConverter for Money to and from string and decimal
    public class MoneyTypeConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
            sourceType == typeof(string) || sourceType == typeof(decimal) || base.CanConvertFrom(context, sourceType);

        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
            destinationType == typeof(string) || destinationType == typeof(decimal) || base.CanConvertTo(context, destinationType);

        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            if (value is string s)
            {
                return Parse(s);
            }

            if (value is decimal d)
            {
                return new Money(d);
            }

            return base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            if (value is Money money)
            {
                if (destinationType == typeof(string))
                {
                    return money.ToNumberString();
                }

                if (destinationType == typeof(decimal))
                {
                    return money.rawValue;
                }
            }

            return base.ConvertTo(context, culture, value, destinationType);
        }
    }
}

public static class MoneyExtensions
{
    public static Money Sum<TSource>(this IEnumerable<TSource> source, Func<TSource, Money> selector)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(selector);
        using IEnumerator<TSource> enumerator = source.GetEnumerator();
        if (!enumerator.MoveNext())
        {
            return Money.Zero;
        }

        Money total = selector(enumerator.Current);
        while (enumerator.MoveNext())
        {
            total += selector(enumerator.Current);
        }

        return total;
    }

    public static Money? Sum<TSource>(this IEnumerable<TSource> source, Func<TSource, Money?> selector)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(selector);
        Money? total = null;
        foreach (TSource item in source)
        {
            Money? value = selector(item);
            if (value.HasValue)
            {
                total = total.HasValue ? total.Value + value.Value : value.Value;
            }
        }

        return total ?? Money.Zero;
    }

    public static Money Sum(this IEnumerable<Money> source)
    {
        return source.Sum(s => s);
    }

    public static Money Sum(this IEnumerable<Money?> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Money? total = null;
        foreach (Money? value in source)
        {
            if (value.HasValue)
            {
                total = total.HasValue ? total.Value + value.Value : value.Value;
            }
        }

        return total ?? Money.Zero;
    }
}
