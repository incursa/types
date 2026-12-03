---
id: TASK-0012
type: task
status: in-progress
priority: high
owner: platform
created: 2026-11-29
updated: 2026-12-02
tags:
  - money
  - currency
  - compatibility
related:
  specs:
    - /docs/spec/types/Money.md
    - /docs/spec/types/CurrencyCode.md
    - /docs/30-contracts/currency-aware-money-proposal.md
    - /docs/30-contracts/minor-unit-money-evaluation.md
  adrs: []
  files:
    - /docs/60-tracking/minor-unit-money-evaluation-2026-12-02.md
    - /docs/60-tracking/money-family-evidence-2026-12-02.md
  prs: []
  issues: []
  branches:
    - users/samuelmcaravey/ty-12-currency-aware-money
title: TY-12 currency-aware Money evolution
---

# TASK-0012 - TY-12 currency-aware Money evolution

ClickUp coordination: [TY-12](https://app.clickup.com/t/1k5t0e20jd7) and
[FIN-06](https://app.clickup.com/t/1k5t0e20jdg).

## Summary

Prepare a reviewable three-tier finalized money family. `Money` uses an
`Int64` minor-unit count, `Money128` uses `Int128` on modern .NET targets, and
`BigMoney` uses `BigInteger`. Every valid value has an explicit
`CurrencyCode`; exact numeric intermediates remain separate from finalized
money. Package publication and downstream migration remain separate work.

## Acceptance criteria

- [ ] Treat the currency-less decimal Money contract as an explicit breaking
  migration rather than silently assigning a currency.
- [ ] Demonstrate 0, 2, 3, and 4 fractional-digit currencies and explicit
  rounding modes at a finalization boundary.
- [ ] Reject mixed currencies and invalid default values.
- [ ] Treat missing source currency as unresolved, never implicit USD, and
  prove that legacy two-decimal Money is not an unrounded holding value.
- [ ] Prove exact currency-aware text/JSON parsing and keep exchange conversion
  outside Money.
- [ ] Recheck BigDecimal correctness suites and the existing performance
  harness after the Money changes.
- [ ] Replace per-value currency strings/metadata and the separate Boolean with
  a compact deterministic standard-ISO identity; verify CurrencyCode and Money
  sizes rather than assuming packing.
- [ ] Bound custom currencies until a deterministic, versioned, cross-process
  identity contract is reviewed.
- [ ] Provide implicit lossless widening and explicit checked narrowing among
  `Money`, `Money128`, and `BigMoney`.
- [ ] Measure fixed layouts plus inline and array-backed `BigInteger` behavior.
- [ ] Prove source, ordinary compiled-consumer, serialization, package graph,
  and value-type layout compatibility or expected breaking behavior separately.
- [ ] Add granular draft SpecAttest requirements and independent scenarios.
- [ ] Coordinate a staged Financial Calculations migration without publishing
  or creating a second permanent monetary authority.
