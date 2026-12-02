---
workbench:
  type: spec
  workItems:
    - TASK-0003
    - TASK-0012
  codeRefs:
    - Incursa.Types/Primitives/Money.cs
    - Incursa.Types/Primitives/Money128.cs
    - Incursa.Types/Primitives/BigMoney.cs
  pathHistory: []
  path: /docs/spec/types/Money.md
---

# Money family behavioral specification

- Type: `Money`
- Namespace: `Incursa`
- Status: `Draft`
- Last Updated: `2026-12-02`
- Defining package: `Incursa.Types`

## Domain purpose

The money family represents finalized monetary amounts as signed counts of a
defined currency's minor units. It is not an arbitrary-precision calculation
accumulator and does not own exchange, tax, allocation, cash-increment, rate,
or line-versus-total policy.

## Canonical Value Model

| Type | Minor-unit representation | Availability | Intended use |
| --- | --- | --- | --- |
| `Money` | `Int64` | all package targets | default operational value |
| `Money128` | `Int128` | .NET 7 or later | fixed-width extended range |
| `BigMoney` | `BigInteger` | all package targets | arbitrary-precision finalized value |

`CurrencyCode.MinorUnit` supplies the scale. Values do not store a second
scale. The supported currency scale range is zero through four. ISO minor-unit
precision is distinct from a cash increment such as 0.05.

## Input Contract

Accepted input supplies a defined canonical currency together with an exact
minor-unit count, native decimal, bounded `BigDecimal`, canonical text, or an
explicitly cultured display string. Decimal and `BigDecimal` finalization is
either exact or names a rounding policy.

Undefined currency, unsupported scale, mixed currency, malformed or
noncanonical persistence text, unrepresentable exact input, and fixed-width
overflow are rejected. Numeric input never implies a currency.

## Normalization Rules

Every value is normalized to the scale supplied by `CurrencyCode.MinorUnit`.
Canonical text emits exactly that number of fractional digits. Negative zero
normalizes to zero. Exact construction never rounds; lossy construction
rounds once with the explicitly selected `BigDecimalRoundingMode`.

## Validity and identity

Every valid value has a defined `CurrencyCode`. `default(T)` is detectably
invalid and throws when its currency, amount, text, arithmetic, comparison, or
serialization is requested. There is no USD default or ambient currency
inference.

Equality and hashing include both the exact minor-unit count and currency.
Ordering, addition, subtraction, negation, and aggregation require valid
values. Binary arithmetic and ordering require identical currencies.

## Public API Behavior

### Construction and finalization

`FromMinorUnits` accepts an authoritative finalized count. `FromDecimalExact`
and `FromBigDecimalExact` reject input that is not already representable at the
currency scale. `FromDecimal` and `FromBigDecimal` require an explicit
`BigDecimalRoundingMode` and round once at finalization.

Fixed-width operations are checked. `Money.Sum` and `Money128.Sum` use a
`BigInteger` accumulator and check the destination bound only for the final
result, preventing false intermediate overflow when later inputs cancel.
`BigMoney.Sum` remains arbitrary precision, subject to runtime resource limits.

Multiplication and division accept an explicit `BigDecimal` operand and
rounding policy. They retain widened decimal precision until finalization.
Rates and exchange remain separate domain inputs and operations.

### Conversions

Lossless widening conversions are implicit:

```text
Money -> Money128 -> BigMoney
Money ------------> BigMoney
```

Potentially lossy narrowing conversions are explicit and checked:

```text
BigMoney -> Money128 -> Money
BigMoney ----------------> Money
```

Every conversion preserves the exact currency and minor-unit count. No
conversion rounds, changes scale, or exchanges currency.

### Text and JSON

Canonical persistence text is strict invariant `CCC amount`, such as
`BRL 1234.56`, `JPY -5`, or `CLF 1.2345`. The amount always has exactly the
currency scale. Alternate case, grouping, excess fractional zeros, localized
punctuation, whitespace variants, and negative zero are not canonical.

Localized parsing and formatting require an explicit `CultureInfo` and use
only that culture. They never guess whether comma or period is a decimal
separator. Canonical parsing remains separate from localized display input.

JSON is an object with string properties:

```json
{"amount":"1234.56","currency":"BRL"}
```

Missing, null, numeric, noncanonical, or unrecognized currency/amount values
are rejected. Serialization persists the canonical currency code, never a
generator index or process-local identifier.

### Database boundaries

The preferred `Money` shape is a non-null `BIGINT` minor-unit column plus a
non-null canonical currency column. Decimal/numeric storage is valid only with
an explicit scale and currency column. A numeric database value without
currency metadata must remain unresolved source data.

`Money128` requires up to 39 decimal digits for its complete signed domain;
engines limited to 38 digits cannot persist the entire range in a decimal
column. `BigMoney` persistence is always bounded by the selected database even
though its in-memory representation is arbitrary precision. Database adapters
must validate the engine-specific precision rather than imply an unlimited
column contract.

### Range and layout

`Money` limits by reference scale are:

| Scale | Maximum | Minimum |
| ---: | ---: | ---: |
| 0 | 9,223,372,036,854,775,807 | -9,223,372,036,854,775,808 |
| 2 | 92,233,720,368,547,758.07 | -92,233,720,368,547,758.08 |
| 3 | 9,223,372,036,854,775.807 | -9,223,372,036,854,775.808 |
| 4 | 922,337,203,685,477.5807 | -922,337,203,685,477.5808 |

On the verified x64 runtime, `CurrencyCode` is 4 bytes, `Money` is 16 bytes,
`Money128` is 32 bytes, and the inline `BigMoney` struct is 24 bytes.
`BigMoney` values whose minor-unit magnitude is outside the `BigInteger`
inline range also reference a separately allocated magnitude array. Layout
tests measure these values because CLR layout and `BigInteger` internals are
runtime implementation details.

## Error Contracts

`Money` can overflow for hyperinflated nominal values, consolidated ledgers,
large imports, or custom currencies beyond the supported scale. `Money128`
provides a fixed-width escape hatch. `BigMoney` removes numeric overflow from
finalized integer counts but introduces magnitude-dependent allocations,
execution cost, garbage-collection pressure, and resource-exhaustion limits.
None of the representations removes the need for widened fractional
intermediates and explicit rounding policy.

Invalid defaults and currency mismatches throw `InvalidOperationException`.
Fixed-width range failures throw `OverflowException`. Exact fractional input
throws `InvalidOperationException`. Canonical parse failures throw
`FormatException`; their `TryParseCanonical` counterparts return `false` and
`default`. Invalid JSON throws `JsonException`.

## Compatibility Notes

The family replaces the released currency-optional decimal representation and
is therefore a major-version source, binary, layout, and wire-contract change.
Currency-less constructors, implicit USD assumptions, numeric-only JSON, and
decimal-backed equality are not compatibility modes. Consumers must migrate
amount and currency together.

`Money128` is absent from `netstandard2.0`; `Money` and `BigMoney` remain
available there. Lossless conversions preserve currency and minor units across
target frameworks.

## Test Requirements

Conformance tests cover measured layout, invalid defaults, scale 0/2/3/4,
signed boundaries, checked fixed-width overflow, all rounding policies,
currency mismatch, widened aggregation, multiply/divide finalization,
canonical and localized parsing, JSON, conversion direction, 65-digit
`BigMoney`, and both inline and array-backed performance profiles.
