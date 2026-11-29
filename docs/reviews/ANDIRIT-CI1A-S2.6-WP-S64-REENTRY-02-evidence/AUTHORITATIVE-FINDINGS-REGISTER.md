# AUTHORITATIVE-FINDINGS-REGISTER — S6.4 re-entry reconciliation

Recovered from the authoritative records: `ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01.md`
(finding definitions), `-R1.md` (re-entry reconciliation),
`ANDIRIT-CI1A-S2.6-WP-S64-IMPL-01.md` (D3 implementation attempt and blocker),
`ANDIRIT-CI1A-S2.6-WP-S64-MIRROR-REMED-CLOSE-01.md`,
`ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-QUAL-01-R1` (R2 qualification findings), and
`ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01` (delta investigation). No
finding's meaning was inferred from its identifier alone; each entry cites its
source definition.

## 1. Findings and classifications

| ID | Original contract (source definition) | Confirmed behavior | Affected baseline | Current status | Storage dependency | Category |
|---|---|---|---|---|---|---|
| **DF-1** | Full D3 real-fixture campaign (joint graph/occurrence/raw-mirror corpus); "qualification of existing behavior" deferred to S6.4 (Stage-6 residual register, `-ENTRY-01-obligation-inventory.md`) | D3 campaign not executed before this re-entry; corpus/oracle/ledgers frozen; D3 implementation attempt blocked by R1-01 | `ec984bf` re-entry baseline; R2 candidate `f8c8a289` | **Open**; first slice implemented this commission (C2+C4 graph + occurrence + reopen lanes exactly match frozen ledgers) | Partial — graph/occurrence lanes independent; raw-mirror census, failure/reopen and H1 lifecycle lanes storage-dependent | **B** |
| **F-S64E-03** | DF-1 evidence gap: S2.5 parity cannot establish traversal order, nonempty references, raw mirror multiplicity/endpoint mapping, full lifecycle events; add only the missing observations (`-ENTRY-01.md` §findings) | Missing observations still outstanding (traversal order, raw mirror census, lifecycle events) | Same as DF-1 | **Open** | Partial — traversal/mirror census implementable now; lifecycle events under failure/reopen storage-dependent | **B** |
| **F-S64E-04** | Corpus and oracle preparation: freeze a finite lifecycle fixture manifest and independent expected ledgers before deriving candidate results | Corpus + oracle + ledgers frozen (`ENTRY-01-R1-evidence`, 27 validation checks); C4 occurrence ledger was the blocked remnant (R1-01) and is now resolved by R2 + re-verified exactly this commission | `1776ea8` re-entry seal | **Partially discharged**; ledger closed, H1 execution outstanding | H1 historical-copy execution storage-dependent (predecessor stores) | **B** |
| **F-S64E-05** | Qualification execution pending: attributable exact-candidate Windows x64 and genuine hosted Ubuntu x64 runs plus separate reviewer replay (`-ENTRY-01.md`) | No D3 campaign previously executed; this commission executed an exact-candidate Windows x64 run of the implemented slice | `f8c8a289` (this run) | **Open** for the full D3 set; storage-independent lanes executable now | Partial — hosted/independent qualification of graph/occurrence lanes proceeds; failure/reopen/H1 lanes deferred | **B** |
| **R1-01** | C4 exact occurrence ledger blocked: production `compctx2` host-dependent vs oracle `compctx1` (`-IMPL-01.md` §2) | **Resolved by R2**: successor `compctx3`/`compctx4` domains, content-bound `refctx1` references, frozen target-framework ledger, independent C4 oracle agreement (R2 qualification §5); re-verified exactly through the durable-publication lane this commission (51/51 IDs, 50/1 contributors) | `f8c8a289` | **Resolved/accepted** | None | **D** |
| **R1-02** | C1 graph non-invariance deltas recorded as expected, not defects (`-ENTRY-01-R1.md` §6) | Recorded expected deltas; no defect | `1776ea8` | Accepted | None | **D** |
| **R1-03** | Synthetic-merge checkout authorization is remediation-specific (`-ENTRY-01-R1.md` §6) | No synthetic-merge checkout proposed for this work; hosted execution-relevant equivalence independently established (DELTA-INV-01 INV-03); the scope restriction stands | — | Accepted (scope restriction retained) | None | **D** |
| **R1-04** | H1 historical stores not exercised in re-entry (`-ENTRY-01-R1.md` §6; `-IMPL-01.md` §4) | H1 historical-store campaign never executed | `1776ea8` | **Open** | **Mandatory** — exercising predecessor-generation stores is exactly the F-S64W-01 scenario (authoritative-state inspection without mutation is unavailable) | **C** |
| **R1-05** | D3 implementation pending (`-ENTRY-01-R1.md` §6) | First slice implemented and verified this commission (D3-01/02/04/08-reopen for C2/C4); remainder (D3-03 raw mirror, D3-05/06/07, C1/C3/variants, H1) outstanding | `f8c8a289` | **Partially discharged** | Partial | **B** |
| **R1-06** | Prior producer/qualification payloads contain a pre-seal `manifest.json`; own seal-delta rule reports `M` not `A`; owner adjudication required (`-IMPL-01.md` §5) | Content integrity established (hashes/trees/binaries verify); sealing-procedure claim not permitted as written; owner adjudication outstanding | `870b600`, `b3951c79` | **Open — owner adjudication required** | None | **E** |
| **F-S64W-01** | New: registered this commission from DELTA-INV-01 (see `STORAGE-DEPENDENCY-RECORD.md`) | Demonstrated: preflight authorization can rest on stale checkpointed state; refused writable opens mutate before refusal | `f8c8a289` + LatticeDbSharp `0.2.0` | **OPEN — EXTERNAL STORAGE DEPENDENCY; ANDIRIT REMEDIATION SUSPENDED** | This finding **is** the storage dependency | **C** |

## 2. Closed predecessors (preserved, not reopened)

F-S64E-01, F-S64E-02, F-S64R-01, F-S64R-02 (mirror remediation, 21 gates
accepted); R2-F01…R2-F09, OCC-ID-01…05 (R2 remediation, R2 qualification).
Reopening is permitted only on new evidence of a relevant regression.

## 3. Classification summary

- **Category A** (independent implementation + qualification): the
  storage-independent lanes of DF-1/F-S64E-03/F-S64E-05/R1-05 — implemented and
  executed this commission; formal independent qualification remains a separate
  commission.
- **Category B** (implementation proceeds, storage-dependent qualification):
  DF-1, F-S64E-03, F-S64E-04, F-S64E-05, R1-05 — the raw-mirror census,
  known-failure/reopen-under-adverse-conditions and H1 lanes.
- **Category C** (storage-blocked): R1-04 (H1 historical stores) and the
  correctness work of F-S64W-01 itself.
- **Category D** (already supported): R1-01, R1-02, R1-03.
- **Category E** (insufficient evidence/authority): R1-06 — minimum action:
  owner adjudication of the permitted sealing-procedure claim.