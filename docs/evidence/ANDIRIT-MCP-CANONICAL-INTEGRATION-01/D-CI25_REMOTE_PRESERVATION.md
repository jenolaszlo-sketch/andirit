# D-CI25 — Remote evidence preservation register

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13
**Requirement (charter §6.4):** sufficient successor evidence preserved on an authorized remote
so the integration decision is reconstructible independent of the current workstation; inspect
for credentials/secrets/machine config before committing; a workstation-only path must not be
represented as remotely preserved.

## Durability arrangement

| Layer | Location | Content |
|---|---|---|
| **Remote (authoritative preservation)** | canonical `main`, branch `docs/evidence/ANDIRIT-MCP-CANONICAL-INTEGRATION-01/` | the complete successor evidence set (D-CI01..D-CI28 as markdown), plus `evidence-manifest.sha256` (SHA-256 over every committed evidence file, self-excluded per the repository convention) |
| **Workstation receipt package** (sealed, referenced by identity) | `D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-MCP-CANONICAL-INTEGRATION-01\package\` | the same deliverables + `SHA256_MANIFEST.md` + `SEAL_RECEIPT.json` (package seal) |
| **Raw interaction transcripts** | `D:\projects\Andirit\scratch-cc\agent-evidence{,2,3}\` (untracked) | raw JSON-RPC request/response pairs referenced by identity from D-CI19/D-CI20; the committed narrative includes the substantive quoted responses so raw files are supporting, not load-bearing |

## Pre-commit secret/config inspection (performed)

- No credentials, tokens, private keys in any deliverable (configuration used was env-var
  repository paths only).
- Machine-specific paths appear only as the canonical workstation checkout path
  (`D:\projects\Andirit`) and family fixture/feed directories under `D:\projects\Andirit\scratch-cc\`,
  consistent with the repository's existing operational documentation — no private machine
  configuration beyond what the predecessor operational adoption commission deliberately
  committed (recorded, and the tool-package route now documented as the portable alternative).
- The two "secret material" surfaces checked: package feeds (local only, no credentials) and
  CI status (public check names only, no logs embedded).

## Integrity chain

1. Each committed evidence file's hash is recorded in the in-repo
   `evidence-manifest.sha256` (regenerated after any change; mismatch ⇒ post-seal alteration).
2. The workstation package's `SHA256_MANIFEST.md` + `SEAL_RECEIPT.json` record the same
   identities at seal time; the in-repo copies are byte-identical.
3. Cross-reference: the seal receipt records the canonical revisions (`fbd9e06`, `8258494`),
   the merge commit identity, the package hashes, and the ownership release — the integrated
   record is reconstructible from the committed evidence alone.
4. The predecessors' evidence is preserved by their own sealed identities (in-repo adoption
   manifest verified 6/6; closure workstation manifest verified 8/8; D-CI04) and is referenced,
   not copied, into the successor set.