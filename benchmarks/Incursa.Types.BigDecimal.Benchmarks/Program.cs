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
using System.Numerics;
using System.Runtime.CompilerServices;
using Incursa;

const int Iterations = 200_000;
Console.WriteLine(
    $"CurrencyCode size {Unsafe.SizeOf<CurrencyCode>()} bytes; " +
    $"Money size {Unsafe.SizeOf<Money>()} bytes; " +
    $"Money128 size {Unsafe.SizeOf<Money128>()} bytes; " +
    $"BigMoney size {Unsafe.SizeOf<BigMoney>()} bytes");
BigDecimal left = BigDecimal.Parse("12345678901234567890.125");
BigDecimal right = BigDecimal.Parse("2500.25");
BigDecimal terminatingDivisor = BigDecimal.Parse("125");
BigDecimal multiplier = BigDecimal.Parse("1.075");
BigDecimal divisor = BigDecimal.Parse("3");
CurrencyCode usd = CurrencyCode.Parse("USD");
Money moneyLeft = Money.FromMinorUnits(123456, usd);
Money moneyRight = Money.FromMinorUnits(7890, usd);
Money128 wideLeft = moneyLeft;
Money128 wideRight = moneyRight;
BigMoney bigLeft = moneyLeft;
BigMoney bigRight = moneyRight;
BigMoney bigArrayLeft = BigMoney.FromMinorUnits((BigInteger)long.MaxValue * 10, usd);
BigMoney bigArrayRight = BigMoney.FromMinorUnits((BigInteger)long.MaxValue * 2, usd);
Money[] moneyValues = Enumerable.Repeat(moneyLeft, 16).ToArray();
Money128[] wideValues = Enumerable.Repeat(wideLeft, 16).ToArray();
BigMoney[] bigValues = Enumerable.Repeat(bigLeft, 16).ToArray();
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
Measure("money-construct", () => sink = Money.FromDecimal(1234.567m, usd, BigDecimalRoundingMode.ToNearestTiesToEven));
Measure("money128-construct", () => sink = Money128.FromDecimal(1234.567m, usd, BigDecimalRoundingMode.ToNearestTiesToEven));
Measure("big-small-final", () => sink = BigMoney.FromDecimal(1234.567m, usd, BigDecimalRoundingMode.ToNearestTiesToEven));
Measure("big-small-units", () => sink = BigMoney.FromMinorUnits(123456, usd));
Measure("big-array-units", () => sink = BigMoney.FromMinorUnits((BigInteger)long.MaxValue * 10, usd));
Measure("money-parse", () => sink = Money.ParseCanonical("USD 1234.56"));
Measure("money128-parse", () => sink = Money128.ParseCanonical("USD 1234.56"));
Measure("big-parse", () => sink = BigMoney.ParseCanonical("USD 1234.56"));
Measure("money-format", () => sink = moneyLeft.ToString());
Measure("money128-format", () => sink = wideLeft.ToString());
Measure("big-format", () => sink = bigLeft.ToString());
Measure("money-add", () => sink = moneyLeft + moneyRight);
Measure("money128-add", () => sink = wideLeft + wideRight);
Measure("big-small-add", () => sink = bigLeft + bigRight);
Measure("big-array-add", () => sink = bigArrayLeft + bigArrayRight);
Measure("money-compare", () => sink = moneyLeft.CompareTo(moneyRight));
Measure("money128-compare", () => sink = wideLeft.CompareTo(wideRight));
Measure("big-compare", () => sink = bigLeft.CompareTo(bigRight));
Measure("money-hash", () => sink = moneyLeft.GetHashCode());
Measure("money128-hash", () => sink = wideLeft.GetHashCode());
Measure("big-hash", () => sink = bigLeft.GetHashCode());
Measure("money-aggregate", () => sink = Money.Sum(moneyValues, usd));
Measure("money128-aggr", () => sink = Money128.Sum(wideValues, usd));
Measure("big-aggregate", () => sink = BigMoney.Sum(bigValues, usd));
Measure("money-multiply", () => sink = moneyLeft.MultiplyAndFinalize(multiplier, BigDecimalRoundingMode.ToNearestTiesToEven));
Measure("money128-mult", () => sink = wideLeft.MultiplyAndFinalize(multiplier, BigDecimalRoundingMode.ToNearestTiesToEven));
Measure("big-multiply", () => sink = bigLeft.MultiplyAndFinalize(multiplier, BigDecimalRoundingMode.ToNearestTiesToEven));
Measure("money-divide", () => sink = moneyLeft.DivideAndFinalize(divisor, BigDecimalRoundingMode.ToNearestTiesToEven));
Measure("money128-divide", () => sink = wideLeft.DivideAndFinalize(divisor, BigDecimalRoundingMode.ToNearestTiesToEven));
Measure("big-divide", () => sink = bigLeft.DivideAndFinalize(divisor, BigDecimalRoundingMode.ToNearestTiesToEven));
Measure("money-property", () => sink = (moneyLeft.MinorUnits, moneyLeft.Currency));
Measure("money128-prop", () => sink = (wideLeft.MinorUnits, wideLeft.Currency));
Measure("big-property", () => sink = (bigLeft.MinorUnits, bigLeft.Currency));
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
