# IMPLEMENTATION-HANDOFF — D3 campaign slice (first Andirit implementation since R2)

## 1. Implementation identities

| Item | Identity / value |
|---|---|
| Baseline (successor of the R2 candidate) | `f8c8a289d3f8a828e87a9833e32dfa13d8044708` / tree `7dde06806d37f2b57f4464ee7adc7ffac14659ce` |
| Investigation worktree | `D:\opencode\s64-delta-inv\occ-id-delta-inv-01` (detached at the baseline; HEAD is the sealed DELTA-INV-01 evidence) |
| Production files changed | **None** (change inventory: zero; tree diff candidate → this package = evidence directory only) |
| Dependencies changed | None (`LatticeDbSharp 0.2.0` retained) |
| Harness (new evidence tooling) | `campaign/D3CampaignHarness.csproj` + `campaign/Program.cs` (this package); assembly named `Andirit.CSharp.Tests` to use the production `InternalsVisibleTo` (no production change) |
| Harness commands | `census <corpus-root> <db> <census.json>` · `reopen <db> <census.json>` · `occurrences <db> <corpus-root> <target> <out.json>` · `inspect-units <db> <out.json>` · `compare <ledger> <census> <report>` · `types <db>` |

## 2. Change inventory

| Path | Change |
|---|---|
| `src/**` (production) | none |
| `tests/**` (production) | none |
| `.github/**`, `Directory.Build.props`, packages | none |
| `docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-REENTRY-02-evidence/**` | new (this package; sealed by its own manifest) |

## 3. Implementation description (narrow slice)

The harness drives the **production** pipeline only:

1. Loads a frozen corpus (C2 `docs/reviews/CI1A-S2.5-WP-S25-4-QUAL-01-evidence/fixture`; C4 `docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1-evidence/corpus/c4-contributors`) as ordinal-ordered `CodeGraphSource` records (relative paths, byte-exact).
2. Runs the production analysis (`CSharpCodeGraphPlugin.PrepareAnalysisAsync`) and requires `Universe.IsComplete`; records the per-project `compctx3` descriptor digests.
3. Publishes through a fresh `LatticeCodeGraphStore` with the production ingestion pattern (`UpsertRepository` → `StoreIndexRun` → `CreateSessionAsync`/`ExtractAsync` → `CodeGraphIngestionSink.CompleteAsync` → `CompleteIndexRunAsync`).
4. Dumps the exact census from the materialized facts (internal `GetMaterializedFacts` via `ITuple` element access — reflection only, no production change) and the occurrence lane via the authority-bound production query.
5. Reopens the store **in a fresh process** and re-dumps; compares both censuses to the frozen ledgers by exact identity with per-record evidence comparison.

Comparator conventions (documented in the harness): ledger coarse `Category` groups symbol kinds; canonical key = property on symbols, relative qualified path on file/project nodes; quality labels are reported as adjudication deltas (non-blocking) because identity, endpoints and location are the contract-bearing fields.

## 4. Test source and execution

- Test source: this package's `campaign/Program.cs` (evidence harness — **not** a production test project; nothing was added to `tests/**`).
- Execution evidence: `machine-readable/` (censuses, reopen censuses, comparison reports, occurrence dumps, unit inspection) and `logs/` (raw run outputs).
- Targeted regression (production suites, affected contracts only): 21 tests passed
  (`OccurrenceIdentityTransitionTests`, `FrameworkReferenceResolutionTests`,
  `IncompatibleGenerationStore_IsRefusedWithoutPersistentMutation`) and 4 S6.4
  C4 successor tests passed (`S64D3C4SuccessorTests`), all on the exact
  candidate, win-x64.

## 5. Verification results (implementation verification, not qualification)

| Check | C2 (continuity corpus) | C4 (contributors corpus) |
|---|---|---|
| Node ID set equality vs frozen ledger | **PASS** (37/37) | **PASS** (42/42) |
| Edge ID set equality vs frozen ledger | **PASS** (97/97) | **PASS** (107/107) |
| Counts + by-kind | PASS | PASS |
| Per-node fields (category/canonical/kind/name/qualified name) | PASS | PASS |
| Per-edge fields (kind/source/target/location) | PASS | PASS |
| Occurrence lane | Available (target-specific; C2's own target lane reserved for its ledger) | **Available, 51/51 ledger IDs, 50/1 contributors** |
| Fresh-process reopen census identical | **PASS** | **PASS** |
| Analysis refusals | none | none |
| Quality-label deltas (flagged) | 1 (`depends-on` project→project: ledger `structural` vs production `resolved`) | 2 (same kind) |

**Recorded delta (not a defect; root cause identified).** The project→project
`depends-on` edge omits an explicit evidence quality in
`CSharpCodeGraphPlugin.GraphBuilder.AddEdge` and therefore takes the binding
default `EvidenceQuality.Resolved`; the frozen oracle ledger labels it
`structural`. ID, endpoints and location match exactly. Adjudication is a
qualification-commission item.

## 6. Known limitations of this slice

- C2's occurrence lane was not exercised against a frozen C2 occurrence ledger
  (the C2 target differs from the successor C4 ledger; the C4 lane is the
  contract-bearing demonstration).
- The graph censuses are produced from the materialized projection; a raw
  physical mirror census (D3-03) is not included.
- Windows x64 exact-candidate execution only; hosted Linux execution and the
  independent qualification commission remain outstanding.
- The repository scope `review:s64:d3-c4` is required for descriptor/target
  comparability (the descriptor identities embed the repository id); this is a
  harness convention, recorded here.

## 7. Independent qualification requirements (explicitly not self-qualified)

- A separate commission must re-derive the expected ledgers independently,
  replay the campaign harness outputs, and adjudicate the recorded
  quality-label delta.
- Any storage-recovery-affecting lane (D3-07 adverse conditions, D3-08 H1,
  historical stores) may be qualified only within the storage-supported
  operating scope until F-S64W-01 closes.