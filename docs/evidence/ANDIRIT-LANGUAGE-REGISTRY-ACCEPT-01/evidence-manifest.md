# D-LA132 — Evidence manifest

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-ACCEPT-01 · **Recorded:** 2026-12-11.

Machine-readable manifest: [`manifest.json`](manifest.json) (28 files, SHA-256).
Detached seal receipt: [`seal-receipt.md`](seal-receipt.md) (records the
manifest's SHA-256 and the final canonical identity).

## Receipt index

| Phase | Receipts |
| --- | --- |
| A | [phase-a-admission-and-environment.md](phase-a-admission-and-environment.md) |
| B | [phase-b-baseline-requalification.md](phase-b-baseline-requalification.md) |
| C | [phase-c-reconciliation.md](phase-c-reconciliation.md) |
| D/E | [phase-d-e-continuous-assurance.md](phase-d-e-continuous-assurance.md) |
| F | [phase-f-assurance-qualification.md](phase-f-assurance-qualification.md) |
| G/H | [phase-g-h-integration.md](phase-g-h-integration.md) |
| Successors | [successor-handoff.md](successor-handoff.md) |
| Risk | [findings-and-risk-register.md](findings-and-risk-register.md) |
| Reconciliation | [gate-and-deliverable-reconciliation.md](gate-and-deliverable-reconciliation.md) |
| Terminal | [terminal-report.md](terminal-report.md) |

## Manifest rules

- The manifest hashes commission artifacts with SHA-256 over working-tree bytes;
  registry-region hashes are LF-canonical.
- The manifest never hashes itself, and the receipt is outside the manifest — no
  self-referential hashing.
- The pre-existing owner modification is excluded and preserved uncommitted.