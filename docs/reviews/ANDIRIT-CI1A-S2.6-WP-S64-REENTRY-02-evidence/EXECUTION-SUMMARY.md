# EXECUTION-SUMMARY — ANDIRIT-CI1A-S2.6-WP-S64-REENTRY-02

## 1. Execution record (all runs on the exact candidate `f8c8a289`, win-x64, .NET 10.0.12)

| Activity | Outcome | Evidence |
|---|---|---|
| Canonical repository / branch reconciliation | `main` = `99b04c0`; R2 candidate **not** integrated into `main`; active branch `remediation/s64-occ-id-01-r2` = `f8d03fa` | `machine-readable/git-identities.json` |
| S6.4 findings register recovery | 6 named open findings + 6 predecessors reconciled with source citations; R1-01 resolved by R2 | `AUTHORITATIVE-FINDINGS-REGISTER.md` |
| Dependency classification | Categories A/B/C/D/E assigned with evidence | `AUTHORITATIVE-FINDINGS-REGISTER.md` §3 |
| F-S64W-01 registration | OPEN — EXTERNAL STORAGE DEPENDENCY; Andirit remediation suspended | `STORAGE-DEPENDENCY-RECORD.md` |
| Campaign implementation (C2 + C4) | Built and executed | `logs/`, `machine-readable/` |
| C2 ledger comparison | **PASS** — 37/37 nodes, 97/97 edges, counts, by-kind, per-record evidence | `machine-readable/c2-report.json` |
| C4 ledger comparison | **PASS** — 42/42 nodes, 107/107 edges, counts, by-kind, per-record evidence | `machine-readable/c4-report.json` |
| C4 occurrence lane | **Available; 51/51 ledger IDs equal; 50/1 contributor distribution equal** | `machine-readable/c4-occurrences.json` vs frozen successor ledger |
| Fresh-process reopen (C2, C4) | **PASS** — reopen censuses identical | `machine-readable/c2-reopen-report.json`, `c4-reopen-report.json` |
| Raw occurrence-table inspection | 3 units; 50 + 1 facts to target `asmctx4:sha256:23ffa644…` | `machine-readable/c4-units.json` |
| Targeted regression (production suites) | **21 passed / 0 failed** (occurrence identity, framework resolution, incompatible-generation refusal) | `logs/test-targeted.log` |
| S6.4 C4 successor tests | **4 passed / 0 failed** | `logs/test-s64c4.log` |
| Production integrity check | candidate → this package tree diff = evidence package only | `machine-readable/git-identities.json` |

## 2. Failed / adjusted experiments (recorded, not hidden)

1. First census attempt failed with a tuple-reflection `NullReferenceException`
   (`GetProperty("Nodes")` returns null at runtime) — corrected via
   `ITuple` element access; documented in the harness.
2. First occurrence query returned `AnalysisUnavailable` — root cause: an
   unbound `CodeOccurrenceQuery` is refused by design; the production query
   requires the authority-bound envelope
   (`VerifiedCSharpOccurrenceAuthority.Bind(query, universe, compilation)`).
   Corrected; availability then `Available`.
3. First target comparison used a different repository scope, producing a
   different `asmctx4` target (`4d2b2e3e…`) because descriptor identities embed
   the repository id. Corrected to the S6.4 D3 convention `review:s64:d3-c4`;
   identity then matched the frozen ledger exactly.
4. Comparator initially flagged all file nodes' `Canonical` (mapping gap) and
   symbol nodes' `Category` (coarse-vs-fine kind) — both resolved as documented
   comparator conventions, not production differences.
5. One genuine delta remains: the `depends-on` project→project quality label
   (ledger `structural` vs production `resolved`; default-quality root cause in
   `AddEdge`). Recorded for qualification adjudication, not silently accepted.

## 3. Not executed (by design or blockage)

- Full regression campaign (not authorized; targeted subset only).
- C1/C3/variant ledger lanes, raw-mirror census (D3-03), known-failure (D3-07),
  H1 historical copies (D3-08/R1-04, Category C), hosted Linux execution,
  independent qualification (separate commission).
- Any storage-level investigation or remediation (prohibited; owned by
  `LATTICEDB-STORAGE-ARCH-INV-01`).

## 4. Environment and identity notes

- Machine-wide .NET installation untouched; all fixtures in isolated worktree
  scratch directories.
- Native binding pinned via `LATTICEDBSHARP_NATIVE_LIBRARY` where used by the
  preceding investigation; this re-entry used the standard restored package
  (hash verified identical to the pinned asset).
- Sealed prior evidence (`0afd0fc`, `60c47df`) read-only throughout.