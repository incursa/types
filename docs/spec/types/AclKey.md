---
workbench:
  type: doc
  workItems: []
  codeRefs:
    - Incursa.Types/Types/AclKey.string.json
    - Incursa.Types.Tests/AclKeyTests.cs
  pathHistory: []
  path: /docs/spec/types/AclKey.md
---

# AclKey Behavioral Specification

- Type: `AclKey`
- Namespace: `Incursa`
- Status: `Draft`
- Last Updated: `2026-11-28`

## Domain Purpose
Represents the exact identity of a versioned ACL resource key. Validation of a
key does not authorize access and does not assign meaning to resource segments.

## Canonical Value Model
- Backing representation: the accepted input string without normalization.
- Canonical string representation: `acl:v{version}:org:{orgId}:actor:{actorId}:res:{resourcePath}`.
- Equality and hashing use the exact case-sensitive accepted string.
- The native SpecAttest `incursa-types` requirements are normative; this file is a repository mirror.

## Input Contract
### Accepted
- The literal lowercase prefix `acl:` followed by a version `v[1-9][0-9]*`.
- Literal lowercase field labels in the order `org:`, `actor:`, and `res:`.
- Organization and actor identifiers of 1–128 ASCII letters, digits, periods, underscores, or hyphens.
- One or more slash-separated resource segments.
- Each resource segment contains one or more colon-separated atoms; every atom uses the same 1–128-character identifier alphabet.

### Rejected
- `null`, empty, partial, reordered, differently cased, or newline-terminated values.
- Version zero, a leading-zero version, or a nonnumeric version.
- Empty identifiers, empty path segments or atoms, leading/trailing slashes, repeated slashes, unsupported whitespace, or punctuation outside the declared alphabet.

## Normalization Rules
- No trimming, case folding, Unicode normalization, percent decoding, or path rewriting occurs.
- A successful parse preserves the exact accepted string.

## Public API Behavior
### Construction
- Construction through the generated validated value-object surface enforces the complete grammar.

### Parse/TryParse
- `TryParse` returns `true` and the exact accepted value for valid input.
- `TryParse` returns `false` for every invalid input without returning a valid key.
- `Parse` returns the exact accepted value or throws `ArgumentOutOfRangeException` for invalid input.

### Formatting/ToString
- `Value` and `ToString()` expose the exact accepted key.

### Converters/Serialization
- Generated conversion and serialization surfaces, when present, must preserve the exact accepted key and enforce the same grammar.

## Error Contracts
- Invalid `Parse` input throws `ArgumentOutOfRangeException` through the generated contract.
- Parsing does not perform authorization, resource lookup, or network access.

## Compatibility Notes
- The grammar is case-sensitive and deliberately permits multiple colon-separated atoms in every resource segment, including the final segment.
- Changing labels, ordering, accepted characters, length limits, or normalization is a wire-compatibility change requiring a revised native requirement and migration review.

## Test Requirements
- `ACLKEY-GRAMMAR-001`: accepted prefixes, versions, identifiers, resource paths, and atoms.
- `ACLKEY-CASE-001`: literal labels and preserved values are case-sensitive.
- `ACLKEY-TRYPARSE-001`: valid input succeeds and invalid input returns false.
- `ACLKEY-PARSE-001`: invalid input throws `ArgumentOutOfRangeException`.
- `ACLKEY-BOUNDARY-001`: 1/128-character atoms and malformed separators are covered.
