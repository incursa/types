---
workbench:
  type: spec
  workItems:
    - TASK-0012
  codeRefs:
    - Incursa.Types/Primitives/MinorUnitMoney.cs
    - Incursa.Types/Primitives/CurrencyCode.cs
    - Incursa.Types/Primitives/Money.cs
  pathHistory: []
  path: /docs/30-contracts/minor-unit-money-evaluation.md
---

# Minor-unit Money evaluation

## Status and scope

`MinorUnitMoney` is a provisional parallel type for evaluating a signed
64-bit minor-unit representation. It does not replace, rename, forward,
obsolete, or change `Money`. Adoption, consumer migration, publication, and
release remain separate decisions.

The type represents finalized money. Exact calculation intermediates belong
in `BigDecimal` or a calculation-specific result. Allocation, tax, rate
provenance, exchange, cash rounding, reconciliation, and line-versus-total
policy remain outside the fundamental value.

## Value contract

Each valid value contains:

- one canonical `CurrencyCode`;
- one checked signed 64-bit count of that currency's minor units.

There is no per-value scale. `CurrencyCode.MinorUnit` supplies the scale.
`default(MinorUnitMoney)` has no currency and is invalid; operations and
serialization fail rather than infer USD or another ambient currency.

The supported scale range is zero through four. This covers the current
canonical ISO catalog and deliberately excludes broader custom-currency
precision until custom identity, metadata versioning, and scale authority are
defined. ISO minor-unit precision is not a cash increment: a five-cent cash
rule is an explicit settlement policy, not a scale of two value invariant.

Addition, subtraction, negation, comparison, equality, and hashing operate on
finalized values. Arithmetic and ordering require identical currencies.
Overflow is checked. `Sum` uses a widened `BigInteger` accumulator and checks
the signed 64-bit bound only for the finalized total, so canceling inputs do
not cause false intermediate overflow.

Multiplication and division accept `BigDecimal` operands and a named
`BigDecimalRoundingMode`. Multiplication remains exact until finalization;
division rounds the exact quotient only at the currency scale. The type has no
exchange operation and never treats a numeric multiplier as an exchange rate.

## Creation and finalization

Use `FromMinorUnits` when the source contract already supplies authoritative
minor units. Use `FromDecimalExact` or `FromBigDecimalExact` when rounding is
forbidden. Use `FromDecimal` or `FromBigDecimal` with an explicit rounding
mode when finalization is intentionally lossy.

All six `BigDecimalRoundingMode` values are supported. Invalid enum values,
undefined currency, unsupported scale, fractional exact input, and a finalized
count outside `Int64` are rejected.

## Text, JSON, and database boundaries

The lossless canonical text is `CCC amount`, using the uppercase canonical
currency code and invariant fixed-scale amount, for example `BRL 1234.56` or
`JPY -5`. Canonical parsing is strict: alternate case, grouping, extra zeros,
localized punctuation, whitespace variants, and negative zero are not
canonical persistence forms.

Localized display and input require an explicit `CultureInfo`. The parser
uses only that culture's decimal and grouping rules. It does not guess whether
comma or period is the decimal separator. Brazilian `1.234,56` is therefore a
valid `pt-BR` display/input and not invariant canonical text.

JSON uses an object whose `amount` and `currency` properties are strings:

```json
{"amount":"1234.56","currency":"BRL"}
```

Missing, null, undefined, numeric, noncanonical, or unrecognized currency
values fail. Serialization never persists a generator index or other
process-local identifier.

The preferred relational shape is a non-null `BIGINT` minor-unit column plus
a non-null canonical three-character currency column, with both treated as
one domain value. A decimal amount plus currency column is also usable only
through an explicit finalization policy. A numeric database value without
currency metadata must remain unresolved source data; it must not silently
become either `Money` or `MinorUnitMoney`.

## Range

The positive and negative limits are asymmetric because `Int64.MinValue` has
one more unit of magnitude:

| Scale | Maximum | Minimum |
| ---: | ---: | ---: |
| 0 | 9,223,372,036,854,775,807 | -9,223,372,036,854,775,808 |
| 2 | 92,233,720,368,547,758.07 | -92,233,720,368,547,758.08 |
| 3 | 9,223,372,036,854,775.807 | -9,223,372,036,854,775.808 |
| 4 | 922,337,203,685,477.5807 | -922,337,203,685,477.5808 |

Scale four is the binding standard-currency ceiling. The range is ample for
ordinary transactions but can fail for hyperinflated nominal values,
enterprise-wide or multi-entity consolidated balances, historical imports
with inconsistent units, custom currencies with greater precision, and
unfinalized products or sums. Widened intermediates prevent false overflow;
they cannot make an out-of-range finalized value valid.

The existing decimal-backed `Money` accepts substantially larger finalized
magnitudes. Replacing it would therefore turn some currently valid values into
overflow failures and would require deliberate adapters at every numeric,
JSON, and database boundary.

## Layout and generator relationship

The intended x64 layout is a four-byte `CurrencyCode`, an eight-byte signed
minor-unit count, and normal CLR alignment, measured as 16 bytes. Layout tests
must continue to measure both types rather than treating field arithmetic as a
runtime guarantee.

The current production `CurrencyCode` is the canonical contract and remains
the prototype's currency type. A Generator 4 catalog proof is relevant only
to feasibility: Generator 4.0.0 emits a four-byte index-backed catalog value,
but those indexes are implementation details and must never be persisted as
currency identity. Replacing `CurrencyCode` with a generated catalog is out
of scope.

## Recommendation and replacement gates

The prototype is technically viable, but replacement of `Money` should be a
no-go by default. A 16-byte value is attractive in very large in-memory arrays
and makes exact finalized arithmetic inexpensive, but the narrower range,
mandatory conversion machinery, strict invalid default, and new persistence
contract are material costs. The current evidence does not establish that an
eight-byte saving over the currency-aware decimal representation solves a
measured production constraint.

Reconsider replacement only when all of these gates are satisfied:

1. representative production workloads demonstrate a material memory,
   allocation, cache, or throughput benefit;
2. real data is profiled by currency and proves the scale-specific range is
   adequate, including imports and consolidated balances;
3. JSON and database contracts are versioned with explicit amount and
   currency metadata and migration/rollback plans;
4. every consumer has explicit adapters and no path infers currency;
5. Financial Calculations owns explicit rate, exchange, allocation, and
   rounding/finalization policy around the value;
6. compatibility, package, specification, and previous-consumer checks pass;
7. the owner separately approves the breaking contract and migration.

Until then, retain `Money` as the released authority and treat
`MinorUnitMoney` only as evaluation code.
