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
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Incursa.Types.Tests;

public sealed class MinorUnitMoneyTests
{
    private static readonly CurrencyCode Usd = CurrencyCode.Parse("USD");
    private static readonly CurrencyCode Eur = CurrencyCode.Parse("EUR");

    [Fact]
    public void Layout_IsMeasuredAtFourAndSixteenBytes()
    {
        Unsafe.SizeOf<CurrencyCode>().ShouldBe(4);
        Unsafe.SizeOf<MinorUnitMoney>().ShouldBe(16);
    }

    [Fact]
    public void Default_IsDetectablyInvalid()
    {
        MinorUnitMoney value = default;

        value.IsValid.ShouldBeFalse();
        Should.Throw<InvalidOperationException>(() => _ = value.Currency);
        Should.Throw<InvalidOperationException>(() => _ = value.MinorUnits);
        Should.Throw<InvalidOperationException>(() => value.ToString());
        Should.Throw<InvalidOperationException>(() => JsonSerializer.Serialize(value));
    }

    [Theory]
    [InlineData("JPY", 0, 123L, "JPY 123")]
    [InlineData("USD", 2, 12345L, "USD 123.45")]
    [InlineData("KWD", 3, -12345L, "KWD -12.345")]
    [InlineData("CLF", 4, 12345L, "CLF 1.2345")]
    public void MinorUnitConstruction_RoundTripsScaleAndCanonicalText(
        string code,
        int scale,
        long minorUnits,
        string canonical)
    {
        CurrencyCode currency = CurrencyCode.Parse(code);
        MinorUnitMoney value = MinorUnitMoney.FromMinorUnits(minorUnits, currency);

        value.IsValid.ShouldBeTrue();
        value.Scale.ShouldBe(scale);
        value.MinorUnits.ShouldBe(minorUnits);
        value.ToString().ShouldBe(canonical);
        MinorUnitMoney.ParseCanonical(canonical).ShouldBe(value);
    }

    [Theory]
    [InlineData(BigDecimalRoundingMode.TowardZero, 100L, -100L)]
    [InlineData(BigDecimalRoundingMode.AwayFromZero, 101L, -101L)]
    [InlineData(BigDecimalRoundingMode.TowardPositiveInfinity, 101L, -100L)]
    [InlineData(BigDecimalRoundingMode.TowardNegativeInfinity, 100L, -101L)]
    [InlineData(BigDecimalRoundingMode.ToNearestTiesToEven, 100L, -100L)]
    [InlineData(BigDecimalRoundingMode.ToNearestTiesAwayFromZero, 101L, -101L)]
    public void Finalization_SupportsEveryRoundingPolicy(
        BigDecimalRoundingMode mode,
        long positive,
        long negative)
    {
        MinorUnitMoney.FromBigDecimal(BigDecimal.Parse("1.005"), Usd, mode).MinorUnits.ShouldBe(positive);
        MinorUnitMoney.FromBigDecimal(BigDecimal.Parse("-1.005"), Usd, mode).MinorUnits.ShouldBe(negative);
    }

    [Fact]
    public void ExactFinalization_RejectsFractionAndScaledOverflow()
    {
        MinorUnitMoney.FromDecimalExact(1.23m, Usd).MinorUnits.ShouldBe(123L);
        Should.Throw<InvalidOperationException>(() => MinorUnitMoney.FromDecimalExact(1.234m, Usd));
        Should.Throw<OverflowException>(() =>
            MinorUnitMoney.FromBigDecimalExact(BigDecimal.Parse("92233720368547758.08"), Usd));
    }

    [Fact]
    public void BoundaryValuesAndCheckedArithmetic_AreExact()
    {
        MinorUnitMoney maximum = MinorUnitMoney.FromMinorUnits(long.MaxValue, Usd);
        MinorUnitMoney minimum = MinorUnitMoney.FromMinorUnits(long.MinValue, Usd);
        MinorUnitMoney one = MinorUnitMoney.FromMinorUnits(1, Usd);
        MinorUnitMoney zero = MinorUnitMoney.FromMinorUnits(0, Usd);

        maximum.MinorUnits.ShouldBe(long.MaxValue);
        minimum.MinorUnits.ShouldBe(long.MinValue);
        zero.MinorUnits.ShouldBe(0L);
        (-one).MinorUnits.ShouldBe(-1L);
        Should.Throw<OverflowException>(() => _ = maximum + one);
        Should.Throw<OverflowException>(() => _ = minimum - one);
        Should.Throw<OverflowException>(() => _ = -minimum);
    }

    [Fact]
    public void ArithmeticComparisonEqualityAndHash_RequireCurrencyIdentity()
    {
        MinorUnitMoney left = MinorUnitMoney.FromMinorUnits(120, Usd);
        MinorUnitMoney right = MinorUnitMoney.FromMinorUnits(30, Usd);
        MinorUnitMoney eur = MinorUnitMoney.FromMinorUnits(30, Eur);

        (left + right).MinorUnits.ShouldBe(150L);
        (left - right).MinorUnits.ShouldBe(90L);
        (left > right).ShouldBeTrue();
        left.CompareTo(right).ShouldBeGreaterThan(0);
        left.ShouldBe(MinorUnitMoney.FromMinorUnits(120, Usd));
        left.GetHashCode().ShouldBe(MinorUnitMoney.FromMinorUnits(120, Usd).GetHashCode());
        left.ShouldNotBe(MinorUnitMoney.FromMinorUnits(120, Eur));
        Should.Throw<InvalidOperationException>(() => _ = left + eur);
        Should.Throw<InvalidOperationException>(() => left.CompareTo(eur));
    }

    [Fact]
    public void Sum_UsesWidenedIntermediateAndChecksOnlyFinalResult()
    {
        MinorUnitMoney[] canceling =
        [
            MinorUnitMoney.FromMinorUnits(long.MaxValue, Usd),
            MinorUnitMoney.FromMinorUnits(1, Usd),
            MinorUnitMoney.FromMinorUnits(-1, Usd),
        ];

        MinorUnitMoney.Sum(canceling, Usd).MinorUnits.ShouldBe(long.MaxValue);
        Should.Throw<OverflowException>(() => MinorUnitMoney.Sum(
            [
                MinorUnitMoney.FromMinorUnits(long.MaxValue, Usd),
                MinorUnitMoney.FromMinorUnits(1, Usd),
            ],
            Usd));
        Should.Throw<InvalidOperationException>(() => MinorUnitMoney.Sum(
            [MinorUnitMoney.FromMinorUnits(1, Eur)],
            Usd));
    }

    [Fact]
    public void MultiplyAndDivide_FinalizeWithoutPrematureNativeDecimalRounding()
    {
        MinorUnitMoney oneCent = MinorUnitMoney.FromMinorUnits(1, Usd);
        MinorUnitMoney third = MinorUnitMoney.FromMinorUnits(100, Usd)
            .DivideAndFinalize(BigDecimal.Parse("3"), BigDecimalRoundingMode.ToNearestTiesToEven);
        MinorUnitMoney product = oneCent.MultiplyAndFinalize(
            BigDecimal.Parse("1.005"),
            BigDecimalRoundingMode.ToNearestTiesAwayFromZero);

        third.MinorUnits.ShouldBe(33L);
        product.MinorUnits.ShouldBe(1L);

        MinorUnitMoney highPrecision = MinorUnitMoney.FromMinorUnits(9_000_000_000_000_001, Usd);
        highPrecision.MultiplyAndFinalize(
                BigDecimal.Parse("1.0000000000000001"),
                BigDecimalRoundingMode.ToNearestTiesToEven)
            .MinorUnits.ShouldBe(9_000_000_000_000_002L);
    }

    [Theory]
    [InlineData("USD 1.2")]
    [InlineData("USD 01.20")]
    [InlineData("USD 1,20")]
    [InlineData("usd 1.20")]
    [InlineData("USD 1.200")]
    [InlineData("USD 1.20 ")]
    [InlineData("USD -0.00")]
    public void CanonicalParsing_RejectsNonCanonicalOrAmbiguousText(string text)
    {
        MinorUnitMoney.TryParseCanonical(text, out MinorUnitMoney result).ShouldBeFalse();
        result.ShouldBe(default);
        Should.Throw<FormatException>(() => MinorUnitMoney.ParseCanonical(text));
    }

    [Fact]
    public void LocalizedParsingAndFormatting_UseOnlyTheSelectedCulture()
    {
        var brazil = CultureInfo.GetCultureInfo("pt-BR");
        MinorUnitMoney value = MinorUnitMoney.ParseLocalized(
            "1.234,56",
            CurrencyCode.Parse("BRL"),
            brazil,
            BigDecimalRoundingMode.ToNearestTiesToEven);

        value.MinorUnits.ShouldBe(123456L);
        value.ToLocalizedString(brazil).ShouldBe("1.234,56");
        value.ToString().ShouldBe("BRL 1234.56");
        Should.Throw<FormatException>(() => MinorUnitMoney.ParseLocalized(
            "1.234,56",
            CurrencyCode.Parse("BRL"),
            CultureInfo.InvariantCulture,
            BigDecimalRoundingMode.ToNearestTiesToEven));
    }

    [Fact]
    public void Json_RoundTripsLosslesslyAndRejectsMissingOrUndefinedCurrency()
    {
        MinorUnitMoney value = MinorUnitMoney.FromMinorUnits(-12345, CurrencyCode.Parse("KWD"));
        string json = JsonSerializer.Serialize(value);

        json.ShouldBe("{\"amount\":\"-12.345\",\"currency\":\"KWD\"}");
        JsonSerializer.Deserialize<MinorUnitMoney>(json).ShouldBe(value);
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<MinorUnitMoney>("{\"amount\":\"1.00\"}"));
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<MinorUnitMoney>("{\"amount\":\"1.00\",\"currency\":null}"));
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<MinorUnitMoney>("{\"amount\":\"1.00\",\"currency\":\"\"}"));
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<MinorUnitMoney>("{\"amount\":1.00,\"currency\":\"USD\"}"));
    }

    [Theory]
    [InlineData("JPY", 123L)]
    [InlineData("USD", 12345L)]
    [InlineData("KWD", -12345L)]
    [InlineData("CLF", 12345L)]
    public void ExistingMoneyParity_IsLosslessForOverlappingFinalizedValues(string code, long minorUnits)
    {
        CurrencyCode currency = CurrencyCode.Parse(code);
        MinorUnitMoney compact = MinorUnitMoney.FromMinorUnits(minorUnits, currency);
        Money existing = Money.FromExact(
            compact.ToBigDecimalExact(),
            currency,
            BigDecimalRoundingMode.ToNearestTiesToEven);

        existing.ToBigDecimalExact().ShouldBe(compact.ToBigDecimalExact());
        existing.RequireCurrency().ShouldBe(compact.Currency);
    }

    [Fact]
    public void ExistingDecimalMoneyHasAConsiderablyWiderFinalizedRange()
    {
        Money existing = new(decimal.MaxValue, Usd);

        existing.Value.ShouldBe(decimal.MaxValue);
        Should.Throw<OverflowException>(() =>
            MinorUnitMoney.FromDecimalExact(decimal.MaxValue, Usd));
    }
}
