---
workbench:
  type: doc
  workItems:
    - TASK-0007
  codeRefs:
    - benchmarks/Incursa.Types.BigDecimal.Benchmarks/Program.cs
  path: /docs/60-tracking/bigdecimal-baseline-benchmark-2026-11-27.md
  pathHistory: []
---

# BigDecimal baseline benchmark 2026-11-27

## Purpose

Record the pre-optimization BigInteger implementation baseline required by
`REQ-TYPES-NUM-0032`. These figures qualify direction and regression risk;
they are not a statistically rigorous hardware comparison and do not justify
a fixed-width storage path by themselves.

## Method

- Command: `dotnet run --project benchmarks/Incursa.Types.BigDecimal.Benchmarks/Incursa.Types.BigDecimal.Benchmarks.csproj -c Release`
- Runtime roll-forward: `DOTNET_ROLL_FORWARD=Major` because this workstation
  has .NET 9+ but not the repository's pinned .NET 8 runtime.
- Each case: 10,000 warm-up calls, forced collection, then 200,000 measured
  calls using `Stopwatch` and thread allocation counters.
- Operand: `12345678901234567890.125`; secondary operands are representative
  bounded exact values. Results are retained through a sink.
- Local workstation result captured on 2026-11-27; CI supplies correctness and
  portability evidence, not timing comparability.

## Baseline

| Case | ns/op | B/op |
| --- | ---: | ---: |
| parse | 1,288.8 | 192.0 |
| format | 337.6 | 112.0 |
| compare | 565.2 | 136.0 |
| hash | 56.7 | 24.0 |
| add | 1,315.4 | 416.0 |
| multiply | 600.9 | 424.0 |
| divide exact | 586.5 | 312.0 |
| divide rounded | 1,008.1 | 488.0 |
| quantize | 573.4 | 336.0 |
| coefficient/exponent access | 27.5 | 40.0 |

## Decision

Keep the owned normalized BigInteger representation. No fixed-width fast path
is selected in TY-07: there is no competing implementation or end-to-end
Tabular column benchmark demonstrating a material benefit with identical
failure semantics. TY-10 can use this harness plus typed-column measurements
when evaluating integration performance.

## TY-12 packed-Money rerun — 2026-11-29

The same harness and workstation were used after the currency-aware Money
candidate moved to a compact CurrencyCode. BigDecimal implementation code did
not change. `Unsafe.SizeOf<CurrencyCode>()` was 4 bytes and
`Unsafe.SizeOf<Money>()` was 24 bytes.

| Case | 2026-11-27 ns/op | TY-12 ns/op | TY-12 B/op | Direction |
| --- | ---: | ---: | ---: | --- |
| parse | 1,288.8 | 1,550.7 | 192.0 | +20.3% |
| format | 337.6 | 332.2 | 112.0 | -1.6% |
| compare | 565.2 | 350.4 | 136.0 | -38.0% |
| hash | 56.7 | 57.8 | 24.0 | +1.9% |
| add | 1,315.4 | 989.9 | 416.0 | -24.7% |
| multiply | 600.9 | 646.5 | 424.0 | +7.6% |
| divide exact | 586.5 | 696.1 | 312.0 | +18.7% |
| divide rounded | 1,008.1 | 1,029.5 | 488.0 | +2.1% |
| quantize | 573.4 | 522.6 | 336.0 | -8.9% |
| coefficient/exponent access | 27.5 | 24.1 | 40.0 | -12.4% |

The allocation counts are unchanged from the baseline for every case. Timing
movement is mixed and this Stopwatch harness is not a statistically controlled
cross-run benchmark; it shows no broad regression or evidence justifying a
speculative BigDecimal rewrite. Parse and exact-divide timing remain candidates
for future repeated BenchmarkDotNet measurement if end-to-end workloads show a
material bottleneck.
