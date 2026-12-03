// Copyright (c) Samuel McAravey
// Licensed under the Apache License, Version 2.0 (the "License");

using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Incursa.Types.Tests;

public sealed class MoneyFamilyTests
{
    private static readonly CurrencyCode Usd = CurrencyCode.Parse("USD");
    private static readonly CurrencyCode Eur = CurrencyCode.Parse("EUR");

    [Fact]
    public void Layouts_AreMeasured()
    {
        Unsafe.SizeOf<CurrencyCode>().ShouldBe(4);
        Unsafe.SizeOf<Money>().ShouldBe(16);
        Unsafe.SizeOf<BigMoney>().ShouldBe(IntPtr.Size == 8 ? 24 : 12);
#if NET7_0_OR_GREATER
        Unsafe.SizeOf<Money128>().ShouldBe(32);
#endif
    }

    [Fact]
    public void Defaults_AreInvalidForEveryRepresentation()
    {
        default(Money).IsValid.ShouldBeFalse();
        default(BigMoney).IsValid.ShouldBeFalse();
        Should.Throw<InvalidOperationException>(() => _ = default(Money).Currency);
        Should.Throw<InvalidOperationException>(() => _ = default(BigMoney).Currency);
#if NET7_0_OR_GREATER
        default(Money128).IsValid.ShouldBeFalse();
        Should.Throw<InvalidOperationException>(() => _ = default(Money128).Currency);
#endif
    }

    [Theory]
    [InlineData("JPY", 123L, "JPY 123")]
    [InlineData("USD", 12345L, "USD 123.45")]
    [InlineData("KWD", -12345L, "KWD -12.345")]
    [InlineData("CLF", 12345L, "CLF 1.2345")]
    public void CanonicalMinorUnitRoundTripsCoverScaleZeroThroughFour(string code, long units, string canonical)
    {
        CurrencyCode currency = CurrencyCode.Parse(code);
        Money money = Money.FromMinorUnits(units, currency);
        BigMoney big = BigMoney.FromMinorUnits(units, currency);

        money.ToString().ShouldBe(canonical);
        big.ToString().ShouldBe(canonical);
        Money.ParseCanonical(canonical).ShouldBe(money);
        BigMoney.ParseCanonical(canonical).ShouldBe(big);
#if NET7_0_OR_GREATER
        Money128 wide = Money128.FromMinorUnits(units, currency);
        wide.ToString().ShouldBe(canonical);
        Money128.ParseCanonical(canonical).ShouldBe(wide);
#endif
    }

    [Theory]
    [InlineData(BigDecimalRoundingMode.TowardZero, 100L, -100L)]
    [InlineData(BigDecimalRoundingMode.AwayFromZero, 101L, -101L)]
    [InlineData(BigDecimalRoundingMode.TowardPositiveInfinity, 101L, -100L)]
    [InlineData(BigDecimalRoundingMode.TowardNegativeInfinity, 100L, -101L)]
    [InlineData(BigDecimalRoundingMode.ToNearestTiesToEven, 100L, -100L)]
    [InlineData(BigDecimalRoundingMode.ToNearestTiesAwayFromZero, 101L, -101L)]
    public void EveryFinalizationPolicyIsShared(BigDecimalRoundingMode mode, long positive, long negative)
    {
        Money.FromBigDecimal(BigDecimal.Parse("1.005"), Usd, mode).MinorUnits.ShouldBe(positive);
        BigMoney.FromBigDecimal(BigDecimal.Parse("1.005"), Usd, mode).MinorUnits.ShouldBe(new BigInteger(positive));
        Money.FromBigDecimal(BigDecimal.Parse("-1.005"), Usd, mode).MinorUnits.ShouldBe(negative);
        BigMoney.FromBigDecimal(BigDecimal.Parse("-1.005"), Usd, mode).MinorUnits.ShouldBe(new BigInteger(negative));
#if NET7_0_OR_GREATER
        Money128.FromBigDecimal(BigDecimal.Parse("1.005"), Usd, mode).MinorUnits.ShouldBe((Int128)positive);
        Money128.FromBigDecimal(BigDecimal.Parse("-1.005"), Usd, mode).MinorUnits.ShouldBe((Int128)negative);
#endif
    }

    [Fact]
    public void FixedRepresentationsCheckBoundariesWhileBigMoneyGrows()
    {
        Money max = Money.FromMinorUnits(long.MaxValue, Usd);
        Money min = Money.FromMinorUnits(long.MinValue, Usd);
        Money one = Money.FromMinorUnits(1, Usd);
        Should.Throw<OverflowException>(() => _ = max + one);
        Should.Throw<OverflowException>(() => _ = min - one);
        Should.Throw<OverflowException>(() => _ = -min);
        ((BigMoney)max + one).MinorUnits.ShouldBe((BigInteger)long.MaxValue + 1);
        (-((BigMoney)min)).MinorUnits.ShouldBe(-(BigInteger)long.MinValue);

#if NET7_0_OR_GREATER
        Money128 wideMax = Money128.FromMinorUnits(Int128.MaxValue, Usd);
        Money128 wideMin = Money128.FromMinorUnits(Int128.MinValue, Usd);
        Money128 wideOne = Money128.FromMinorUnits(Int128.One, Usd);
        Should.Throw<OverflowException>(() => _ = wideMax + wideOne);
        Should.Throw<OverflowException>(() => _ = wideMin - wideOne);
        Should.Throw<OverflowException>(() => _ = -wideMin);
        ((BigMoney)wideMax + wideOne).MinorUnits.ShouldBe((BigInteger)Int128.MaxValue + 1);
        (-((BigMoney)wideMin)).MinorUnits.ShouldBe(-(BigInteger)Int128.MinValue);
#endif
    }

    [Fact]
    public void ArithmeticComparisonAndAggregationRequireCurrencyIdentity()
    {
        Money left = Money.FromMinorUnits(120, Usd);
        Money right = Money.FromMinorUnits(30, Usd);
        Money eur = Money.FromMinorUnits(30, Eur);

        (left + right).MinorUnits.ShouldBe(150);
        (left - right).MinorUnits.ShouldBe(90);
        (left > right).ShouldBeTrue();
        Should.Throw<InvalidOperationException>(() => _ = left + eur);
        Should.Throw<InvalidOperationException>(() => left.CompareTo(eur));

        Money.Sum(
            [Money.FromMinorUnits(long.MaxValue, Usd), Money.FromMinorUnits(1, Usd), Money.FromMinorUnits(-1, Usd)],
            Usd).MinorUnits.ShouldBe(long.MaxValue);
        Should.Throw<OverflowException>(() => Money.Sum(
            [Money.FromMinorUnits(long.MaxValue, Usd), Money.FromMinorUnits(1, Usd)],
            Usd));

#if NET7_0_OR_GREATER
        Money128.Sum(
            [Money128.FromMinorUnits(Int128.MaxValue, Usd), Money128.FromMinorUnits(Int128.One, Usd), Money128.FromMinorUnits(-Int128.One, Usd)],
            Usd).MinorUnits.ShouldBe(Int128.MaxValue);
        Should.Throw<OverflowException>(() => Money128.Sum(
            [Money128.FromMinorUnits(Int128.MaxValue, Usd), Money128.FromMinorUnits(Int128.One, Usd)],
            Usd));
#endif
    }

    [Fact]
    public void WideningIsImplicitAndNarrowingIsExplicitAndChecked()
    {
        Money regular = Money.FromMinorUnits(long.MaxValue, Usd);
        BigMoney arbitrary = regular;
        ((Money)arbitrary).ShouldBe(regular);
        Should.Throw<OverflowException>(() => _ = (Money)BigMoney.FromMinorUnits((BigInteger)long.MaxValue + 1, Usd));

#if NET7_0_OR_GREATER
        Money128 wide = regular;
        BigMoney fromWide = wide;
        ((Money)wide).ShouldBe(regular);
        ((Money128)fromWide).ShouldBe(wide);
        Should.Throw<OverflowException>(() => _ = (Money)Money128.FromMinorUnits((Int128)long.MaxValue + 1, Usd));
        Should.Throw<OverflowException>(() => _ = (Money128)BigMoney.FromMinorUnits((BigInteger)Int128.MaxValue + 1, Usd));
#endif
    }

    [Fact]
    public void BigMoneySupportsValuesBeyondDecimalAndInt128()
    {
        BigInteger units = BigInteger.Parse(new string('9', 65), CultureInfo.InvariantCulture);
        BigMoney value = BigMoney.FromMinorUnits(units, Usd);

        value.MinorUnits.ShouldBe(units);
        BigMoney.ParseCanonical(value.ToString()).ShouldBe(value);
        Should.Throw<OverflowException>(() => value.ToDecimalExact());

        CultureInfo english = CultureInfo.GetCultureInfo("en-US");
        string localized = value.ToLocalizedString(english);
        BigMoney.ParseLocalized(
            localized,
            Usd,
            english,
            BigDecimalRoundingMode.ToNearestTiesToEven).ShouldBe(value);
    }

    [Fact]
    public void MultiplyAndDivideUseExactWidenedIntermediates()
    {
        Money highPrecision = Money.FromMinorUnits(9_000_000_000_000_001, Usd);
        highPrecision.MultiplyAndFinalize(
            BigDecimal.Parse("1.0000000000000001"),
            BigDecimalRoundingMode.ToNearestTiesToEven).MinorUnits.ShouldBe(9_000_000_000_000_002);

        BigMoney huge = BigMoney.FromMinorUnits(BigInteger.Pow(10, 50), Usd);
        huge.DivideAndFinalize(BigDecimal.Parse("4"), BigDecimalRoundingMode.ToNearestTiesToEven)
            .MinorUnits.ShouldBe(BigInteger.Pow(10, 50) / 4);
    }

    [Fact]
    public void LocalizedAndCanonicalParsingRemainDeliberatelySeparate()
    {
        CultureInfo brazil = CultureInfo.GetCultureInfo("pt-BR");
        Money localized = Money.ParseLocalized(
            "1.234,56", CurrencyCode.Parse("BRL"), brazil, BigDecimalRoundingMode.ToNearestTiesToEven);

        localized.MinorUnits.ShouldBe(123456);
        localized.ToLocalizedString(brazil).ShouldBe("1.234,56");
        localized.ToString().ShouldBe("BRL 1234.56");
        Money.TryParseCanonical("BRL 1.234,56", out _).ShouldBeFalse();
    }

    [Fact]
    public void JsonIsLosslessAndRequiresCurrency()
    {
        Money money = Money.FromMinorUnits(-12345, CurrencyCode.Parse("KWD"));
        BigMoney big = money;

        JsonSerializer.Serialize(money).ShouldBe("{\"amount\":\"-12.345\",\"currency\":\"KWD\"}");
        JsonSerializer.Deserialize<Money>(JsonSerializer.Serialize(money)).ShouldBe(money);
        JsonSerializer.Deserialize<BigMoney>(JsonSerializer.Serialize(big)).ShouldBe(big);
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<Money>("{\"amount\":\"1.00\"}"));
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<BigMoney>("{\"amount\":\"1.00\",\"currency\":null}"));
#if NET7_0_OR_GREATER
        Money128 wide = money;
        JsonSerializer.Deserialize<Money128>(JsonSerializer.Serialize(wide)).ShouldBe(wide);
#endif
    }
}
