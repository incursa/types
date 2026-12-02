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

using System.Diagnostics;
using System.Runtime.CompilerServices;
using Incursa;

const int Iterations = 200_000;
Console.WriteLine(
    $"CurrencyCode size {Unsafe.SizeOf<CurrencyCode>()} bytes; " +
    $"Money size {Unsafe.SizeOf<Money>()} bytes; " +
    $"MinorUnitMoney size {Unsafe.SizeOf<MinorUnitMoney>()} bytes");
BigDecimal left = BigDecimal.Parse("12345678901234567890.125");
BigDecimal right = BigDecimal.Parse("2500.25");
BigDecimal terminatingDivisor = BigDecimal.Parse("125");
BigDecimal multiplier = BigDecimal.Parse("1.075");
BigDecimal divisor = BigDecimal.Parse("3");
CurrencyCode usd = CurrencyCode.Parse("USD");
Money moneyLeft = new(1234.56m, usd);
Money moneyRight = new(78.90m, usd);
MinorUnitMoney compactLeft = MinorUnitMoney.FromMinorUnits(123456, usd);
MinorUnitMoney compactRight = MinorUnitMoney.FromMinorUnits(7890, usd);
Money[] moneyValues = Enumerable.Repeat(moneyLeft, 16).ToArray();
MinorUnitMoney[] compactValues = Enumerable.Repeat(compactLeft, 16).ToArray();
object? sink = null;

Measure("bigdecimal-parse", () => sink = BigDecimal.Parse("12345678901234567890.125"));
Measure("bigdecimal-format", () => sink = left.ToString());
Measure("bigdecimal-compare", () => sink = left.CompareTo(right));
Measure("bigdecimal-hash", () => sink = left.GetHashCode());
Measure("bigdecimal-add", () => sink = left + right);
Measure("bigdecimal-multiply", () => sink = left * right);
Measure("bigdecimal-divide", () => sink = left / terminatingDivisor);
Measure(
    "bigdecimal-div-rnd",
    () => sink = left.DivideRounded(right, 6, BigDecimalRoundingMode.ToNearestTiesToEven));
Measure("bigdecimal-quantize", () => sink = left.Quantize(2, BigDecimalRoundingMode.ToNearestTiesToEven));
Measure("bigdecimal-property", () => sink = (left.Coefficient, left.Exponent));

Console.WriteLine();
Measure("money-construct", () => sink = new Money(1234.567m, usd));
Measure(
    "compact-construct",
    () => sink = MinorUnitMoney.FromDecimal(
        1234.567m,
        usd,
        BigDecimalRoundingMode.ToNearestTiesToEven));
Measure("money-parse", () => sink = Money.Parse("1234.56", usd));
Measure("compact-parse", () => sink = MinorUnitMoney.ParseCanonical("USD 1234.56"));
Measure("money-format", () => sink = moneyLeft.ToCurrencyCodeString());
Measure("compact-format", () => sink = compactLeft.ToString());
Measure("money-add", () => sink = moneyLeft + moneyRight);
Measure("compact-add", () => sink = compactLeft + compactRight);
Measure("money-compare", () => sink = moneyLeft.CompareTo(moneyRight));
Measure("compact-compare", () => sink = compactLeft.CompareTo(compactRight));
Measure("money-hash", () => sink = moneyLeft.GetHashCode());
Measure("compact-hash", () => sink = compactLeft.GetHashCode());
Measure("money-aggregate", () => sink = moneyValues.Sum());
Measure("compact-aggregate", () => sink = MinorUnitMoney.Sum(compactValues, usd));
Measure("money-multiply", () => sink = moneyLeft * 1.075m);
Measure(
    "compact-multiply",
    () => sink = compactLeft.MultiplyAndFinalize(multiplier, BigDecimalRoundingMode.ToNearestTiesToEven));
Measure("money-divide", () => sink = moneyLeft / 3m);
Measure(
    "compact-divide",
    () => sink = compactLeft.DivideAndFinalize(divisor, BigDecimalRoundingMode.ToNearestTiesToEven));
Measure("money-property", () => sink = (moneyLeft.Value, moneyLeft.Currency));
Measure("compact-property", () => sink = (compactLeft.MinorUnits, compactLeft.Currency));
GC.KeepAlive(sink);

void Measure(string name, Action operation)
{
    for (int i = 0; i < 10_000; i++)
    {
        operation();
    }

    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();
    long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
    var stopwatch = Stopwatch.StartNew();
    for (int i = 0; i < Iterations; i++)
    {
        operation();
    }

    stopwatch.Stop();
    long allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
    double nanosecondsPerOperation = stopwatch.Elapsed.TotalNanoseconds / Iterations;
    double bytesPerOperation = (double)allocated / Iterations;
    Console.WriteLine($"{name,-16} {nanosecondsPerOperation,10:F1} ns/op {bytesPerOperation,10:F1} B/op");
}
