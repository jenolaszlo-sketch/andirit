# EXECUTION-SUMMARY — ANDIRIT-CI1A-S2.6-WP-S64-IMPL-01-R2

Continuation of the S6.4 D3 implementation and evidence campaign on the R2
candidate, following re-entry under `ANDIRIT-CI1A-S2.6-WP-S64-REENTRY-02`.
Implementation and verification only — no independent qualification, no
production change, no storage remediation.

## Terminal disposition: **B — D3 IMPLEMENTATION COMPLETE WITH IDENTIFIED QUALIFICATIONS**

All independently executable mandatory D3 implementation and verification lanes
were executed on the exact candidate and are complete. The remaining items are
explicitly qualified: (i) recorded discrepancies (F-S64I-01…04) with precise
qualification implications, (ii) storage-dependent exclusions (F-S64W-01,
R1-04/H1, adverse recovery) registered and untouched, and (iii) host-bound
occurrence-identity comparison limits. No confirmed Andirit correctness defect
prevents independent qualification of the authorized scope; no storage
workaround was manufactured.

## Work packages

| WP | Result |
|---|---|
| **WP-01 quality-label adjudication** | **QL-C.** Production's `depends-on` project→project = `resolved` conforms to the feature matrix and historical accepted evidence; the frozen ledger's `structural` label is the oracle's internal bucket convention; the D3-02 evidence tuple excludes quality (advisory). Findings F-S64I-01 (governance, incl. the `imports` matrix inconsistency). No production change; frozen ledgers preserved. |
| **WP-02 C1/C3 + variant lanes** | All six lanes: **every frozen ledger record present with zero blocking conflicts** (C1 118/350 ×4 lanes, C3 14/22, C3 no-ALib 10/16); reopen identical everywhere; extras precisely attributed (External loose unit 6N/13E; default-glob `Anchor.cs` 6N/8E — F-S64I-02); `symbols-core`/`symbols-leaf` not independently executable (constructions not frozen — F-S64I-04); C4 occurrence lane exact (51/51, 50/1). |
| **WP-03 raw mirror census** | C2/C4/C1 + post-lifecycle: physical == logical == manifest, no duplicates/orphans/manifest-missing rows, valid endpoints, canonical rebuild after reopen. Physical inspection independent of the projection. |
| **WP-04 D3-05/06 replacement/deletion** | Lifecycle sequence: baseline → variant replacement (six `declares` edges replaced, node IDs stable) → Solo deletion (**exactly −11 nodes/−20 edges** as documented) → repeated equivalent operation (identity stable). Post-deletion physical mirror == logical. Fail-safe cross-universe coverage merge recorded (undeclared unit-set shrink). |
| **WP-05 D3-04 staged invisibility** | Discriminating control: while the second run was staged (Running, batches extracted), the published edge ID set equaled the **baseline** census exactly (363/363) and the publication binding stayed the base run; after completion it equaled the **source-changed** census exactly. |
| **WP-06 D3-08 reopen** | Fresh-process reopen censuses identical in all lanes (Windows + WSL Linux). Adverse recovery explicitly excluded (F-S64W-01). |
| **WP-07 hosted execution** | Exact-candidate hosted CI run `46143882731` (pack + windows/ubuntu/macos, all success; ubuntu-latest ✅). Genuine WSL Linux campaign lane: C4 graph ledger **exact** (42/107) and reopen identical; cross-platform graph identities identical; `compctx3`/occurrence identities legitimately pack-content-bound (10.0.12 vs 10.0.14). |

## Verification

| Check | Result |
|---|---|
| Targeted regression (affected contracts) | **21 passed / 0 failed** (`OccurrenceIdentityTransitionTests`, `FrameworkReferenceResolutionTests`, `IncompatibleGenerationStore_IsRefusedWithoutPersistentMutation`) |
| S6.4 C4 successor tests | **4 passed / 0 failed** |
| Ledger comparisons (all lanes) | all frozen records present; 0 blocking conflicts; reopen identical; advisory deltas counted |
| Physical mirror censuses | all invariants hold |
| Production integrity | candidate → package tree diff: evidence directory only; zero production changes |

## Findings

- Preserved: DF-1, F-S64E-03/04/05, R1-04 (storage-blocked), R1-05 (partially
  discharged), R1-06 (owner adjudication), R1-01/02/03 (supported),
  F-S64W-01 (OPEN, external; no native remediation attempted).
- New: F-S64I-01 (quality-label governance), F-S64I-02 (oracle compile-scope /
  external-image conventions), F-S64I-03 (project-node display name, advisory),
  F-S64I-04 (C1/C3 successor occurrence ledgers + unfrozen symbol variants).

## Evidence

`docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-IMPL-01-R2-evidence/`: this summary,
`BASELINE-RECONCILIATION.md`, `QUALITY-LABEL-ADJUDICATION.md`,
`CORPUS-LEDGER-RESULTS.md`, `D3-03-RAW-MIRROR-CENSUS.md`,
`D3-04-STAGED-INVISIBILITY.md`, `D3-05-06-REPLACEMENT-DELETION.md`,
`D3-08-REOPEN-RESULTS.md`, `HOSTED-EXECUTION-RECORD.md`,
`PRODUCTION-CHANGE-INVENTORY.md`, `AUTHORITATIVE-FINDINGS-REGISTER.md`,
`STORAGE-DEPENDENCY-BOUNDARY.md`, `INDEPENDENT-QUALIFICATION-HANDOFF.md`,
`REPRODUCTION-INSTRUCTIONS.md`, `evidence-manifest.sha256`, plus `harness/`
(sources + drivers), `machine-readable/` (censuses, comparisons, mirror
censuses, visibility, hosted capture) and `logs/` (raw execution logs).
Sealed separately; payload/tree/seal/manifest identities are reported after
sealing and recorded in `SEAL-IDENTITY.txt`.

## Confirmation

F-S64W-01 remains open; no native storage remediation was attempted inside
Andirit; no production code, test, package configuration, workflow, dependency
or previously sealed evidence was modified; no merge, tag, release or
publication was performed.