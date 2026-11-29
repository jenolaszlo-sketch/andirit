# RELEASE-AND-CLOSURE-GATES — S6.4 re-entry

All gates below are preserved; none is waived, closed or downgraded by this
commission.

## 1. Gates that remain open (blocking for their scope)

| Gate | Requirement | Status | Blocking dependency |
|---|---|---|---|
| **F-S64W-01 / R2-G9 strict reading** | An incompatible store must be refused before any writable operation or observable mutation of persistent database state | **Open** | Storage successor (`LATTICEDB-STORAGE-ARCH-INV-01` + downstream integration + independent qualification) |
| **DF-1 / F-S64E-03** | Full D3 real-fixture campaign: joint graph/occurrence/raw-mirror evidence incl. traversal order, mirror multiplicity, endpoint mapping, full lifecycle events | **Open** | Implementation continues (Category A/B lanes); failure/reopen/H1 lanes storage-dependent |
| **F-S64E-04** | Corpus/oracle preparation complete | Partially discharged (ledger resolved by R2 + re-verified) | H1 historical-copy execution |
| **F-S64E-05** | Attributable exact-candidate Windows x64 + genuine hosted Ubuntu x64 execution + independent reviewer replay for the D3 set | **Open** | D3 campaign completion (storage-independent lanes proceed) |
| **R1-04** | H1 historical-store campaign | **Open** | F-S64W-01 |
| **R1-05** | D3 implementation | Partially discharged (C2/C4 ledger lanes) | Remaining lanes |
| **R1-06** | Owner adjudication of the permitted sealing-procedure claim | **Open** | Owner decision only |
| **S6.4 closure** | D3 campaign executed + independently qualified (`ANDIRIT-CI1A-S2.6-WP-S64-QUAL-01`) | **Not closed** | Above |
| **Release / publication** | `v0.2.0-preview.7` boundary; package publication | **Not authorized** | F-S64W-01 for the affected gate; S6.4 closure for the work package |

## 2. Gates that remain closed/accepted (within their scopes, unchanged)

- S6.1 cancellation, S6.2 durability, S6.3 publication correctness (S6.3 owner
  acceptance, seal `870b600`/`b3951c79`); mirror remediation 21 gates.
- R2 framework/identity remediation gates R2-G1…R2-G14 as qualified
  (qualification seal `0afd0fc`), with the owner-scoped acceptance recorded in
  `OWNER-SCOPED-ACCEPTANCE.md`.
- Stage-2 qualifications Q-L1…Q-L8, MR-1…MR-4, GH-1…GH-4, DF-1…DF-8 (as
  deferrals), Q-S61/Q-S62/Q-S63 series — carried unchanged.
- The P-03 erratum remains binding; macOS evidence is not S6.5 certification.

## 3. Explicit non-effects of this commission

- No S6.4 closure; no R2 unrestricted closure; no DF-1/F-S64E-03/04/05,
  R1-04/05 closure; no waiver or downgrade of any open finding.
- No release, tag, merge, publication, or credential acquisition.