---
workbench:
  type: evidence
  workItems:
    - TASK-0012
  codeRefs:
    - Incursa.Types/Primitives/Money.cs
    - Incursa.Types/Primitives/Money128.cs
    - Incursa.Types/Primitives/BigMoney.cs
    - Incursa.Types.Tests/MoneyFamilyTests.cs
  pathHistory: []
  path: /docs/60-tracking/money-family-evidence-2026-12-02.md
---

# Money family implementation evidence — 2026-12-02

## Baseline and scope

- Repository: `incursa/types`.
- Reconciled `origin/main`: `c81c0eeae5c0c4d5bdea0b66634b54d519353d7d`
  (`v4.0.1`).
- Isolated branch:
  `users/samuelmcaravey/types-minor-unit-money-evaluation`.
- Primary checkout was not modified.
- No package was published and no downstream repository was changed.

This revision follows the owner decision to replace the currency-optional
decimal Money contract with `Money`/`Int64`, add modern-only
`Money128`/`Int128`, and add `BigMoney`/`BigInteger`. It remains a draft major
contract for review rather than a released migration.

## Measured layout

`Unsafe.SizeOf<T>()` on the .NET 10 x64 runtime reported:

| Type | Size |
| --- | ---: |
| `CurrencyCode` | 4 bytes |
| `Money` | 16 bytes |
| `Money128` | 32 bytes |
| inline `BigMoney` struct | 24 bytes |

The .NET Framework 4.8 test host ran as a 32-bit process and measured
`BigMoney` at 12 bytes. Array-backed `BigInteger` magnitudes are separate heap
objects and are not included in `Unsafe.SizeOf<BigMoney>()`.

## Verification outcomes

Commands used the repository-local .NET SDK 10.0.302.

| Check | Outcome |
| --- | --- |
| formatting verification | passed |
| warn-as-error Release solution build | passed, zero warnings/errors |
| full .NET 10 tests | 487 passed, 0 failed, 0 skipped |
| full .NET Framework 4.8 tests | 475 passed, 0 failed, 0 skipped |
| coverage gate | passed; 76.39% line / 65.00% branch total |
| structural type specifications | passed |
| four-package Release pack | passed |
| package qualification | passed for net10.0 and netstandard2.0 assets |
| package-only net10.0 consumer | restored, built, and ran all three representations and a 65-digit `BigMoney` |
| Workbench navigation sync | completed; two docs and generated navigation updated |
| Workbench strict validation | inconclusive; remained active without output for 90 seconds and was stopped |
| `git diff --check` | passed |

The package-only consumer emitted the repository's pre-existing analyzer
resolution warning and printed:

```text
USD 123.45; USD 123.45; USD 123.45; 65 digits
```

An unchanged consumer compiled against released Money is intentionally not
binary compatible with the replacement constructor and wire contract. This is
an expected major-version boundary, not a compatibility claim.

## Performance and allocation snapshot

The existing stopwatch harness ran 200,000 iterations per operation in
Release on the .NET 10 x64 workstation. The shared `Action` and object sink
box value results, so absolute allocation rows include harness overhead and
must be interpreted comparatively.

| Operation | `Money` | `Money128` | inline `BigMoney` | array-backed `BigMoney` |
| --- | ---: | ---: | ---: | ---: |
| decimal finalization | 1,199.3 ns / 320 B | 1,127.5 ns / 336 B | 976.3 ns / 328 B | not applicable |
| authoritative minor-unit creation | not separately measured | not separately measured | 49.9 ns / 40 B | 109.4 ns / 112 B |
| add | 64.0 ns / 32 B | 55.5 ns / 48 B | 67.5 ns / 40 B | 98.8 ns / 80 B |
| compare | 44.4 ns / 24 B | 87.6 ns / 24 B | 61.8 ns / 24 B | not separately measured |
| hash | 30.1 ns / 24 B | 34.1 ns / 24 B | 50.5 ns / 24 B | not separately measured |
| aggregate 16 values | 1,195.5 ns / 64 B | 1,531.1 ns / 80 B | 936.9 ns / 72 B | not separately measured |
| multiply/finalize | 901.9 ns / 464 B | 1,042.7 ns / 480 B | 817.2 ns / 472 B | not separately measured |
| divide/finalize | 835.7 ns / 384 B | 790.2 ns / 400 B | 722.7 ns / 392 B | not separately measured |

The result supports retaining `Money` as the default because it has the
densest layout and fixed resource contract. Inline `BigMoney` is competitive
for small values, but crossing into magnitude-array storage more than doubled
authoritative minor-unit creation time and increased addition time and
allocation in this harness. `Money128` supplies fixed range without magnitude
arrays but measures 32 bytes, not 24, on the verified runtime. Stopwatch
rankings varied across repeated workstation runs, so these numbers establish
allocation classes and approximate cost rather than stable service objectives.

## Commands

```powershell
dotnet format Incursa.Core.slnx --verify-no-changes --no-restore
dotnet build Incursa.Core.slnx -c Release --no-restore --warnaserror -p:ContinuousIntegrationBuild=true
dotnet test Incursa.Core.slnx -c Release -f net10.0 --no-build --no-restore
dotnet test Incursa.Types.Tests/Incursa.Types.Tests.csproj -c Release -f net48 --no-build --no-restore
dotnet test Incursa.Core.slnx -c Release -f net10.0 --no-build --no-restore /p:CollectCoverage=true /p:Threshold=65%2c50 /p:ThresholdType=line%2cbranch /p:ThresholdStat=total
dotnet pack Incursa.Core.slnx -c Release --no-restore -p:PackageVersion=0.0.1-money-family-eval -o artifacts/money-family-eval-20261202
pwsh ./scripts/verify-types-packages.ps1 -PackageDirectory artifacts/money-family-eval-20261202
pwsh ./scripts/verify-type-specs.ps1
dotnet run -c Release --project benchmarks/Incursa.Types.BigDecimal.Benchmarks/Incursa.Types.BigDecimal.Benchmarks.csproj --no-restore
dotnet tool run workbench nav sync --include-done --force
dotnet tool run workbench validate --strict
git diff --check
```
