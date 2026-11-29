---
workbench:
  type: spec
  workItems:
    - TASK-0001
    - TASK-0002
  codeRefs: []
  pathHistory:
    - "C:/docs/spec/README.md"
  path: /docs/spec/README.md
---

# Behavioral Specification Guide

The native structured specifications in the SpecAttest `incursa-types` project
are the normative source of truth. This directory is a reviewable repository
mirror and implementation aid for expected behavior of public concrete types.

## Purpose

Specifications define:
- valid and invalid inputs
- normalization and canonical representation
- parse and formatting contracts
- error behavior
- converter and serialization behavior
- compatibility decisions when behavior changes are proposed

Repository specs and tests must trace to the stable native requirement IDs.
Neither Markdown nor passing tests substitute for normative SpecAttest records.

## Required files

- `docs/spec/types/<TypeName>.md`: one spec per public concrete type
- `docs/spec/compat-decisions.md`: case-by-case compatibility decisions
- `docs/spec/test-traceability.md`: mapping from spec clauses to test methods

## Status model

Each type spec should declare status:
- `Draft`: initial behavior capture
- `Approved`: reviewed and accepted as authoritative

## Change workflow

1. Create or revise the native SpecAttest requirement first, preserving stable identity and revision history.
2. Update or add the repository mirror.
3. Record a compatibility decision if behavior changes from existing runtime behavior.
4. Update tests and traceability mapping.
5. Merge only when native requirements, repository mirror, tests, and traceability are all present.
