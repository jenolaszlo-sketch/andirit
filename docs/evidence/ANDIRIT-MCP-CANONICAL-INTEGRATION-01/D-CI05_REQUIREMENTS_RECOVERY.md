# D-CI05 — Original requirements recovery and traceability report

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13

## Scope of the bounded recovery attempt (charter §6.2)

Targets: the original verbatim text of `G-OA01`..`G-OA22`, `D-OA22`..`D-OA25`, the eighteen
mandatory owner questions, and the eight outstanding ratification decisions of
`ANDIRIT-MCP-OPERATIONAL-ADOPTION-01`.

## Sources examined (all negative for verbatim text unless noted)

| # | Source | Result |
|---|---|---|
| 1 | Repo `docs/evidence/ANDIRIT-MCP-OPERATIONAL-ADOPTION-01/` (all 7 files, seal `56c8c6b`) | Deliverable/gate **identifiers** cited (D-OA01..07, 13..23, 25; G-OA01, G-OA22) but **no verbatim gate text**; the predecessor's own terminal report declares "the brief's verbatim gate text is not reproducible from the receipt files on this workstation" |
| 2 | Repo `docs/mcp-operational-guide.md` (cites OA references) | Operational guidance only; no gate text |
| 3 | Workstation receipts `D:\workstation-ops\workstation-toolkit\state\receipts\` (recursive) | **No file references G-OA/D-OA identifiers at all** |
| 4 | Entire workstation-toolkit tree (`D:\workstation-ops\workstation-toolkit\`, recursive, md/json/txt) | **No match** for `G-OA01`, `D-OA25`, "eighteen mandatory" |
| 5 | Repo git history (evidence sealed in-repo; no other OA-bearing paths found via recursive grep of tracked content) | no verbatim text |

## Recovery verdict

- **Recoverable:** the **eight ratification decisions** (terminal-report.md §4 — each with the
  decision taken, the rejected alternative, and why it needed the owner). Reconciled in D-CI06.
- **Unrecoverable:** the verbatim text of G-OA01..G-OA22, the full D-OA22..D-OA25 requirement
  text (only their titles/roles are cited), and the eighteen mandatory owner questions.
  Per charter: the sources are documented, the original governance qualification is RETAINED,
  nothing was reconstructed from memory, and no unknown gate is marked passed.

## Traceability consequences

1. The adoption commission's Terminal A disposition remains qualified: it demonstrates the
   engineering outcomes against identifiers it could verify, not against recovered verbatim
   requirements. Historical governance closure remains **unconditional-closure-blocked**.
2. This commission's own gates (G-CI01..G-CI24) and deliverables (D-CI01..D-CI28) are fully
   enumerated in the active brief and are traceable without qualification.
3. An unrecoverable historical requirement does not invalidate independently established
   engineering evidence: the four defect corrections and the freshness correction are verified
   against the actual candidate implementation and re-executed witnesses (D-CI08, D-CI10) —
   independent of the lost brief text.
