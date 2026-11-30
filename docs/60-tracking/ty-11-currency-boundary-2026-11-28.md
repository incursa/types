---
workbench:
  type: doc
  workItems: []
  codeRefs:
    - Incursa.Types.Primitives/CurrencyCode.cs
    - Incursa.Types/PrimitiveTypeForwarders.cs
    - scripts/verify-package-compatibility.ps1
  pathHistory: []
  path: /docs/60-tracking/ty-11-currency-boundary-2026-11-28.md
---

# TY-11 currency boundary qualification

> Superseded for package ownership by [TY-13](../70-work/items/TASK-0013-ty-13-types-consolidation-netstandard.md). The CurrencyCode value remains in the core `Incursa.Types` package; the separate Primitives package and type forwarders are removed.

## Decision candidate

Define the single `Incursa.CurrencyCode` type in `Incursa.Types.Primitives`.
Keep namespace and public members stable, and forward the declaring type from
`Incursa.Types`; the CLR preserves its public nested converters through that
forwarder. A separate currency package would add
identity and version coordination without providing a dependency benefit: the
existing implementation uses only BCL APIs and an embedded table.

This is a review candidate, not release approval. No package was published.

## Evidence and adversarial findings

- Financial Calculations directly needs `BigDecimal` and `CurrencyCode`; the
  full Types reference otherwise brings mail, cron, phone, cryptography, and
  related packages into its runtime graph.
- The metadata table entered repository history at
  `ef246776fa3ed724289666091bea535d57c7e3fc`. Its external publication date or
  source-file checksum was not recorded, so the snapshot must not be presented
  as effective-dated or historically authoritative.
- The 179 sorted canonical `alpha,numeric,minor` rows hash to SHA-256
  `263c7bfeee3075ab371c0c75bef09e52181b740d06317d396dd41d8e0fa77464`.
- Adversarial default-value review found that `TryFormat` previously threw for
  `default(CurrencyCode)`. The candidate makes default formatting deterministic
  (empty string/zero characters) while preserving JSON `null`.

## Compatibility and closure proof

Qualification must demonstrate all of the following from locally packed
artifacts:

1. a Primitives-only consumer restores, builds, parses CurrencyCode, and has no
   runtime NuGet packages except `Incursa.Types.Primitives`;
2. a current full-Types consumer resolves CurrencyCode from Primitives;
3. a consumer compiled against the pre-move full package runs unchanged with
   candidate assemblies and resolves `Incursa.CurrencyCode, Incursa.Types`;
4. valid JSON/type-converter behavior and the four reference minor-unit cases
   remain unchanged.

## Financial Calculations handoff

After owner approval and a separately authorized internal release, Financial
Calculations may remove its direct `Incursa.Types` package reference and keep
only the synchronized Primitives package. It must retain the `Incursa`
namespace and must not copy the catalog. `MinorUnit` remains a default scale
input only when the calculation specification explicitly chooses it; it is not
cash rounding or historical currency authority.

## Remaining approval gates

- Independent review of `SPEC-TYPES-CUR-0001` and requirements
  `REQ-TYPES-CUR-0001` through `REQ-TYPES-CUR-0026`.
- Owner acceptance of the default-sentinel correction and metadata revision
  policy.
- A release decision made outside TY-11. This task does not authorize package
  publication or downstream dependency mutation.
