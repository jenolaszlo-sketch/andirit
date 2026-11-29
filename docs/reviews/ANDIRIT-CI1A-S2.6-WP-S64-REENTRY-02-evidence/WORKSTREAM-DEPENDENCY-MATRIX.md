# WORKSTREAM-DEPENDENCY-MATRIX — S6.4 re-entry

## 1. Matrix

| Work item | Required behavior | Current status | Storage dependency | Implementation eligibility | Qualification eligibility | Closure eligibility | Required evidence | Next action |
|---|---|---|---|---|---|---|---|---|
| D3-01 calls/references ledger (C1, C2) | Exact ordered IDs from frozen ledgers; overload-separated cross-project calls | Not implemented (C2 slice covers the same lane) | None | Proceed | Proceed | Deferred (full campaign) | Remaining corpora ledgers | Extend campaign to C1 |
| D3-02 aggregate graph census (C1–C4) | Exact node/edge ID sets + evidence `(kind, source, target, location)` | **C2 37/97 and C4 42/107 exactly match** this commission; C1/C3 outstanding | None | Proceed | Proceed (graph/occurrence lanes) | Deferred | C1/C3 censuses | Extend campaign to C1/C3 |
| D3-03 traversal + raw mirror census | One mirror row per ledger ID; manifest maps every physical row; rebuild preserves canonical cardinality | Not implemented | Partial (mirror census itself independent; reopen-after-rebuild qualification is storage-conditioned) | Proceed | Partial | Deferred | Mirror census receipts | Implement raw-mirror census lane |
| D3-04 initial publication / invisibility | Staged changes invisible before complete; integrated occurrence availability after | **Verified for C4** (Available, 51/51 ledger IDs, 50/1 contributors); graph-only invisibility checks outstanding | None | Proceed | Proceed | Deferred | Graph-only availability controls | Add staged-read negative controls |
| D3-05 replacement deltas | All node IDs stable; expected `declares` edge replacements | Not implemented | None | Proceed | Proceed | Deferred | Variant censuses | Implement replacement lane |
| D3-06 deletion deltas | Exact removals with retained contexts | Not implemented | None | Proceed | Proceed | Deferred | Variant censuses | Implement deletion lane |
| D3-07 known-failure publication | Prior ledger unchanged after fault + reopen; exactly one fault-hook hit; clean retry | Not implemented | Partial (managed fault injector is in-process; *reopen corroboration* after a commit-unknown outcome touches recovery semantics) | Proceed (bounded) | Suspended for adverse-condition claims | Deferred | Known-failure receipts | Implement with fault injector; qualify only within S6.2 scope |
| D3-08 reopen (+ H1 historical copies) | Fresh-process reads identical bindings; H1 copies only as disposable copies | **Reopen verified** (fresh-process censuses identical, C2+C4); H1 outstanding | Mandatory for H1 | Proceed for reopen | Proceed for reopen; **suspended for H1** | Deferred | H1 copy policy receipts | Suspended pending F-S64W-01 |
| C4 occurrence ledger (R1-01) | Exact ledger from the accepted authority | **Resolved by R2 + re-verified exactly this commission** | None | Complete | Complete | **Supported** | Done (frozen ledger; 51/51 match) | None |
| F-S64W-01 compatibility non-mutation | Incompatible store refused before any persistent mutation | **Open — external storage dependency** (DELTA-INV-01 W-03/W-08/W-09) | Mandatory | **Suspended** (Andirit workaround prohibited) | **Suspended** | Blocked on storage successor | Storage successor capability qualification + consumer integration + requalification | `LATTICEDB-STORAGE-ARCH-INV-01` |
| R1-04 H1 historical-store campaign | H1 stores exercised as disposable copies | Not executed | Mandatory | Suspended | Suspended | Blocked | Same as F-S64W-01 | Same as F-S64W-01 |
| R1-06 seal-procedure adjudication | Owner adjudication of permitted claim | Open; content integrity established | None | None (record only) | N/A | Owner decision | Owner decision | Owner adjudication |
| S6.5 platform certification | Broader platform matrix (macOS x64 etc.) | Out of S6.4 scope | None | Deferred | Deferred | Deferred | Separate commission | Separate commission |
| Publication / release (v0.2.0-preview.7 boundary) | Release gates incl. storage-dependent R2-G9 invariant | Gated by F-S64W-01 | Mandatory for the affected gate | N/A | N/A | Blocked for the affected gate | F-S64W-01 closure | None until storage successor |

## 2. Dependency distinctions (explicit)

- **Implementation vs qualification**: implementation of the graph/occurrence
  ledger lanes proceeds now; their *formal independent qualification* is a
  separate commission and is not claimed by this re-entry.
- **Integration vs publication**: the F-S64W-01 storage gate blocks the
  affected release gate (non-mutating refusal) but does **not** block unrelated
  development; conversely, completing unrelated lanes does not satisfy the
  storage-dependent release gate.
- **Sequencing**: a storage successor becomes closable only through the
  downstream sequence in `DOWNSTREAM-STORAGE-INTEGRATION-REQUIREMENTS.md`.