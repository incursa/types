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
Represents one project-canonical, E.164-shaped telephone-number value with
optional region metadata supplied by an integration parser.

## Canonical Value Model
- Backing representation: project-canonical `+` and ASCII-digit text with
  optional region metadata.
- Canonical string representation: E.164-shaped text (for example
  `+14155552671`).
- Equality/comparison basis: exact project-canonical text.

## Input Contract
### Accepted
- Core accepts a leading `+` followed by 2 through 15 ASCII digits. This bounded
  shape check accepts values such as `+00` and `+01`; it does not validate an
  E.164 country-code allocation or numbering plan.
- `Incursa.Types.PhoneNumbers` accepts regional and international forms that
  libphonenumber can parse and validate, then returns the core `PhoneNumber`.

### Rejected
- Core rejects null, empty, whitespace, missing-plus, non-digit, and out-of-range
  length values.
- The optional parser also rejects values that libphonenumber cannot parse or
  does not consider possible and valid for its numbering-plan data.

## Normalization Rules
- Core preserves accepted project-canonical text and does not infer a region,
  allocation, validity, reachability, or callability claim.
- The optional parser normalizes accepted input to E.164 and attaches the
  region code reported by libphonenumber.

## Public API Behavior
### Construction
- Core `Parse` and `FromE164` enforce only the bounded project shape. The
  `FromE164` name does not add country-code or numbering-plan validation.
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
- Core parsing is dependency-free and accepts only the project-canonical
  E.164-shaped text described above; it does not prove full E.164 validity.
  Consumers needing regional parsing, numbering-plan validity, or region
  inference add `Incursa.Types.PhoneNumbers` and call `PhoneNumberParser.Parse`.
- Project-canonical text equality and JSON text remain the shared wire identity
  across the core and optional paths. Values produced by the optional parser
  are normalized E.164 values within that broader core shape.
- Other behavior changes from current runtime semantics require an entry in
  `docs/spec/compat-decisions.md`.

## Test Requirements
- Required scenario IDs for traceability:
  - PHONENUMBER-CONSTRUCT-001
  - PHONENUMBER-PARSE-001
  - PHONENUMBER-TRYPARSE-001
  - PHONENUMBER-FORMAT-001
  - PHONENUMBER-CONVERT-001
