# D-CI04 — Predecessor evidence integrity verification

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Verified:** 2026-12-13

## Package 1 — ANDIRIT-MCP-OPERATIONAL-ADOPTION-01 (in-repo evidence)

- **Location:** `docs/evidence/ANDIRIT-MCP-OPERATIONAL-ADOPTION-01/` (committed; final seal
  commit `56c8c6b` = PR #15 head — remote-verified on `refs/heads/commission/mcp-operational-adoption-01`).
- **Contents (7 files):** dogfooding-ledger.md, evidence-manifest.sha256, phase-a-b-reconciliation.md,
  phase-c-protocol.md, phase-h-agent-integration.md, remediation-register.md, terminal-report.md.
- **Integrity verification:** all 6 manifest-listed files re-hashed from the committed blobs at
  seal commit `56c8c6b` via `git cat-file blob` (raw bytes, cmd redirection) — **6/6 match** the
  sealed SHA-256 manifest.
- **Method note (recorded for reproducibility):** two verification attempts produce false
  mismatches if done naively: (a) hashing the *working-tree* files fails because
  `core.autocrlf` checks the blobs out with CRLF while the seal hashed LF content;
  (b) PowerShell `>` redirection corrupts byte streams (UTF-16 re-encoding). Raw blob
  redirection via cmd.exe is the reproducible method.
- Historical evidence preserved **unmodified** — this commission made no change under
  `docs/evidence/ANDIRIT-MCP-OPERATIONAL-ADOPTION-01/`.

## Package 2 — ANDIRIT-MCP-CANONICAL-CLOSURE-01 (workstation receipts)

- **Location:** `D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-MCP-CANONICAL-CLOSURE-01\package\`
- **Contents (10 files):** D-CC01 (admission), D-CC02 (state reconciliation), D-CC03
  (inventory/decision ledger), D-CC05 (core freshness correction + witnesses + DEV-01 +
  false-alarm record), D-CC12 (tool distribution qualification), D-CC14 (hosted PR #16
  qualification), D-CC15 (dogfood + production finding), D-CC20 (terminal report + ownership
  release), SHA256_MANIFEST.md, SEAL_RECEIPT.json.
- **Integrity verification:** all 8 manifest-listed evidence files re-hashed — **8/8 match**
  the sealed SHA-256 manifest (manifest and seal receipt excluded from self-coverage by design;
  seal receipt records the package identity, PR #16, candidate head `1ce271d`, and the
  ownership release).
- **Preservation limitation:** this package is **workstation-only** (not on a Git remote).
  Its durable remote preservation is established by this commission as committed successor
  evidence referencing these identities (see D-CI25); the workstation path is NOT represented
  as remotely preserved.

## Cross-commission identity reconciliation

| Identity | Predecessor claim | Independent verification |
|---|---|---|
| PR #16 head | `1ce271d` | GitHub API + ls-remote + local HEAD: match |
| PR #15 head | `56c8c6b` | GitHub API + ls-remote + in-repo seal commit: match |
| Required hosted checks (6) | all SUCCESS | GitHub statusCheckRollup on `1ce271d`: all SUCCESS (re-verified at admission; re-run on `d1ee95b` pending) |
| Tool package SHA-256 | `1EDB5C94…67BCB` | recorded in D-CC12; regenerated from frozen canonical source in this commission (D-CI16) — hashes expected to change with the new source revision, predecessor hash preserved as historical identity |
| CC-W01..W10 | 10/10 | re-executed on the candidate (D-CI10) |
| Ownership release | D-CC20 §5 | confirmed at admission (workspace idle, predecessors stopped) |
