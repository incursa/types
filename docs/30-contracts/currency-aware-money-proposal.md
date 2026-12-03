---
workbench:
  type: spec
  workItems:
    - TASK-0012
  codeRefs:
    - Incursa.Types/Primitives/Money.cs
    - Incursa.Types/Primitives/CurrencyCode.cs
  pathHistory: []
  path: /docs/30-contracts/currency-aware-money-proposal.md
---

# Currency-aware Money proposal

> This proposal is retained as design history. The adopted contract is the
> minor-unit three-type family specified in `docs/spec/types/Money.md` and
> evaluated in `docs/30-contracts/minor-unit-money-evaluation.md`.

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
- Baseline `CurrencyCode` carried code, numeric code, and embedded minor unit.
  Because it was a record struct, all three fields participated in equality;
  the packed candidate retains the same logical identity through one value.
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
| Evolve Money with optional compact explicit currency | Legacy source/API/wire behavior can remain; raw layout changes | Decimal-backed finalized value; 0/2/3/4 minor units; BigDecimal only at explicit calculation boundaries | Recommended and proven at 24 bytes on x64 |
| Replace Money with BigDecimal-backed type | Broad behavioral and serialization break | Supports unnecessary finalized range and scale; duplicates existing exact numeric primitive | Rejected without new evidence |

## Recommended public contract

The bounded candidate adds, without removing existing members:

```csharp
new Money(decimal value, CurrencyCode currency)
new Money(decimal value, CurrencyCode currency, BigDecimalRoundingMode mode)
Money.FromExact(BigDecimal value, CurrencyCode currency, BigDecimalRoundingMode mode)
Money.Parse(string value, CurrencyCode currency, BigDecimalRoundingMode mode)

bool HasCurrency { get; }
CurrencyCode? Currency { get; }
CurrencyCode RequireCurrency()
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

## Compact currency identity

The proving representation keeps `decimal` unchanged and stores one four-byte
`CurrencyCode` beside it. CurrencyCode packs standard ISO identity as follows:

- value `0`: currency unknown/unspecified; never USD;
- bits 0–14: three uppercase A–Z characters at five bits each;
- bits 15–17: the finalized minor-unit precision selected from the catalog;
- bits 18–29: reserved;
- bit 30: standard ISO category;
- bit 31: reserved for a future reviewed custom category.

The public `Code`, `NumericCode`, and `MinorUnit` behavior remains recognizable.
The alphabetic code is decoded from the packed identity, numeric code is
resolved from the shared versioned catalog, and the packed minor unit avoids a
catalog/string allocation in ordinary Money arithmetic while binding the
finalized scale to the value. Money no longer stores a string reference,
duplicated numeric-code integer, or separate `hasCurrency` Boolean. No unsafe
layout directive or custom decimal arithmetic is used.

`Unsafe.SizeOf<CurrencyCode>()` is 4 bytes and `Unsafe.SizeOf<Money>()` is 24
bytes on the verified x64 runtime. A regression test enforces CurrencyCode at
four bytes and Money at or below the reviewed 24-byte target.

Custom currencies remain a design contract, not a process-local registry
handle. A future custom identity needs a canonical namespace and code plus a
versioned catalog that assigns a stable, never-reused identifier in the custom
category and detects conflicts. Serialization must carry a deterministic
external identity sufficient to resolve that catalog entry across processes.
Truncating a hash into the remaining bits is not collision-free and is not an
accepted identity. The current proving implementation therefore supports zero
and the embedded standard ISO catalog only; custom Money construction remains
blocked until that contract is reviewed.

Currency-aware parsing retains invariant input as `BigDecimal` until the
currency scale and rounding mode are applied. It also accepts the legacy
invariant grouped numeric form. `TryParse` returns `false` for malformed,
unrepresentable, invalid-currency, and invalid-rounding inputs. Explicit JSON
string amounts use the same exact path rather than parsing to `decimal` first.

## Missing currency at data boundaries

Absence of currency means **unknown or unspecified**, never USD. The ingestion
rule depends on what the source actually guarantees:

| Source state | Required handling |
| --- | --- |
| amount and currency columns are present | Parse/finalize them together with `Money.Parse(text, currency)` or `new Money(decimal, currency)` |
| currency is defined by the account, ledger, file, or job | Resolve that context first, then construct Money; record that provenance outside Money |
| currency is genuinely unknown | Retain the raw `decimal`/`BigDecimal` and nullable currency metadata outside Money; do not finalize or invent USD |
| known legacy two-decimal finalized value | `new Money(decimal)` remains supported as currency-unspecified compatibility data |

The last case is deliberately not a holding area for arbitrary unresolved
amounts: the legacy constructor immediately rounds to two decimals. A KWD or
CLF source can therefore lose information if it is first placed in legacy
Money. `RequireCurrency()` provides a fail-fast guard before currency-required
processing. Currency-unspecified Money cannot be combined or compared with an
explicit-currency value.

## Calculation boundary

`BigDecimal` is the exact finite-decimal intermediate. Algorithms retain
separate `BigDecimal` values and an explicit `CurrencyCode`, then call
`Money.FromExact` once at their declared finalization boundary. Rates and unit
prices remain numeric inputs, not `Money`. Line-versus-total stages,
allocation residual order, settlement/cash increments, and reconciliation are
Financial Calculations policies, not `Money` state.

Money provides no exchange operation. Multiplication by a numeric scalar keeps
the source currency and cannot produce a target-currency value. FX conversion
requires a separately owned exchange-rate operation with explicit source and
target currencies, rate provenance/effective time, intermediate precision,
and a target finalization policy. Adding USD to EUR remains an error; applying
a decimal scalar to USD still returns USD and must not be presented as EUR.

For authoritative finalized invoice lines, sum `Money` values. For calculated
unrounded lines, sum `BigDecimal` values under an explicit total-stage policy,
finalize once, and expose reconciliation against any displayed finalized
lines.

## Compatibility finding

The candidate is source-compatible for legacy calls, preserves legacy JSON,
passes the existing test suite, restores as a package with zero runtime
dependencies, and runs a pre-split compiled consumer unchanged through the
existing forwarder. These facts do not prove universal binary compatibility.

Adding currency state changes the managed value-type layout. The first proving
candidate measured 40 bytes because it embedded CurrencyCode's string and
metadata fields plus a Boolean. The revised packed candidate measures 24 bytes
on x64: the unchanged 16-byte decimal plus a four-byte compact CurrencyCode and
normal managed alignment. Unsafe/native layout, interop, raw-memory persistence,
and consumers that assumed 16 bytes remain breaking surfaces. The owner
acknowledged that impact on 2026-11-29 and prioritized correctness and ease of
use for the known primary consumer. No package publication or unrelated
breaking change is authorized by that direction.

## BigDecimal correctness and performance evidence

The existing BigDecimal suites cover bounded parsing, malformed and oversized
input, canonical formatting, exact decimal/integer conversion, arithmetic,
every rounding mode, non-terminating division failure, Decimal38 comparison to
`SqlDecimal`, and independent generated vectors. The hosted Types quality gate
also runs coverage and mutation testing.

The unchanged benchmark harness was rerun on 2026-11-29 after the packed Money
slice. Representative operations remained in the same allocation classes as
the 2026-11-27 baseline: parse 1,551 ns / 192 B, format 332 ns / 112 B, add 990
ns / 416 B, multiply 647 ns / 424 B, exact divide 696 ns / 312 B, rounded divide
1,030 ns / 488 B, and quantize 523 ns / 336 B per operation. Stopwatch results
are workstation evidence rather than a cross-machine performance guarantee;
no BigDecimal implementation changed in this slice. The detailed comparison is
recorded in `docs/60-tracking/bigdecimal-baseline-benchmark-2026-11-27.md`.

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
| exact CLF text `1.23445`, ties-to-even | CLF `1.2344`; no pre-rounding through decimal |
| database amount with absent currency | remains unresolved raw numeric data; no implicit USD |
| packed identity zero | currency unknown/unspecified; never USD |
| standard CurrencyCode/Money layout | 4 bytes / 24 bytes on verified x64 runtime |
| unsupported custom code | rejected pending deterministic custom identity contract |
| legacy Money passed into currency-required flow | `RequireCurrency()` fails |
| USD multiplied by numeric `0.9` | scaled USD; never EUR or an implicit exchange |
| default Money | equal to legacy zero; no currency |
| three finalized USD `0.34` lines | USD `1.02` |
| three exact USD `0.335` inputs under total-stage policy | USD `1.00`, with stage disclosed |
| BigDecimal beyond decimal range | explicit finalization overflow; no approximation |

## Owner direction and choices still required

- The 24-byte packed layout is the preferred proving direction; release and
  migration notes still must disclose the change from the 16-byte legacy value.
- Approve a deterministic/versioned custom-currency identity and catalog
  contract before custom values are stored in Money.
- Confirm the explicit-currency JSON property names and whether numeric amount
  tokens are accepted in addition to canonical strings.
- Confirm CurrencyCode identity semantics if metadata snapshots can vary.
- Select initial Financial Calculations line/total policies and reconciliation
  result contract.
- Approve a historical metadata snapshot contract before claims of reproducible
  historical currency precision.
