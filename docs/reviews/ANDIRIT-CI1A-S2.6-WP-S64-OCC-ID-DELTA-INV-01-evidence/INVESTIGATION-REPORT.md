# ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01 — INVESTIGATION REPORT

**Independent, evidence-driven delta investigation of the remaining R2
framework and compatibility-remediation qualifications.**

## Terminal disposition: **B — SUPPORTED WITH ADDITIONAL EXPLICIT QUALIFICATIONS**

All investigated correctness invariants are established **within an explicit,
enforceable operational contract**. No mandatory correctness or provenance
defect is confirmed, and no mandatory invariant remains unresolved. The
additional qualifications (Q-WAL-1..5, Q-FW-1..3, Q-PROV-1) are documented,
justified, bounded, and suitable for explicit owner acceptance. Formal R2
remediation closure remains an owner decision and is **recommended with these
qualifications recorded**.

## 1. Reviewed candidate and dependency identities

| Subject | Identity |
|---|---|
| Production candidate commit / tree | `f8c8a289d3f8a828e87a9833e32dfa13d8044708` / `7dde06806d37f2b57f4464ee7adc7ffac14659ce` |
| Final commissioned seal commit / tree | `f8d03fa1c5a531e58c7552c27d6ede7a6cdd163f` / `85886a840b8cac9fcbe2c19123df4067c9acdb96` |
| LatticeDbSharp | `0.2.0`; managed SHA-256 `d803ca19fad1c0628558b0c8f6b5387471ef72d69db67a543e5b3e7c4555cf46`; native win-x64 SHA-256 `3dec7386cf0adbf96962f89ab818a4236afc82bbf80086b30a87cecdbacfd6c1` (matches package `asset.json`) |
| LatticeDB native upstream | v0.15.0 `9800159e…` + `durable-recovery` patch; pinned header hash `07fcb390…` recomputed and matched |
| Binding source | `lattice-db-sharp` @ `40bc81ce8806602d09017037ed3e13c39d342109` |
| SDK / host runtime | 10.0.401 / 10.0.12 (win-x64) |
| Qualification payload / seal | `55a841a…`/`ca9e0e8…`; `0afd0fc…`/`165b4743…` |

## 2. Prior qualification manifest verification

**Verified independently and passed.** Seal structure, manifest-only seal
delta, all 29 entries against the sealed git blobs (byte counts and SHA-256),
manifest self-consistency, and the seal SHA-256
`dc2d2ef8b0d083c0b80aa4d001449e3a57114c76961ab8a08874f8c6fbe7cb33` (the SHA-256
of the sealed manifest blob). Working-tree copies are CRLF-converted locally;
the sealed blobs are authoritative. An untracked, unsealed prior
`DELTA-INV-01-evidence` directory exists elsewhere and was **not** relied upon.
Details: `BASELINE-RECONCILIATION.md`.

## 3. Individual dispositions

| Item | Disposition | Basis |
|---|---|---|
| **INV-01** WAL-aware preflight | **SUPPORTED WITH QUALIFICATIONS** | 16 adversarial cases + isolation probe; preflight non-mutating everywhere; stale-state authorization possible (Q-WAL-1) but no end-to-end incorrect authorization; refused writable opens of WAL-bearing stores mutate via engine recovery (Q-WAL-2); prerequisites unenforced (Q-WAL-3); blindness caused by `ReadOnly` not `EnableWal=false` (Q-WAL-4); stale false negative possible (Q-WAL-5) |
| **INV-02** Framework inventory | **SUPPORTED WITH QUALIFICATIONS** | F-01..F-12 + multi-patch probe; listed-assembly presence fully enforced; unexpected/substituted references enter the context but always change content-bound identity (no silent identity collision); deterministic, order- and path-independent identity; pack-content integrity rests on filesystem trust (Q-FW-1..3) |
| **INV-03** Hosted provenance | **SUPPORTED WITH QUALIFICATIONS** | Hosted metadata: candidate run executed exact candidate; seal run executed `bea32ec` (tree `73d2a835`), not commissioned `85886a8`; execution-relevant equivalence independently established (7 doc-only files, empty execution-input diff, CI binding scoped to `src tests .github`); exact-object hosted execution of the commissioned seal never occurred (Q-PROV-1) |
| **INV-04** Qualification boundaries | **Legitimate scope boundaries / documented assumptions / preserved findings** | Single-patch boundary with selection rule now exercised; pack-root consumer-runtime derivation is a documented, unenforced assumption with content-bound identity; DF-1, F-S64E-03/04/05, R1-04/05 preserved unchanged |

## 4. Adversarial experiment results (summary)

- **WAL (16 cases)**: W-01/W-02/W-02b/W-05/W-06/W-07 behaved exactly as the R2
  qualification recorded. W-03/W-08/W-09: preflight **accepted** on stale
  (checkpointed) state while the authoritative recovered state was generation-2
  incompatible; writable open **refused**, with file mutation (main DB rewritten,
  WAL truncated). W-04: preflight refused a store whose recovered state is
  compatible. W-07: uncommitted frames rolled back correctly. W-10b/c/d: invalid
  WALs fail closed at writable open, no mutation. W-09b: concurrent writer lock
  makes both preflight and writable open fail closed.
- **Framework (12 cases + baseline + multi-patch)**: see §3/INV-02 and
  `FRAMEWORK-INVENTORY-INVESTIGATION.md`. Independently reproduced the R2
  matrix (163/164/167/121 references; net10.0 set hash `9973286b…`).
- Controls: positive control (stale-vs-recovered divergence detection) and
  negative controls (refusal detection for main-DB-incompatible stores) both
  behaved as required.

## 5. Confirmed defects

**None.** Six new qualifications were recorded (D-INV-01..06); no
DEFECT-CONFIRMED classification was reached for any commissioned case.

## 6. Retained qualifications and supported-scope restrictions

Q-WAL-1..5 (WAL), Q-FW-1..3 (framework/pack integrity and single-patch scope),
Q-PROV-1 (hosted exact-object execution) — each with its evidence pointer in
`FINDINGS-REGISTER.md`. Prior R2 qualifications remain in force and are
re-confirmed where this commission tested them (§4).

## 7. Preserved open findings

DF-1, F-S64E-03, F-S64E-04, F-S64E-05, R1-04, R1-05 — open, unchanged, release-
gate implications intact. D3 suspended; S6.4 closure not granted.

## 8. R2 formal closure recommendation

**Recommended, with the six qualifications attached.** The R2 remediation's
correctness claims hold within the stated operational contract; the outstanding
uncertainties commissioned here are now characterized with reproducible
evidence and are qualification-shaped, not defect-shaped.

## 9. Minimum next commission

Optional, owner's choice: (a) bounded "WAL-ownership enforcement for the
compatibility preflight" commission (preflight fails closed or explicitly
guards non-empty WALs; targeted regression coverage for heterogeneous WAL
fixtures), or (b) archival closure under disposition B. Neither is required for
the B disposition itself. See `OWNER-DECISION-RECOMMENDATION.md`.

## 10. Evidence package, manifest verification and seal identities

Package: `docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01-evidence/`
in the isolated investigation worktree. Contents: this report, five
investigation/classification documents, findings register, owner recommendation,
reproduction instructions, `evidence-manifest.sha256` (self-excluding manifest
of every package file), `machine-readable/` (6 JSON + environment text files),
`harness/` (full independent harness sources and drivers), `logs/` (167 raw
execution logs). The seal is a single add-only commit
(`docs(stage6): seal independent delta investigation …`) whose delta is exactly
the manifest file; the seal SHA-256 is the SHA-256 of the manifest file.
Post-seal verification: recompute every listed file's SHA-256 and byte count from
the sealed git blobs and compare (script: `harness/scripts/seal-package.py`,
which performs the verification at seal time); the exact seal identities are
recorded in `SEAL-IDENTITY.txt` (post-seal note, deliberately outside the sealed
payload) and reproduced in the commission's final message.

## 11. Production and sealed-evidence integrity

- Production candidate unchanged: the investigation worktree HEAD remained at
  `f8c8a289…`; no `src`, `tests`, packaging, or workflow file was modified
  (`git status` clean except the new evidence directory).
- The preceding qualification evidence was not modified; the qualification
  worktree's sealed content verified byte-identical (§2).
- No merge, publish, tag, release, or credential acquisition was performed.
- Temporary harnesses/fixtures ran only in isolated directories
  (`C:\Windows\Temp\opencode\s64-delta-inv`, `D:\opencode\s64-delta-inv`) with
  the machine-wide .NET installation untouched (isolated pack copies).

---

*Independent investigation performed from clean detached worktree
`D:\opencode\s64-delta-inv\occ-id-delta-inv-01` at
`f8c8a289d3f8a828e87a9833e32dfa13d8044708`; evidence sealed separately from the
preceding qualification evidence.*