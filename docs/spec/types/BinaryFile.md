---
workbench:
  type: doc
  workItems: []
  codeRefs: []
  pathHistory: []
  path: /docs/spec/types/BinaryFile.md
---

# BinaryFile Behavioral Specification

- Type: `BinaryFile`
- Namespace: `Incursa`
- Status: `Approved`
- Last Updated: `2026-02-19`

## Domain Purpose
Represents binary file content with optional file name and content type metadata.

## Canonical Value Model
- Backing representation: a private owned byte array plus immutable `FileName`
  and `ContentType` metadata.
- Canonical string representation: not applicable (binary domain object, no custom `ToString` contract).
- Equality/comparison basis: no byte-content value-equality contract is
  currently defined; compare `Content`, `FileName`, and `ContentType`
  explicitly when an application requires that policy.

## Input Contract
### Accepted
- Byte-array, span, stream, base64, path, and `FileInfo`
  constructor/factory inputs.
- Base64 factory overloads with explicit or default metadata.

### Rejected
- Invalid base64 payloads for `FromBase64`.
- Null/empty path for `FromPath`.
- Null `FileInfo` for `FromFileInfo`.

## Normalization Rules
- `FromBase64(base64)` defaults `FileName` to `file` and `ContentType` to `application/octet-stream`.
- `FromPath` and `FromFileInfo` infer media type from a bounded,
  case-insensitive extension table. Unknown extensions use
  `application/octet-stream`; inference has no MimeKit dependency.

## Public API Behavior
### Construction
- Constructors preserve provided metadata and copy bytes into owned storage.
- Stream construction reads from the stream's current position and does not
  take ownership of or dispose the input stream.
- Factory methods delegate to constructors with validated inputs.

### Parse/TryParse
- Not applicable: `BinaryFile` does not expose `Parse`/`TryParse`.

### Formatting/ToString
- Not applicable: no dedicated formatting API.

### Converters/Serialization
- JSON uses Base64 text, file name, and content type. `Content` is ignored;
  `ToArray()` returns a copy and `OpenRead()` returns a fresh read-only stream.

## Error Contracts
- Invalid base64 in `FromBase64` -> `FormatException`.
- Invalid path/file metadata arguments propagate framework argument exceptions.

## Compatibility Notes
- Behavior changes from previous runtime semantics require an entry in `docs/spec/compat-decisions.md`.

## Test Requirements
- Required scenario IDs for traceability:
  - BINARYFILE-CONSTRUCT-001
  - BINARYFILE-PARSE-001
  - BINARYFILE-TRYPARSE-001
  - BINARYFILE-FORMAT-001
  - BINARYFILE-CONVERT-001
  - BINARYFILE-MEDIATYPE-001
