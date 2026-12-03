# Incursa.Types

A set of reusable value objects and helper abstractions that can be shared across Incursa services and libraries. The package focuses on predictable formatting/parsing, deterministic identifiers, and strong typing for common domain concepts.

## Release status

The current hardening release introduces **breaking behavioral changes** to improve safety. Review the [semantic-versioning policy](docs/versioning.md) and migration notes before upgrading:

- [`docs/migration-v2.md`](docs/migration-v2.md)
- [`CHANGELOG.md`](CHANGELOG.md)
- [`docs/spec/README.md`](docs/spec/README.md)

## Installation

```bash
# using dotnet CLI
dotnet add package Incursa.Types

# optional phone-number parsing
dotnet add package Incursa.Types.PhoneNumbers

# optional MimeKit email parsing
dotnet add package Incursa.Types.Email.MimeKit

# optional cron recurrence evaluation
dotnet add package Incursa.Types.Recurrence.Cron
```

The core package contains the value objects and their ordinary parsing methods.
The optional packages provide libphonenumber-backed phone parsing, MimeKit-backed
email parsing, and Cronos-backed cron evaluation. The former
`Incursa.Types.Primitives` project has been consolidated into `Incursa.Types`.

The package targets **.NET 10.0** and **.NET Standard 2.0**. On .NET Standard 2.0,
modern framework interfaces such as `IParsable<T>` and span-based formatting
contracts are omitted; concrete string-based parsing methods remain available.

## Quick start

```csharp
using Incursa;

// Finalized Money and Percentage
var usd = CurrencyCode.Parse("USD");
var subtotal = Money.FromDecimalExact(12.34m, usd);
var taxRate = Percentage.ParseScaled("8.25");
var tax = subtotal.MultiplyAndFinalize(
    BigDecimal.FromDecimalExact(taxRate.Value),
    BigDecimalRoundingMode.ToNearestTiesToEven);
var total = subtotal + tax;
Console.WriteLine(total); // USD 13.36

// Exact finite decimal identity (coefficient × 10^exponent)
var exact = BigDecimal.Parse("12345678901234567890.0100");
Console.WriteLine(exact); // 1234567890123456789001e-2
var eighth = BigDecimal.One.DivideRounded(
    BigDecimal.Parse("8"), 2, BigDecimalRoundingMode.ToNearestTiesToEven);
Console.WriteLine(eighth); // 12e-2

// Exact elapsed units and zone-free local fields
var elapsed = ElapsedDuration.Parse("-PT1.0000001S");
var localFields = LocalDateTime.Parse("2024-02-29T12:34:56.1234567");
var instant = localFields.WithOffset(TimeSpan.FromHours(-7));

// FastId deterministic identifier
record Order(FastId Id);
var order = new Order(FastId.FromGuidWithinTimestampRange(Guid.NewGuid(), DateTimeOffset.UtcNow));
Console.WriteLine(order.Id); // Crockford base32, time-ordered

// Time windows
var duration = Duration.Parse("P1DT2H30M");
var period = new Period(DateTimeOffset.UtcNow, duration);
Console.WriteLine(period.Contains(DateTimeOffset.UtcNow.AddHours(1))); // True (end is exclusive)

// Paths and optional values
var path = new VirtualPath("assets/images/logo.png");
Console.WriteLine(path.GetExtension()); // .png
Maybe<string> maybeEmail = Maybe<string>.None;
Console.WriteLine(maybeEmail.GetValueOrDefault("no-email@example.com"));
```

## Building and testing

```bash
# restore and run analyzers/tests
dotnet test

# enforce the current CI coverage thresholds locally (line >= 65%, branch >= 50%)
dotnet test Incursa.Core.slnx -c Release /p:CollectCoverage=true /p:CoverletOutputFormat=cobertura /p:Threshold=65%2c50 /p:ThresholdType=line%2cbranch /p:ThresholdStat=total

# build the library only
dotnet build Incursa.Types/Incursa.Types.csproj

# verify formatting and StyleCop rules before committing
dotnet format --verify-no-changes

# run mutation tests (same gate strategy used in CI)
dotnet tool install --tool-path .tools dotnet-stryker --version 5.1.0
Push-Location Incursa.Types.Tests
../.tools/dotnet-stryker -p Incursa.Types.Primitives.csproj -l Basic -L -m "**/Money.cs" -m "**/Percentage.cs" -b 35 --threshold-low 35 --threshold-high 55 --break-on-initial-test-failure
../.tools/dotnet-stryker -p Incursa.Types.csproj -l Basic -L -m "**/JsonContext.cs" -m "**/MonthOnly.cs" -m "**/TimeZoneId.cs" -b 35 --threshold-low 35 --threshold-high 55 --break-on-initial-test-failure
Pop-Location
```

## Tooling and style

* The repository ships with **StyleCop** rules (`stylecop.json`) and Roslyn analyzers; keep warnings at zero.
* CI quality gate enforces:
  * formatting/analyzers
  * deterministic build/pack reproducibility checks
  * unit tests
  * coverage thresholds (line >= 65%, branch >= 50%)
  * mutation thresholds (Stryker `break-at` 35%, low 35%, high 55%)
* The staged path toward 85% line and 85% branch coverage is documented in [`docs/coverage-ratchet-plan.md`](docs/coverage-ratchet-plan.md); 85/85 is not the current gate.
* Enable XML documentation on public APIs. When adding new types, include `<summary>` and parameter remarks so reference docs stay complete.
* Use `dotnet pack Incursa.Types/Incursa.Types.csproj -p:ContinuousIntegrationBuild=true -o ./artifacts` to validate the NuGet package layout locally. Packages are generated on build because `GeneratePackageOnBuild` is enabled.

## Type catalog

* **FastId** – Snowflake-like, time-sortable identifier with deterministic GUID/string conversion helpers.
* **Money family** – Currency-defined finalized minor units using `Int64` (`Money`), modern `Int128` (`Money128`), or arbitrary-precision `BigInteger` (`BigMoney`), with checked conversions and explicit rounding boundaries.
* **Percentage** – Percentage value object that truncates to two decimal places and supports arithmetic.
* **BigDecimal** – dependency-free exact finite decimal with bounded parsing, canonical identity, named profiles, checked exact arithmetic, explicit rounding, and exact native conversions.
* **ElapsedDuration** – signed exact 100-nanosecond elapsed units with checked arithmetic and canonical seconds text.
* **LocalDateTime** – Gregorian local date/time fields at 100ns resolution with explicit offset or named-zone resolution.
* **Duration** – ISO 8601 duration parser/formatter; supports fractional units and date arithmetic.
* **Period** – ISO 8601 time interval composed of a start and `Duration`; uses half-open semantics `[start, end)`.
* **RecurringPeriod** – Cron expression wrapper that materializes deterministic `Period` windows from the provided reference time.
* **ShortCode** – validated uppercase Crockford-style code value object with strict parse behavior.
* **AclKey** – case-sensitive, versioned ACL resource key with validated organization, actor, and hierarchical resource-path grammar.
* **VirtualPath** – Directory separator-aware virtual path with JSON converter and System.IO helpers.
* **BinaryFile** – In-memory file payload with MIME inference and base64/path factories.
* **Maybe<T>** – Lightweight option monad with LINQ-like combinators.
* **Backed type interfaces** – `IStringBackedType`, `INumberBackedType`, and multi-backed variants for strongly typed IDs and values.
* **Contact & locale** – `EmailAddress`, `PhoneNumber`, `CountryCode`, `CurrencyCode`, `Locale`, and `TimeZoneId` wrap platform data with parsing/normalization.
* **EncryptedString** – validated Base64 ciphertext wrapper (rejects plain text input).
* **Networking** – `Url`, `IpAddress`, and `CidrRange` provide safe parsing and containment helpers.

See [`docs/types.md`](docs/types.md) and [`docs/fastid.md`](docs/fastid.md) for deeper notes and guidance. JSON/EF Core conversion snippets live in [`docs/serialization-and-ef-samples.md`](docs/serialization-and-ef-samples.md). Behavioral specifications are versioned in [`docs/spec/README.md`](docs/spec/README.md). Remaining candidate primitives are cataloged in [`docs/future-types.md`](docs/future-types.md).

## Contributing

1. Create a feature branch from `main`.
2. Add/adjust XML documentation on new or modified types.
3. Ensure all unit tests pass (`dotnet test`) and include new tests for parsing/formatting changes.
4. Open a pull request with a summary of the change and any migration considerations.
