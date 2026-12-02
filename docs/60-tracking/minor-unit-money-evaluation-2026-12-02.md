---
workbench:
  type: evidence
  workItems:
    - TASK-0012
  codeRefs:
    - Incursa.Types/Primitives/MinorUnitMoney.cs
    - Incursa.Types.Tests/MinorUnitMoneyTests.cs
    - benchmarks/Incursa.Types.BigDecimal.Benchmarks/Program.cs
  pathHistory: []
  path: /docs/60-tracking/minor-unit-money-evaluation-2026-12-02.md
---

# Minor-unit Money evaluation evidence — 2026-12-02

## Baseline and isolation

- Repository: `incursa/types`.
- Fetched `origin/main`: `566fe030a6685274e2ba5fa69fa0b01c98b082d4`.
- Primary checkout: clean at the same revision and not modified.
- Evaluation branch: `users/samuelmcaravey/types-minor-unit-money-evaluation`.
- Existing open pull request at reconciliation: PR #3, documentation-only,
  from `users/samuelmcaravey/timeless-docs`.
- Financial Calculations was reviewed read-only; it was not modified. Its
  verified `main` revision was
  `a69caecbda6b815df80df84c240f3fcdd46a0d04`; `MoneyPolicy`,
  `MonetaryRoundingProfile`, `ExchangeRate`, and `AllocationPrototype` keep
  exact `BigDecimal` calculation, named rounding, FX provenance, and
  allocation policy outside the finalized value.

## Measured representation

`Unsafe.SizeOf<T>()` on the .NET 10 x64 runtime reported:

| Type | Size |
| --- | ---: |
| canonical `CurrencyCode` | 4 bytes |
| current `Money` | 24 bytes |
| provisional `MinorUnitMoney` | 16 bytes |
| Generator 4.0.0-generated QUDT currency catalog value | 4 bytes |

The Generator 4 measurement compiled the materialized
`QudtVocabulary_18183e5c41.catalog.g.cs` output produced by the pinned
`Incursa.Generators.Tool` 4.0.0 reference-data projection and measured the
generated value directly. That proof is not a proposal to persist its private
index or replace production `CurrencyCode`.

## Verification record

Commands use the repository-pinned SDK at
`C:\shared\src\incursa\.dotnet-sdk-10.0.302\dotnet.exe` because the machine's
global SDK set did not contain the required 10.0.302 SDK.

The focused command below passed 31 tests:

```powershell
dotnet test Incursa.Types.Tests/Incursa.Types.Tests.csproj -c Release -f net10.0 --filter FullyQualifiedName~MinorUnitMoneyTests
```

The focused suite covers layout, invalid default, signed boundaries, checked
overflow, zero, scale 0/2/3/4, all six rounding modes, exact finalization,
same-currency arithmetic, currency mismatch, widened aggregation,
multiply/divide finalization, strict canonical parsing, `pt-BR` punctuation,
JSON failures and round trips, existing-Money parity, and the decimal-versus-
Int64 range difference.

Repository verification outcomes:

| Check | Outcome |
| --- | --- |
| `dotnet format Incursa.Core.slnx --verify-no-changes` | passed |
| warn-as-error Release solution build with `ContinuousIntegrationBuild=true` | passed, zero warnings/errors |
| full Release .NET 10 test suite | 549 passed, 0 failed, 0 skipped |
| full Release .NET Framework 4.8 test suite | 537 passed, 0 failed, 0 skipped |
| coverage gate | passed; total 78.10% line / 65.20% branch |
| `scripts/verify-type-specs.ps1` | passed |
| Release pack plus `scripts/verify-types-packages.ps1` | passed for four packages and both target assets |
| package-only `Incursa.Types` consumer | restored, built, and ran; printed `USD 123.45; USD 123.45` |
| consumer compiled against released `Incursa.Types` 4.0.0, then run with the candidate 4.0.0 assembly | passed; printed `13.34` |
| `dotnet tool run workbench nav sync --include-done --force` | completed |
| `dotnet tool run workbench validate --strict` | inconclusive locally; remained CPU-active without output for several minutes and was stopped |
| `git diff --check` | passed |

The package-only and released-consumer probes emitted the repository's
pre-existing analyzer-package resolution warning in their nested projects;
their builds and runtime assertions completed. No package was published.

## Performance and allocation snapshot

The existing stopwatch harness ran 200,000 iterations per operation in
Release on the .NET 10 x64 workstation. Values are comparative workstation
evidence, not cross-machine service-level objectives. The shared `Action` and
object sink add delegate/boxing allocations to some rows, so the table should
be interpreted by pair rather than as a zero-allocation proof.

| Operation | current `Money` | `MinorUnitMoney` |
| --- | ---: | ---: |
| construct | 1,084.5 ns / 448 B | 664.1 ns / 320 B |
| parse | 1,644.9 ns / 944 B | 1,273.0 ns / 560 B |
| format | 248.6 ns / 184 B | 159.5 ns / 192 B |
| add | 613.5 ns / 408 B | 133.1 ns / 32 B |
| compare | 89.7 ns / 24 B | 87.1 ns / 24 B |
| hash | 53.7 ns / 24 B | 35.1 ns / 24 B |
| aggregate 16 values | 7,159.9 ns / 6,125.9 B | 833.2 ns / 64 B |
| multiply and finalize | 558.7 ns / 408 B | 781.9 ns / 464 B |
| divide and finalize | 464.3 ns / 376 B | 644.0 ns / 384 B |
| property access | 34.8 ns / 40 B | 32.7 ns / 32 B |

The compact representation materially improves finalized addition and
aggregation in this harness. Explicit `BigDecimal` multiplication/division
finalization is slower than the current decimal-backed operators, and compact
formatting did not reduce allocation. These mixed results support the design
document's no-go-by-default recommendation pending representative production
profiles.

## Commands

The exact principal commands were:

```powershell
dotnet restore Incursa.Core.slnx
dotnet format Incursa.Core.slnx --verify-no-changes
dotnet build Incursa.Core.slnx -c Release --no-restore --warnaserror -p:ContinuousIntegrationBuild=true
dotnet test Incursa.Core.slnx -c Release -f net10.0 --no-build
dotnet test Incursa.Types.Tests/Incursa.Types.Tests.csproj -c Release -f net48 --no-build
dotnet test Incursa.Core.slnx -c Release -f net10.0 --no-build /p:CollectCoverage=true /p:Threshold=65%2c50 /p:ThresholdType=line%2cbranch /p:ThresholdStat=total
dotnet pack Incursa.Core.slnx -c Release --no-restore -p:ContinuousIntegrationBuild=true -p:Deterministic=true -p:PackageVersion=0.0.1-minor-unit-eval -o artifacts/minor-unit-eval-20261202
pwsh ./scripts/verify-types-packages.ps1 -PackageDirectory artifacts/minor-unit-eval-20261202
pwsh ./scripts/verify-type-specs.ps1
dotnet run -c Release --project benchmarks/Incursa.Types.BigDecimal.Benchmarks/Incursa.Types.BigDecimal.Benchmarks.csproj
dotnet tool run workbench nav sync --include-done --force
dotnet tool run workbench validate --strict
git diff --check
```
