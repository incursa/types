---
workbench:
  type: doc
  workItems: []
  codeRefs: []
  pathHistory: []
  path: /docs/spec/types/PhoneNumber.md
---

# PhoneNumber Behavioral Specification

- Type: `PhoneNumber`
- Namespace: `Incursa`
- Status: `Draft`
- Last Updated: `2026-12-02`

## Domain Purpose
Represents one structurally valid canonical E.164 telephone number with optional
region metadata supplied by an integration parser.

## Canonical Value Model
- Backing representation: canonical E.164 text with optional region metadata.
- Canonical string representation: E.164 format (for example `+14155552671`).
- Equality/comparison basis: Normalized E.164 value.

## Input Contract
### Accepted
- Core accepts a leading `+` followed by 2 through 15 ASCII digits.
- `Incursa.Types.PhoneNumbers` accepts regional and international forms that
  libphonenumber can parse and validate, then returns the core `PhoneNumber`.

### Rejected
- Core rejects null, empty, whitespace, missing-plus, non-digit, and out-of-range
  length values.
- The optional parser also rejects values that libphonenumber cannot parse or
  does not consider possible and valid for its numbering-plan data.

## Normalization Rules
- Core preserves already-canonical E.164 text and does not infer a region,
  allocation, validity, reachability, or callability claim.
- The optional parser normalizes accepted input to E.164 and attaches the
  region code reported by libphonenumber.

## Public API Behavior
### Construction
- Core `Parse` and `FromE164` enforce only the bounded E.164 structural contract.
- `PhoneNumberParser.Parse(value, defaultRegion)` is the opt-in regional parser;
  it returns this same core type and does not introduce another phone value.

### Parse/TryParse
- `TryParse` never throws and returns `false`/`null` on invalid input.
- `Parse` delegates to validated parsing and throws type-appropriate exceptions on invalid input.

### Formatting/ToString
- `ToString()` returns canonical representation.

### Converters/Serialization
- JSON and type converters round-trip canonical values.
- Invalid converter inputs fail fast with explicit exceptions.

## Error Contracts
- Core null/whitespace input raises `ArgumentException`; malformed structural
  input raises `FormatException`.
- The optional parser raises `ArgumentException` for a missing value or default
  region and wraps parsing failures or invalid-number results in
  `FormatException`.

## Compatibility Notes
- Core parsing is dependency-free and accepts canonical E.164 text only.
  Consumers needing regional parsing, numbering-plan validity, or region
  inference add `Incursa.Types.PhoneNumbers` and call `PhoneNumberParser.Parse`.
- Canonical E.164 equality and JSON text remain the shared wire identity across
  the core and optional paths.
- Other behavior changes from current runtime semantics require an entry in
  `docs/spec/compat-decisions.md`.

## Test Requirements
- Required scenario IDs for traceability:
  - PHONENUMBER-CONSTRUCT-001
  - PHONENUMBER-PARSE-001
  - PHONENUMBER-TRYPARSE-001
  - PHONENUMBER-FORMAT-001
  - PHONENUMBER-CONVERT-001
