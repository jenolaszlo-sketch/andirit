# D3-04-STAGED-INVISIBILITY — WP-05

## 1. Method

A discriminating control, not a count-equal one. The campaign:

1. Publishes a **complete baseline** run (C1 corpus) into a fresh store.
2. Opens the store again, starts a **second run (Running)**, extracts the
   *source-changed* variant content through the production sink
   (`ExtractAsync` + `CodeGraphIngestionSink.CompleteAsync`) — so the staged
   batches exist in the store — and observes the published state through the
   public paths (`GetPublishedUnitsAsync`, `GetLatestPublicationAsync`) **before
   `CompleteIndexRunAsync`**.
3. Completes the run and observes again.
4. Compares both observations against the baseline and source-changed censuses by
   exact node/edge identity.

The source-changed variant keeps all node IDs stable but replaces six
`declares` edges, so the **edge ID set** discriminates staged from published
state (a node-count-only control could not).

## 2. Results (machine-readable: `machine-readable/d3-04-visibility.json`)

| Observation | Publication binding | Node set | Edge set |
|---|---|---|---|
| While staged (run Running, batches extracted) | base run `run:d3-visibility-base` | == baseline census (124/124) | == baseline census (363/363, **identical IDs**) |
| After completion | staged run `run:d3-visibility` | == source-changed census | == source-changed census (363/363, **identical IDs**) |

- Staged content is **not** visible through the published unit graph or the
  publication binding before the run completes.
- After completion the successor state is exactly the independently expected
  source-changed census.
- Occurrence availability before/after: the same publication-gated semantics
  (verified in the re-entry campaign for C4: `Available` with exact ledger
  equality only after completion).

## 3. Boundaries

- This is **application-level publication semantics** under ordinary supported
  storage conditions (ordinary opens, clean lifecycle). It does not claim
  native-transaction visibility under concurrency, crash consistency, or
  uncheckpointed-WAL inspection — those remain F-S64W-01 territory and are not
  claimed here.
- A separate confirmed observation recorded during the campaign (not a defect):
  when a publication's contributing **unit set shrinks without a declared
  deletion**, `LatticeCodeGraphStore.PersistOccurrences` →
  `CodeOccurrenceCoverage.Merge` refuses with
  `"Coverage records from different verified compilation universes cannot be
  merged"` (fail-safe: the write is refused, the command log is not advanced, the
  previous publication remains intact). The production host prevents this by
  staging obsolete-unit deletions (`CodeIndexingLifecycle`); the campaign's
  deletion lane mirrors that wiring (`harness/` `PublishAsync`). Recorded as
  behavioral evidence for D3-06.