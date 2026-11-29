---
workbench:
  type: doc
  workItems: []
  codeRefs: []
  pathHistory:
    - "C:/docs/cleanup-plan.md"
  path: /docs/cleanup-plan.md
---

# Incursa.Types hardening plan

## Documentation and discoverability
- Keep the public README and package README aligned with the shipped type catalog, target framework, quality gates, and migration guidance.
- Complete API-level XML comments for public types so generated package documentation remains useful; rendered reference-site generation remains optional follow-up work.

## Testing and quality coverage
- Continue the coverage ratchet described in [`coverage-ratchet-plan.md`](coverage-ratchet-plan.md), emphasizing independent edge cases rather than tests that merely repeat implementation logic.
- Introduce deterministic fuzz/property tests for parsing/formatting-heavy types (Duration regex parsing, Period arithmetic, FastId round-trips) and serialization compatibility tests for all custom converters.

## API design and organization
- Review the documented FastId guarantees, collision analysis, time overflow, and migration guidance whenever its public encoding profile changes.
- The root namespace contains many narrowly differentiated multi-backed interfaces. Any consolidation requires an explicit compatibility review because those interfaces are public API.
- Decide whether the current `net8.0` baseline remains the supported target or whether a separately planned multi-targeting change is justified.

## Tooling and developer experience
- Keep contributor build/test instructions and editorconfig/StyleCop guidance synchronized with CI.
- Maintain tests, analyzers, deterministic packaging, package-only consumers, and reproducibility checks in CI; publication remains a separately approved workflow.

## Coverage gaps and new type ideas
- Evaluate additional common primitives only through explicit ownership, dependency, and compatibility reviews; do not duplicate existing email, phone, country, currency, timezone, URL, IP, or CIDR types.
- Preserve exhaustive casing/parsing coverage for enum-like types such as `UsaState`; additional locales or source generation require separate compatibility analysis.
- Add serialization and EF Core value converter samples for each backed type to validate ORM usability.
