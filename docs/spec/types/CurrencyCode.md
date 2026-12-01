---
workbench:
  type: doc
  workItems: []
  codeRefs: []
  pathHistory: []
  path: /docs/spec/types/CurrencyCode.md
---

# CurrencyCode Behavioral Specification

- Type: `CurrencyCode`
- Namespace: `Incursa`
- Status: `Draft`
- Last Updated: `2026-11-28`
- Native specification: `SPEC-TYPES-CUR-0001`
- Native requirements: `REQ-TYPES-CUR-0001` through `REQ-TYPES-CUR-0026`

## Domain Purpose
Represents one canonical currency identity from a reproducible embedded
ISO-4217-derived snapshot. The type carries alpha code, numeric code, and minor
unit metadata; it does not define monetary, cash-rounding, or historical policy.

## Canonical Value Model
- Backing representation: Uppercase alpha code plus numeric and minor-unit metadata from the selected snapshot.
- Canonical string representation: Uppercase 3-letter code (for example `USD`).
- Equality/hash basis: Canonical alpha code and its deterministic snapshot metadata.
- `default(CurrencyCode)` is an invalid sentinel with a null code and zero metadata; no constructor or parse path produces it.

## Input Contract
### Accepted
- A snapshot member supplied as three ASCII letters in any casing, optionally surrounded by whitespace.

### Rejected
- `null`, empty, whitespace-only, non-three-letter, or catalog-absent values.
- Historical/withdrawn codes absent from the selected snapshot.

## Normalization Rules
- Trim leading/trailing whitespace and apply invariant uppercase before lookup.
- Culture and supplied format providers do not affect parsing or formatting.

## Public API Behavior
### Construction
- The constructor and `Parse` return the same canonical value for accepted input.
- Invalid constructor/`Parse` input throws `ArgumentException` with parameter `code` on the constructor path.

### Parse/TryParse
- `TryParse` never throws for ordinary invalid input, returns `false`, and assigns `default`.
- Provider overloads preserve the provider-independent behavior.

### Formatting/ToString
- Valid values format as the canonical alpha code. Insufficient destinations return `false` with zero characters written.
- The invalid default sentinel formats as the empty string and succeeds into an empty destination.

### Converters/Serialization
- JSON writes valid values as canonical strings and the invalid default sentinel as `null`.
- JSON reads accepted strings and rejects null or invalid strings with `JsonException`.
- The type converter round-trips valid strings and delegates unsupported source/destination types to the base converter.

## Metadata contract
- `MetadataRevision` is `incursa-types-currency-metadata-1` for this snapshot.
- The snapshot contains 179 canonical rows; canonical `alpha,numeric,minor` rows hash to SHA-256 `263c7bfeee3075ab371c0c75bef09e52181b740d06317d396dd41d8e0fa77464`.
- Repository history traces the embedded table to commit `ef246776fa3ed724289666091bea535d57c7e3fc`; that commit did not record the external publication date.
- Any membership, numeric-code, or minor-unit change requires a new metadata revision, a compatibility record, independent source evidence, and regression vectors.
- `MinorUnit` is reproducible snapshot metadata only. It is not a cash denomination, rounding mandate, jurisdictional rule, or effective-dated historical answer.

## Package ownership and compatibility
- `CurrencyCode` is defined by `Incursa.Types` in namespace `Incursa`.
- The removed `Incursa.Types.Primitives` assembly is not retained as a
  compatibility package; consumers of that assembly identity must recompile.
- The .NET 10 asset keeps modern framework interfaces. The .NET Standard 2.0
  asset keeps concrete string-based parsing without those interfaces.
- Consumers must not introduce a competing currency type or metadata catalog.

## Error Contracts
- Invalid constructor/parse input raises `ArgumentException`; invalid JSON raises `JsonException`; `TryParse` returns `false`.

## Compatibility Notes
- Valid-value API and JSON behavior remains source compatible.
- Assembly-qualified `Incursa.CurrencyCode, Incursa.Types` identity must resolve through the full-package type forwarder.
- The default sentinel now has explicit nonthrowing formatting while retaining JSON `null`; this corrective behavior requires review before release.

## Test Requirements
- Required scenario IDs for traceability:
  - CURRENCYCODE-CONSTRUCT-001
  - CURRENCYCODE-PARSE-001
  - CURRENCYCODE-TRYPARSE-001
  - CURRENCYCODE-FORMAT-001
  - CURRENCYCODE-CONVERT-001
  - CURRENCYCODE-DEFAULT-001
  - CURRENCYCODE-METADATA-001
  - CURRENCYCODE-OWNERSHIP-001
  - CURRENCYCODE-FORWARDING-001
  - CURRENCYCODE-PACKAGE-CLOSURE-001
