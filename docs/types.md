---
workbench:
  type: doc
  workItems: []
  codeRefs: []
  pathHistory: []
  path: /docs/types.md
---

# Type reference

This document provides quick guidance for the most commonly used value objects. Each type includes XML documentation in-source and participates in JSON serialization through built-in converters.

## Safety defaults
* Core structs are now hardened for safe default usage (`default(T)` does not silently parse invalid values).
* `TypeConverter` implementations are fail-fast on invalid strings instead of coercing to defaults.
* Numeric serialization/parsing for value objects is invariant-culture for predictable API behavior.

## Money
* Normalizes to two decimal places on construction using banker's rounding (midpoint-to-even).
* Supports arithmetic against `decimal`, `int`, and `Percentage`.
* Parsing and JSON string serialization are invariant-culture.
* `ToAccounting` renders parentheses for negatives; `ToNumeric` omits group separators.

## Percentage
* Truncates to two decimal places.
* Commonly used with `Money` calculations: `subtotal * taxRate`.
* Formats to percent strings through `ToString`, honoring invariant culture.
* `ParseScaled` and `TryParseScaled` are the preferred APIs for percentage text such as `"12.5"` meaning `12.5%`.

## FastId
* 64-bit identifier: 34 bits of timestamp (seconds since custom epoch **2025-01-01**) + 30 bits of randomness.
* Encoded with Crockford Base32 for URL-safe, case-insensitive strings that sort chronologically.
* Deterministic helpers: `FromGuidWithinTimestampRange` and `FromStringWithinTimestampRange` hash inputs to stable IDs.
* `default(FastId)` is safe and equivalent to empty value semantics (`Value == 0`, `Encoded == "0"`).
* Provides JSON and type converters; implements `IParsable` for seamless model binding.

## Duration
* Parses ISO 8601 duration strings (e.g., `P3Y6M4DT12H30M5S`) including fractional units and negative components.
* Canonical string output is stable and round-trippable (zero duration emits `P0D`).
* `Calculate(start)` adds the duration to a `DateTimeOffset`, distributing fractional components down the unit chain.
* `TryParse` returns `null` on invalid input without throwing.

## Period
* Represents an ISO 8601 time interval of `{StartDateTime}/{Duration}`.
* Uses half-open interval semantics: `[StartInclusive, EndExclusive)`.
* Validates that the end is not before the start and exposes inclusive/exclusive end points.
* Helpers: `Contains`, `Overlaps`, `ClampDate` to map intervals to `DateOnly`.

## RecurringPeriod
* Wraps a `CronExpression` (via Cronos) and materializes deterministic windows through `GetPeriod(startUtc)`.
* Window generation uses the provided reference timestamp (`startUtc`) rather than ambient clock time.
* JSON converter serializes the cron expression as a string.
* `TryParse` gracefully handles invalid cron expressions.

## VirtualPath
* Separator-aware string wrapper with JSON converter.
* Provides equality and comparison semantics using a canonical separator (`¦`) to avoid culture issues.
* Extensions for `ChangeExtension`, `GetFileName`, `Combine`, and conversion to system paths.

## ShortCode
* Strict value object using Crockford-like alphabet (`ABCDEFGHJKMNPQRSTUVWXYZ23456789`).
* Rejects invalid characters and invalid lengths.
* `TryParse` now returns `false` for invalid input (no silent acceptance).
* Useful for human-friendly invite codes, confirmation tokens, and feature flags.

## AclKey
* Represents a case-sensitive ACL key in the form `acl:v{positive-integer}:org:{organization}:actor:{actor}:res:{resource-path}`.
* Organization and actor identifiers contain 1–128 ASCII letters, digits, periods, underscores, or hyphens.
* Resource paths contain one or more slash-separated segments; each segment contains one or more colon-separated atoms using the same 1–128-character alphabet.
* `TryParse` returns `false` for malformed values, while `Parse` throws `ArgumentOutOfRangeException` through the generated value-object contract.
* Use it to validate and preserve ACL key identity; the type does not authorize access or interpret the resource hierarchy.

## BinaryFile
* In-memory file payload storing an owned byte copy, file name, and media type.
* Factory helpers for base64 strings and filesystem paths use a bounded owned
  extension table with `application/octet-stream` fallback.
* `ToArray()` returns a copy and `OpenRead()` returns a fresh read-only stream.

## Maybe<T>
* Option type with `Match`, `Select`, and `SelectMany` helpers for LINQ-style composition.
* `None` singleton indicates absence; `Value` throws if accessed when empty.

## Contact and identity
* `EmailAddress`: bounded single-address parsing in core with IDN/punycode
  normalization. `Incursa.Types.Email.MimeKit` provides opt-in richer mailbox
  parsing and returns the same core value.
* `PhoneNumber`: dependency-free E.164 values in core. The optional
  `Incursa.Types.PhoneNumbers` package provides libphonenumber-backed regional
  parsing and validation.
* `EncryptedString`: strict Base64 ciphertext wrapper for encrypted payload boundaries.

## Locale and geography
* `CountryCode`: ISO 3166-1 alpha-2/alpha-3 handling via `RegionInfo`, case-insensitive parsing, and accessible English names.
* `CurrencyCode`: ISO 4217 catalog with numeric code and minor-unit metadata for Money rounding.
* `TimeZoneId`: platform-backed IANA/Windows identifier bridge for
  cross-platform scheduling.
* `Locale`: BCP-47 language tag normalization with `CultureInfo` fallback handling for private subtags.

## Networking
* `Url`: Absolute/relative URL parsing with IDN host normalization, default port stripping, and lowercased schemes/hosts.
* `IpAddress`: IPv4/IPv6 wrapper with typed checks and JSON/type converter support.
* `CidrRange`: CIDR prefix validation plus `Contains` helpers for network rules.

## Backed type abstractions
* `IStringBackedType`, `INumberBackedType`, and multi-backed interfaces enable strongly typed IDs with explicit backing primitives.
* Combine with JSON/type converters for consistent serialization and model binding.

## Specification source
* Native structured specifications in the SpecAttest `incursa-types` project are the normative authority.
* `docs/spec/types/*.md` files are reviewable repository mirrors and implementation guidance; they do not replace the native requirements.
* Compatibility decisions are tracked in `docs/spec/compat-decisions.md`.
* Test-to-spec mapping is tracked in `docs/spec/test-traceability.md`.
