---
workbench:
  type: contract
  workItems:
    - TASK-0012
  codeRefs:
    - Incursa.Types.Primitives/Money.cs
    - Incursa.Types.Primitives/CurrencyCode.cs
  pathHistory: []
  path: /docs/30-contracts/currency-aware-money-proposal.md
---

# Currency-aware Money proposal

## Status and authority

This is a draft owner-decision packet and bounded proving contract for TY-12
and FIN-06. It does not revise the Approved Money behavioral specification,
approve a breaking change, publish a package, or authorize deletion of the
provisional Financial Calculations `MonetaryAmount`.

The observed baselines are Types `4bb4f1573826a511cb12ea87f1deedd997b2eb3c`
and Financial Calculations PR #2 head
`b135353f87fa22c084978eb3bbab6352640b16ad`. The existing Money contract is
decimal-backed and rounds every construction/operation result to two digits,
midpoint-to-even. The prototype `MonetaryAmount` instead couples exact
`BigDecimal` values to `CurrencyCode` and quantizes only when asked.

## Facts established by source review

- `Money(decimal)`, legacy parsers, operators, equality, formatting, words,
  converters, default/zero behavior, and JSON string output are established
  observable behavior.
- `CurrencyCode` carries code, numeric code, and embedded minor unit. Because
  it is a record struct, all three fields currently participate in equality.
- `CurrencyCode.MetadataRevision` names the package snapshot, but a
  `CurrencyCode` value does not carry that revision and cannot reproduce a
  different historical snapshot.
- SIX is the ISO 4217 Maintenance Agency. Its current and historical lists are
  separate and are changed by dated amendments. Amendment 180 moved BGN to
  the historical list effective 2026-01-01. The current embedded catalog still
  accepts BGN, so its revision label is not sufficient evidence of current or
  historical applicability.
- Oracle Fusion distinguishes transaction precision, extended calculation
  precision, and minimum accountable unit. They are separate concepts; a
  currency minor unit is not an invoice line/total policy or a cash-rounding
  increment.
- The Financial Calculations invoice prototype sums three exact USD `0.335`
  lines and rounds once to `1.00`. Three authoritative finalized lines of
  `0.34` instead total `1.02`. Neither rule is universal; the selected stage is
  business/calculation policy.

Primary references:

- SIX, ISO 4217 data standards and current/historical list authority:
  https://www.six-group.com/en/products-services/financial-information/market-reference-data/data-standards.html
- SIX ISO 4217 Amendment 180:
  https://www.six-group.com/dam/download/financial-information/data-center/iso-currrency/amendments/dl-currency-iso-amendment-180.pdf
- Oracle Fusion currency precision definitions:
  https://docs.oracle.com/en/cloud/saas/financials/26a/fafcf/what-s-the-difference-between-precision-extended-precision-and.html

## Candidate comparison

| Candidate | Compatibility | Precision and semantics | Authority outcome |
| --- | --- | --- | --- |
| Keep legacy Money and retain public `MonetaryAmount` | No change to Money | Exact intermediate and finalized values remain conflated; two permanent amount authorities | Rejected as the destination |
| Wrap two-decimal Money with currency | Money unchanged | Cannot represent JPY/KWD/CLF correctly and loses pre-finalization precision | Rejected |
| Evolve Money with optional explicit currency | Legacy source/API/wire behavior can remain; value-type layout grows | Decimal-backed finalized value; 0/2/3/4 minor units; BigDecimal only at explicit calculation boundaries | Recommended, subject to layout/major-version review |
| Replace Money with BigDecimal-backed type | Broad behavioral and serialization break | Supports unnecessary finalized range and scale; duplicates existing exact numeric primitive | Rejected without new evidence |

## Recommended public contract

The bounded candidate adds, without removing existing members:

```csharp
new Money(decimal value, CurrencyCode currency)
new Money(decimal value, CurrencyCode currency, BigDecimalRoundingMode mode)
Money.FromExact(BigDecimal value, CurrencyCode currency, BigDecimalRoundingMode mode)

bool HasCurrency { get; }
CurrencyCode? Currency { get; }
int FractionalDigits { get; }
BigDecimal ToBigDecimalExact()
string ToCurrencyCodeString()
```

Legacy values remain currency-less and use two digits/midpoint-to-even. No
legacy value is silently assigned USD. Explicit-currency values finalize to
`CurrencyCode.MinorUnit`. Same-currency arithmetic re-finalizes at that scale;
different currencies and legacy/explicit combinations fail. Currency identity
participates in equality and hashing. `default(Money)` and `Money.Zero` remain
equal legacy values.

Legacy JSON remains the invariant numeric string. Explicit-currency JSON is an
object with invariant string `amount` and ISO `currency`. This makes the new
identity explicit without changing old payloads. Non-USD values reject the
legacy English dollar/cent word formatter; explicit localization is future
work, not an implicit label substitution.

## Calculation boundary

`BigDecimal` is the exact finite-decimal intermediate. Algorithms retain
separate `BigDecimal` values and an explicit `CurrencyCode`, then call
`Money.FromExact` once at their declared finalization boundary. Rates and unit
prices remain numeric inputs, not `Money`. Line-versus-total stages,
allocation residual order, settlement/cash increments, and reconciliation are
Financial Calculations policies, not `Money` state.

For authoritative finalized invoice lines, sum `Money` values. For calculated
unrounded lines, sum `BigDecimal` values under an explicit total-stage policy,
finalize once, and expose reconciliation against any displayed finalized
lines.

## Compatibility finding

The candidate is source-compatible for legacy calls, preserves legacy JSON,
passes the existing test suite, restores as a package with zero runtime
dependencies, and runs a pre-split compiled consumer unchanged through the
existing forwarder. These facts do not prove universal binary compatibility.

Adding currency state increases the managed value-type layout. Direct
measurement on x64 showed `Unsafe.SizeOf<Money>()` increasing from 16 bytes at
baseline `4bb4f15` to 40 bytes in the candidate. Unsafe/native layout, interop,
raw-memory persistence, and consumers that assumed a fixed size are therefore
breaking surfaces. This candidate must
not ship as an ordinary minor release until the owner accepts a major-version
boundary or selects a different reviewed representation. Ordinary managed IL
consumer success is necessary but not sufficient evidence.

## Metadata and historical reproduction

Money should store currency identity, not a mutable catalog or a free-form
metadata revision label. Exact historical reproduction requires a separate,
immutable metadata snapshot/resolver whose revision actually supplied the
minor unit. Until that Types-owned contract exists, Financial Calculations
must reject a claimed metadata revision that cannot be bound to the scale used
for finalization; it must not label current metadata with an arbitrary
historical string.

## Proposed MonetaryAmount migration

1. Merge/release no candidate without owner review of layout, JSON, equality,
   default, and versioning evidence.
2. Add Money-based overloads to Financial Calculations while retaining the
   provisional type for source compatibility.
3. Move exact intermediates to explicit `BigDecimal` parameters/local state;
   return finalized `Money` from result boundaries.
4. Add explicit adapters that require a rounding mode when converting an
   arbitrary `MonetaryAmount` to Money. Conversion from finalized Money to an
   exact intermediate is lossless.
5. Deprecate and later remove `MonetaryAmount` only in a separately reviewed
   major version after all public algorithms and consumers migrate.

## Independent conformance scenarios

| Scenario | Expected result |
| --- | --- |
| Legacy `new Money(1.005m)` | `1.00`, currency-less, unchanged JSON `"1.00"` canonical behavior |
| JPY `123.5`, ties-to-even | JPY `124` |
| USD `123.455`, ties-to-even | USD `123.46` |
| KWD `123.4565`, ties-to-even | KWD `123.456` |
| CLF `123.45675`, ties-to-even | CLF `123.4568` |
| USD `1.005`, ties-away | USD `1.01` |
| USD plus EUR | classified mixed-currency failure |
| USD plus legacy Money | classified missing-currency failure |
| explicit KWD JSON round trip | amount and currency preserved |
| default Money | equal to legacy zero; no currency |
| three finalized USD `0.34` lines | USD `1.02` |
| three exact USD `0.335` inputs under total-stage policy | USD `1.00`, with stage disclosed |
| BigDecimal beyond decimal range | explicit finalization overflow; no approximation |

## Owner choices still required

- Accept a major-version/layout boundary for the evolved struct, or request a
  different compatibility tradeoff.
- Confirm the explicit-currency JSON property names and whether numeric amount
  tokens are accepted in addition to canonical strings.
- Confirm CurrencyCode identity semantics if metadata snapshots can vary.
- Select initial Financial Calculations line/total policies and reconciliation
  result contract.
- Approve a historical metadata snapshot contract before claims of reproducible
  historical currency precision.
