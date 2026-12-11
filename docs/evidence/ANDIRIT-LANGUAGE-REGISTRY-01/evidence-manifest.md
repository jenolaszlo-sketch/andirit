# D-LR038 — Evidence manifest

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-01 · **Recorded:** 2026-12-11.

Machine-readable manifest: [`manifest.json`](manifest.json).
Detached seal receipt: [`seal-receipt.md`](seal-receipt.md) (records the
manifest's SHA-256 and the sealed commit).

## Distinguished identities

| Identity | Value |
| --- | --- |
| Admitted predecessor documentation candidate | `a22dbbd` |
| Canonical branch after authorized predecessor integration | `main` = `a22dbbd` |
| Registry implementation candidate (sealed commit) | see `seal-receipt.md` |
| Validator qualification identity | 28/28 controls (PC-01…PC-08, NC-01…NC-20) |
| Final sealed evidence identity | manifest SHA-256 in `seal-receipt.md` |

## Manifest rules

- The manifest hashes the 34 commission files with SHA-256 over working-tree
  bytes as authored (LF). Git normalizes line endings on commit per the
  repository's `.gitattributes`; verification therefore re-normalizes to LF
  before hashing (recipe in the seal receipt).
- The manifest never hashes itself, and the receipt is outside the manifest —
  no self-referential hashing.
- The pre-existing owner modification
  `tests/Andirit.TreeSitter.Tests/TreeSitterEcmaExportShapeTests.cs` is excluded
  and preserved uncommitted.