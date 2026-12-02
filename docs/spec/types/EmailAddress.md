---
workbench:
  type: doc
  workItems: []
  codeRefs: []
  pathHistory: []
  path: /docs/spec/types/EmailAddress.md
---

# EmailAddress Behavioral Specification

- Type: `EmailAddress`
- Namespace: `Incursa`
- Status: `Approved`
- Last Updated: `2026-12-02`

## Domain Purpose
Represents one normalized email address. The core value does not represent a
mailbox list, even when the platform parser extracts one address from text that
resembles a list.

## Canonical Value Model
- Backing representation: normalized address string plus `MailAddress`.
- Canonical string representation: lowercase local + `@` + lowercase ASCII (IDN mapped) domain.
- Equality/comparison basis: Normalized email value.

## Input Contract
### Accepted
- Input accepted by `System.Net.Mail.MailAddress` from which the platform
  parser exposes one address.
- A display-name form such as `Jane Doe <jane@example.com>` when the platform
  parser accepts it.
- Unicode local and domain text that the platform parser and IDN mapper accept.
- For compatibility, text such as `jane@example.com, john@example.com` may be
  accepted by the platform parser and resolve to `john@example.com`. This is
  single-value extraction behavior, not mailbox-list support.

### Rejected
- Null/whitespace input.
- Inputs without exactly one `@` in parsed mailbox address.
- Malformed mailbox text rejected by parser.

## Normalization Rules
- Local part is trimmed and lowercased.
- Domain part is trimmed, IDN-mapped to ASCII, and lowercased.
- `ToString()` returns normalized address text.

## Public API Behavior
### Construction
- `Parse` and `From` enforce normalization and validation.
- `Incursa.Types.Email.MimeKit` provides `MimeKitEmailParser.Parse` for richer
  single-mailbox forms and returns this same core `EmailAddress` type. This is
  implementation guidance, not a separate approved core requirement.

### Parse/TryParse
- `TryParse` returns false/default (or null for nullable overload) on invalid input.
- `Parse` throws on invalid input.

### Formatting/ToString
- `ToString()` returns normalized canonical address string.

### Converters/Serialization
- JSON converter round-trips canonical string.
- Type converter round-trips canonical string and throws `FormatException` for invalid text.

## Error Contracts
- Parse failures propagate parser exceptions or argument exceptions.
- JSON converter invalid input throws `JsonException`.
- The optional MimeKit parser rejects null/whitespace before invoking MimeKit;
  MimeKit syntax failures retain the MimeKit exception contract, while an
  address that MimeKit extracts but the core value rejects propagates the core
  formatting/argument failure.

## Compatibility Notes
- Core parsing remains available without an integration package and uses the
  platform `MailAddress` single-address boundary. Consumers that require the
  former MimeKit-backed behavior add `Incursa.Types.Email.MimeKit` and call
  `MimeKitEmailParser.Parse`; both paths return the canonical core value.
- Core retains the platform parser's historical extraction behavior for text
  containing comma-separated address-like content. The optional MimeKit
  single-mailbox parser rejects a true mailbox list. Neither path defines a
  mailbox-list value or parser.
- Other behavior changes from current runtime semantics require an entry in
  `docs/spec/compat-decisions.md`.

## Test Requirements
- Required scenario IDs for traceability:
  - EMAILADDRESS-CONSTRUCT-001
  - EMAILADDRESS-PARSE-001
  - EMAILADDRESS-TRYPARSE-001
  - EMAILADDRESS-FORMAT-001
  - EMAILADDRESS-CONVERT-001
