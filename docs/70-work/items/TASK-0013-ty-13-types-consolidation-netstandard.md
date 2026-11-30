---
id: TASK-0013
type: task
status: in-progress
priority: high
owner: platform
created: 2026-11-30
updated: 2026-11-30
tags:
  - types
  - netstandard
  - dependencies
  - consolidation
related:
  specs: []
  adrs: []
  files:
    - Incursa.Types/Incursa.Types.csproj
    - Incursa.Types/Primitives/Duration.cs
    - Incursa.Types.PhoneNumbers/Incursa.Types.PhoneNumbers.csproj
    - Incursa.Types.Email.MimeKit/Incursa.Types.Email.MimeKit.csproj
    - Incursa.Types.Recurrence.Cron/Incursa.Types.Recurrence.Cron.csproj
  prs: []
  issues: []
  branches:
    - users/samuelmcaravey/types-netstandard-consolidation-20261130
title: TY-13 consolidate Types and add netstandard2.0 support
---

# TASK-0013 - TY-13 Types consolidation and .NET Standard support

## Summary

Consolidate the recently created `Incursa.Types.Primitives` project into
`Incursa.Types`, retain modern framework interfaces for the .NET 8 target, and
publish a usable .NET Standard 2.0 target with those framework-specific
interfaces omitted. Keep concrete parsing methods on the core types, provide
portable DateTime/TimeSpan alternatives where DateOnly/TimeOnly are absent,
and move dependency-backed phone, rich email, and cron parsing to optional
packages. Replace BinaryData-based file storage with an owned byte buffer and
stream access.

## Acceptance criteria

- [ ] Remove the Primitives project/package and assembly forwarders; define its
  types in the `Incursa.Types` assembly.
- [ ] Multi-target core and optional packages for `net8.0` and `netstandard2.0`.
- [ ] Preserve the .NET 8 API, including modern interfaces; omit unsupported
  static-abstract/span contracts on .NET Standard while keeping ordinary
  parsing and formatting methods.
- [ ] Provide portable DateTime/TimeSpan alternatives for DateOnly/TimeOnly
  functionality, with modern conveniences retained on .NET 8.
- [ ] Remove MimeKit, Cronos, libphonenumber, BinaryData package support, and
  other avoidable runtime dependencies from core; offer optional integration
  packages for the first three.
- [ ] Keep the core file type usable on .NET Standard through byte-array-backed
  content and stream access, with the Incursa-prefixed type name.
- [ ] Update package guidance, migration notes, public API baselines, tests,
  solution references, benchmark references, and package qualification scripts.
- [ ] Build the full solution and qualify the `netstandard2.0` package asset;
  tests must be run separately before merge.
- [ ] Open one reviewable PR with the completed implementation; do not publish
  packages or merge it without explicit authorization at that point.

## Implementation notes

- Current worktree is isolated on the listed `users/` branch.
- The full solution builds with warnings treated as errors. A packed-package
  consumer targeting `netstandard2.0` compiled successfully.
- The test project now targets both `net8.0` and `net48`; the Windows/.NET
  Framework 4.8 target exercises the `netstandard2.0` core and optional packages.
  All 506 tests passed on .NET Framework 4.8. The local machine does not have a
  .NET 8 runtime installed, so the `net8.0` suite must be confirmed by GitHub CI.
- The PublicAPI analyzer baseline intentionally tracks the .NET 8 surface;
  conditional .NET Standard omissions are excluded from that baseline check.
