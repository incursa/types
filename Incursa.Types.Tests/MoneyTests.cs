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

using Incursa;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Xunit;

namespace Incursa.Types.Tests;

public class MoneyTests
{
    [Fact]
    public void CurrencyIdentityAndMoneyStorageStayCompact()
    {
        Assert.Equal(4, Unsafe.SizeOf<CurrencyCode>());
        Assert.True(
            Unsafe.SizeOf<Money>() <= 24,
            $"Money should remain at or below the reviewed 24-byte target; actual size is {Unsafe.SizeOf<Money>()} bytes.");
        Assert.Equal(string.Empty, default(CurrencyCode).ToString());
        Assert.Equal(0, default(CurrencyCode).NumericCode);
        Assert.Equal(0, default(CurrencyCode).MinorUnit);
    }

    [Theory]
    [InlineData(123.4567, 123.46)]
    [InlineData(0.999, 1.00)]
    [InlineData(-1.234, -1.23)]
    [InlineData(1.005, 1.00)]
    [InlineData(1.015, 1.02)]
    [InlineData(-2.225, -2.22)]
    public void ToDecimal_NormalizesUsingBankersRounding(decimal input, decimal expected)
    {
        var money = new Money(input);
        Assert.Equal(expected, money.ToDecimal());
    }

    [Theory]
    [InlineData(123.4567, "$123.46")]
    [InlineData(-123.4567, "($123.46)")]
    public void ToAccounting_FormatsCorrectly(decimal input, string expected)
    {
        var money = new Money(input);
        Assert.Equal(expected, money.ToAccounting());
    }

    [Theory]
    [InlineData(1234.567, "$1,234.57")]
    [InlineData(-1234.567, "-$1,234.57")]
    public void ToCurrency_FormatsCorrectly(decimal input, string expected)
    {
        var money = new Money(input);
        Assert.Equal(expected, money.ToCurrency());
    }

    [Fact]
    public void Operators_WorkAsExpected()
    {
        var a = new Money(10.555m);
        var b = new Money(2.333m);
        Assert.Equal(new Money(12.89m), a + b);
        Assert.Equal(new Money(8.23m), a - b);
        Assert.True(a > b);
        Assert.True(b < a);
        Assert.True(a >= b);
        Assert.True(b <= a);
    }

    [Fact]
    public void ComparisonOperators_DistinguishStrictAndInclusive_OnEqualValues()
    {
        var left = new Money(10m);
        var right = new Money(10m);

        Assert.False(left > right);
        Assert.True(left >= right);
        Assert.False(left < right);
        Assert.True(left <= right);
    }

    [Fact]
    public void UnaryOperators_WorkAsExpected()
    {
        var money = new Money(123.45m);
        Assert.Equal(new Money(-123.45m), -money);
        Assert.Equal(new Money(123.45m), +money);
    }

    [Fact]
    public void Multiplication_WithPercentage_Works()
    {
        var money = new Money(200m);
        var percent = new Percentage(0.25m);
        Assert.Equal(new Money(50m), money * percent);
        Assert.Equal(new Money(50m), percent * money);
    }

    [Fact]
    public void Multiplication_WithInteger_Works()
    {
        var money = new Money(200m);
        Assert.Equal(new Money(400m), money * 2);
        Assert.Equal(new Money(400m), 2 * money);
    }

    [Fact]
    public void Parse_AcceptsInvariantNumericForms()
    {
        Assert.Equal(new Money(1234.50m), Money.Parse("1,234.50"));
        Assert.Equal(new Money(123.40m), Money.Parse(" 123.4 "));
        Assert.Equal(new Money(-10.25m), Money.Parse("-10.25"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("notanumber")]
    [InlineData("$10.00")]
    public void TryParse_InvalidValue_ReturnsFalse(string input)
    {
        Assert.False(Money.TryParse(input, out var result));
        Assert.Equal(default, result);
    }

    [Fact]
    public void Parse_InvalidValue_ThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => Money.Parse("not-a-number"));
    }

    [Fact]
    public void JsonConverter_RoundTripsInvariantValue()
    {
        var money = new Money(12.345m);
        var json = JsonSerializer.Serialize(money);

        Assert.Equal("\"12.34\"", json);
        Assert.Equal(money, JsonSerializer.Deserialize<Money>(json));
    }

    [Theory]
    [InlineData("JPY", "123.5", "124")]
    [InlineData("USD", "123.455", "123.46")]
    [InlineData("KWD", "123.4565", "123.456")]
    [InlineData("CLF", "123.45675", "123.4568")]
    public void CurrencyConstruction_UsesDynamicMinorUnitPrecision(
        string code,
        string input,
        string expected)
    {
        CurrencyCode currency = CurrencyCode.Parse(code);
        Money money = new(decimal.Parse(input, CultureInfo.InvariantCulture), currency);

        Assert.True(money.HasCurrency);
        Assert.Equal(currency, money.Currency);
        Assert.Equal(currency.MinorUnit, money.FractionalDigits);
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), money.Value);
    }

    [Fact]
    public void FromExact_FinalizesOnceWithSelectedRoundingMode()
    {
        CurrencyCode usd = CurrencyCode.Parse("USD");

        Money even = Money.FromExact(
            BigDecimal.Parse("1.005"),
            usd,
            BigDecimalRoundingMode.ToNearestTiesToEven);
        Money away = Money.FromExact(
            BigDecimal.Parse("1.005"),
            usd,
            BigDecimalRoundingMode.ToNearestTiesAwayFromZero);

        Assert.Equal(1.00m, even.Value);
        Assert.Equal(1.01m, away.Value);
    }

    [Fact]
    public void CurrencyParse_PreservesExactInputUntilFinalization()
    {
        CurrencyCode clf = CurrencyCode.Parse("CLF");

        Money even = Money.Parse("1.23445", clf);
        Money away = Money.Parse(
            "1.23445",
            clf,
            BigDecimalRoundingMode.ToNearestTiesAwayFromZero);
        Money grouped = Money.Parse("1,234.5678", clf);

        Assert.Equal(new Money(1.2344m, clf), even);
        Assert.Equal(new Money(1.2345m, clf), away);
        Assert.Equal(new Money(1234.5678m, clf), grouped);
        Assert.Equal(clf, grouped.RequireCurrency());
        Assert.True(Money.TryParse("1.23445", clf, out Money parsed));
        Assert.Equal(even, parsed);
        Assert.False(Money.TryParse("not-an-amount", clf, out _));
        Assert.False(Money.TryParse("1.00", default(CurrencyCode), out _));
        Assert.False(Money.TryParse("1e100", clf, out _));
        Assert.Throws<OverflowException>(() => Money.Parse("1e100", clf));
    }

    [Theory]
    [InlineData("JPY", "2.5", "2")]
    [InlineData("USD", "1.005", "1.00")]
    [InlineData("KWD", "1.2345", "1.234")]
    [InlineData("CLF", "1.23445", "1.2344")]
    public void CurrencyParse_TiesToEvenAtCurrencyScale(
        string currencyCode,
        string input,
        string expected)
    {
        CurrencyCode currency = CurrencyCode.Parse(currencyCode);

        Money parsed = Money.Parse(input, currency);

        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), parsed.Value);
        Assert.Equal(currency, parsed.RequireCurrency());
    }

    [Fact]
    public void CurrencyUnspecified_IsNotUsdAndCannotBeUsedAsAnUnfinalizedHolder()
    {
        Money unspecified = new(1.234m);
        Money usd = new(1.234m, CurrencyCode.Parse("USD"));

        Assert.False(unspecified.HasCurrency);
        Assert.Null(unspecified.Currency);
        Assert.Equal(1.23m, unspecified.Value);
        Assert.NotEqual(unspecified, usd);
        Assert.Throws<InvalidOperationException>(() => unspecified.RequireCurrency());
        Assert.Throws<InvalidOperationException>(() => unspecified + usd);
    }

    [Fact]
    public void ScalarArithmeticNeverChangesCurrencyOrPerformsExchange()
    {
        CurrencyCode usd = CurrencyCode.Parse("USD");
        Money source = new(10m, usd);

        Money scaled = source * 0.9m;

        Assert.Equal(usd, scaled.RequireCurrency());
        Assert.Equal(new Money(9m, usd), scaled);
        Assert.NotEqual(new Money(9m, CurrencyCode.Parse("EUR")), scaled);
    }

    [Fact]
    public void CurrencyArithmetic_RequiresMatchingExplicitIdentity()
    {
        Money usd = new(1.23m, CurrencyCode.Parse("USD"));
        Money usdOther = new(2.34m, CurrencyCode.Parse("USD"));
        Money eur = new(1.23m, CurrencyCode.Parse("EUR"));
        Money legacy = new(1.23m);

        Assert.Equal(new Money(3.57m, CurrencyCode.Parse("USD")), usd + usdOther);
        Assert.Throws<InvalidOperationException>(() => usd + eur);
        Assert.Throws<InvalidOperationException>(() => usd + legacy);
        Assert.Throws<InvalidOperationException>(() => usd.CompareTo(eur));
        Assert.Throws<InvalidOperationException>(() => usd.CalculateRelativePercentageFrom(eur));
        Assert.Throws<InvalidOperationException>(() => Money.CalculateRelativePercentage(usd, eur));
    }

    [Fact]
    public void CurrencyZero_RetainsCurrencyDuringZeroSensitiveOperations()
    {
        CurrencyCode usd = CurrencyCode.Parse("USD");
        Money zero = new(0m, usd);
        Money one = new(1m, usd);

        Assert.Equal(Percentage.Zero, one.CalculateRelativePercentageFrom(zero));
        Assert.Equal(Percentage.Hundred, Money.CalculateRelativePercentage(zero, zero));
        Assert.Equal(new Money(1m, usd), zero + one);
    }

    [Fact]
    public void CurrencyIdentity_ParticipatesInEqualityAndHashing()
    {
        Money legacy = new(1.23m);
        Money usd = new(1.23m, CurrencyCode.Parse("USD"));
        Money eur = new(1.23m, CurrencyCode.Parse("EUR"));

        Assert.NotEqual(legacy, usd);
        Assert.NotEqual(usd, eur);
        Assert.Equal(legacy.Value.GetHashCode(), legacy.GetHashCode());
    }

    [Fact]
    public void CurrencyJson_UsesExplicitObjectWhileLegacyShapeRemainsUnchanged()
    {
        Money legacy = new(12.345m);
        Money kwd = new(12.3456m, CurrencyCode.Parse("KWD"));

        Assert.Equal("\"12.34\"", JsonSerializer.Serialize(legacy));
        string json = JsonSerializer.Serialize(kwd);
        Assert.Equal("{\"amount\":\"12.346\",\"currency\":\"KWD\"}", json);
        Assert.Equal(kwd, JsonSerializer.Deserialize<Money>(json));
    }

    [Fact]
    public void CurrencyJson_StringAmountUsesExactFinalization()
    {
        const string json = "{\"amount\":\"1.23445\",\"currency\":\"CLF\"}";

        Money parsed = JsonSerializer.Deserialize<Money>(json);

        Assert.Equal(new Money(1.2344m, CurrencyCode.Parse("CLF")), parsed);
        Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<Money>("{\"amount\":\"1.00\",\"currency\":\"NOPE\"}"));
    }

    [Fact]
    public void DefaultAndZero_RemainLegacyCurrencyLessValues()
    {
        Assert.Equal(default, Money.Zero);
        Assert.False(default(Money).HasCurrency);
        Assert.Null(default(Money).Currency);
        Assert.Equal("0.00", Money.Zero.ToCurrencyCodeString());
    }

    [Fact]
    public void CurrencyCodeFormatting_IsUnambiguousAndNonUsdWordsAreRejected()
    {
        Money kwd = new(1.234m, CurrencyCode.Parse("KWD"));
        Money usd = new(1.01m, CurrencyCode.Parse("USD"));

        Assert.Equal("KWD 1.234", kwd.ToCurrencyCodeString());
        Assert.Equal("KWD 1.234", kwd.ToCurrency());
        Assert.Equal("KWD 1.234", kwd.ToAccounting());
        Assert.Equal("1.234", kwd.ToNumberString());
        Assert.Equal("1.234", kwd.ToPlainNumberString());
        Assert.Throws<NotSupportedException>(() => kwd.ToWords());
        Assert.Equal("one dollar and one cent", usd.ToWords());
    }

    [Fact]
    public void TypeConverter_ConvertsToAndFromString()
    {
        var converter = TypeDescriptor.GetConverter(typeof(Money));
        var parsedObject = converter.ConvertFrom("12.50");
        var formattedObject = converter.ConvertTo(new Money(12.50m), typeof(string));
        Assert.NotNull(parsedObject);
        Assert.NotNull(formattedObject);
        var parsed = Assert.IsType<Money>(parsedObject);
        var formatted = Assert.IsType<string>(formattedObject);

        Assert.Equal(new Money(12.50m), parsed);
        Assert.Equal("12.50", formatted);

        var cultureIgnored = converter.ConvertTo(null, new CultureInfo("fr-FR"), new Money(1234.5m), typeof(string));
        Assert.Equal("1,234.50", Assert.IsType<string>(cultureIgnored));
    }

    [Fact]
    public void TypeConverter_ConvertToDecimal_AndUnsupportedType_AreStrict()
    {
        var converter = TypeDescriptor.GetConverter(typeof(Money));
        var money = new Money(12.50m);

        var asDecimal = converter.ConvertTo(money, typeof(decimal));
        Assert.Equal(12.50m, Assert.IsType<decimal>(asDecimal));
        Assert.Throws<NotSupportedException>(() => converter.ConvertTo(money, typeof(int)));
    }

    [Fact]
    public void ToWords_ProducesExpectedOutput()
    {
        var money = new Money(123.45m);
        var words = money.ToWords();
        Assert.Equal("one hundred and twenty-three dollars and forty-five cents", words);
    }

    [Fact]
    public void ToWords_WholeDollarValue_DoesNotEmitCents()
    {
        var words = new Money(123m).ToWords();

        Assert.True(words.IndexOf("dollars", StringComparison.Ordinal) >= 0);
        Assert.True(words.IndexOf("cents", StringComparison.Ordinal) < 0);
    }

    [Theory]
    [InlineData("0", "zero dollars")]
    [InlineData("1", "one dollar")]
    [InlineData("2", "two dollars")]
    [InlineData("0.01", "zero dollars and one cent")]
    [InlineData("0.02", "zero dollars and two cents")]
    [InlineData("-0.01", "minus zero dollars and one cent")]
    [InlineData("-1.01", "minus one dollar and one cent")]
    [InlineData("1000001.10", "one million one dollars and ten cents")]
    [InlineData("1001001001", "one billion one million one thousand one dollars")]
    public void ToWords_UsesDocumentedCurrencyGrammar(string input, string expected)
    {
        Assert.Equal(expected, Money.Parse(input).ToWords());
    }

    [Fact]
    public void ToWords_SupportsFullDecimalRangeWithoutPrecisionLoss()
    {
        const string MaximumWords = "seventy-nine octillion two hundred and twenty-eight septillion " +
                                    "one hundred and sixty-two sextillion five hundred and fourteen quintillion " +
                                    "two hundred and sixty-four quadrillion three hundred and thirty-seven trillion " +
                                    "five hundred and ninety-three billion five hundred and forty-three million " +
                                    "nine hundred and fifty thousand three hundred and thirty-five dollars";

        Assert.Equal(MaximumWords, new Money(decimal.MaxValue).ToWords());
        Assert.Equal("minus " + MaximumWords, new Money(decimal.MinValue).ToWords());
    }

    [Theory]
    [InlineData("0.005", "zero dollars")]
    [InlineData("0.015", "zero dollars and two cents")]
    [InlineData("-0.015", "minus zero dollars and two cents")]
    public void ToWords_UsesNormalizedMidpointToEvenAmount(string input, string expected)
    {
        decimal value = decimal.Parse(input, CultureInfo.InvariantCulture);

        Assert.Equal(expected, new Money(value).ToWords());
    }

    [Fact]
    public void CompareTo_ObjectMoney_UsesUnderlyingValue()
    {
        var ten = new Money(10m);

        Assert.Equal(0, ten.CompareTo((object)new Money(10m)));
        Assert.True(ten.CompareTo((object)new Money(11m)) < 0);
        Assert.True(ten.CompareTo((object)new Money(9m)) > 0);
    }

    [Fact]
    public void Unary_Operators_Work()
    {
        var money = new Money(123.45m);
        Assert.Equal(new Money(-123.45m), -money);
        Assert.Equal(new Money(123.45m), +money);
    }
}
