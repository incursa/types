---
workbench:
  type: spec
  workItems:
    - TASK-0012
  codeRefs:
    - Incursa.Types/Primitives/Money.cs
    - Incursa.Types/Primitives/Money128.cs
    - Incursa.Types/Primitives/BigMoney.cs
    - Incursa.Types/Primitives/CurrencyCode.cs
  pathHistory: []
  path: /docs/30-contracts/minor-unit-money-evaluation.md
---

# Minor-unit money design evaluation

## Decision

Use a three-tier finalized money family:

- `Money` stores an `Int64` minor-unit count and is the default.
- `Money128` stores an `Int128` minor-unit count on modern .NET targets.
- `BigMoney` stores a `BigInteger` minor-unit count for arbitrary precision.

The family shares currency identity, scale authority, construction,
finalization, arithmetic, parsing, formatting, JSON, and conversion semantics.
The representations differ only in finalized range, layout, allocation
behavior, and target availability.

## Why the family is preferable to one universal representation

An `Int64` value provides the best density and predictable allocation profile
for transaction processing, imports, ledgers, and large arrays. Its scale-four
ceiling remains 922,337,203,685,477.5807, which is large but not universal.

`Int128` provides a practically enormous fixed range without variable
magnitude allocations. It is appropriate when a caller wants predictable
storage while exceeding the ordinary range. It is unavailable to the
`netstandard2.0` target, so `Money128` is a modern-target API.

`BigInteger` permits the finalized count to grow to database- or
application-selected precision. Its inline struct is not a free substitute
for `Money`: on x64 it is larger before currency is added, and values outside
its small inline range reference separately allocated immutable magnitude
arrays. Arithmetic over array-backed values can create new arrays, increasing
memory use, cache misses, and garbage collection. That cost is acceptable for
an explicit arbitrary-precision type but is not imposed on the default.

## Calculation boundary

Exact integer aggregation can widen to `BigInteger` regardless of the final
representation. Multiplication, division, percentages, rates, allocation,
tax, and exchange can produce fractional minor units and therefore continue
through `BigDecimal` or a calculation-specific exact representation. An
explicit rounding mode finalizes the result into the selected money type.

`BigMoney` does not make `BigDecimal` obsolete: arbitrary integer range and
arbitrary finite-decimal precision solve different problems.

## Interoperability

Lossless widening is implicit. Narrowing is explicit and checked. JSON and
canonical text always contain currency and amount. Database mappings are
deliberate:

- `Money`: `BIGINT` minor units plus currency is preferred.
- `Money128`: decimal precision 39 is required for the complete domain.
- `BigMoney`: precision is capped by the selected database column or stored in
  an explicitly versioned text/binary representation.

A database decimal without currency metadata never silently becomes money.

## Adoption criteria

The family is suitable for release only when:

1. the breaking removal of currency-less Money is assigned an appropriate
   major version and consumer migration plan;
2. JSON and database adapters preserve currency and exact minor-unit counts;
3. all three types remain behaviorally conformant through shared tests;
4. the modern-target-only `Money128` surface is clearly documented;
5. benchmarks cover inline and array-backed `BigMoney`, not only small values;
6. package, specification, Workbench, and previous-consumer checks identify
   the expected breaking boundary without unrelated regressions.

The smaller default representation is worthwhile only when consumers value
density and predictable allocation. `BigMoney` remains available when range
matters more than those properties, so the family does not require one global
tradeoff.
