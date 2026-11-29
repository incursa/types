---
id: TASK-0012
type: task
status: in-progress
priority: high
owner: platform
created: 2026-11-29
updated: 2026-11-29
tags:
  - money
  - currency
  - compatibility
related:
  specs:
    - /docs/spec/types/Money.md
    - /docs/spec/types/CurrencyCode.md
    - /docs/30-contracts/currency-aware-money-proposal.md
  adrs: []
  files: []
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

Prepare a reviewable evolution of the existing `Money` value so an explicit
`CurrencyCode` selects the applicable minor-unit precision. Preserve every
legacy currency-less behavior and wire shape while separating exact numeric
intermediates from finalized monetary values. This work is a bounded proving
candidate; it does not approve a value-type layout change, publish packages,
or authorize downstream removal of `MonetaryAmount`.

## Acceptance criteria

- [ ] Preserve the approved legacy `Money` contract and requirement IDs.
- [ ] Demonstrate 0, 2, 3, and 4 fractional-digit currencies and explicit
  rounding modes at a finalization boundary.
- [ ] Reject mixed explicit currencies and legacy/explicit arithmetic.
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
- [ ] Prove source, ordinary compiled-consumer, serialization, package graph,
  and value-type layout compatibility separately.
- [ ] Add granular draft SpecAttest requirements and independent scenarios.
- [ ] Coordinate a staged Financial Calculations migration without publishing
  or creating a second permanent monetary authority.
