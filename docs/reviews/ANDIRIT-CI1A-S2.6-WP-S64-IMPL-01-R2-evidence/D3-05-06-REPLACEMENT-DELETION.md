# D3-05-06-REPLACEMENT-DELETION — WP-04

## 1. Method

One durable store, four successive publications (a single lifecycle sequence),
each independently compared to the frozen ledgers:

1. **Baseline** — C1 corpus (`run:d3-lc-1`).
2. **Replacement** — the frozen source-changed variant (`App/Sites.cs`), with
   the change descriptor `Changed{previousHash=baseline, currentHash=variant}`
   (`run:d3-lc-2`).
3. **Deletion** — Solo project removed **and** `App/Sites.cs` restored, with
   change descriptors `Deleted{Solo/Solo.csproj, Solo/Declarations.cs}` and
   `Changed{Sites.cs variant→baseline}`, plus the production host's
   obsolete-unit deletion staging (`run:d3-lc-3`).
4. **Repeated equivalent operation** — identical sources, no changes
   (`run:d3-lc-4`).

After each publication the full logical census was dumped and compared to the
frozen ledger; after the sequence, the physical mirror census was taken with the
store closed (no re-publication).

## 2. Results (machine-readable: `machine-readable/lifecycle-*.json`, `ledger-comparisons.json`)

| Step | Comparison | Result |
|---|---|---|
| 1 baseline vs `c1-graph.json` | all 118/118 + 350/350 present; 0 blocking conflicts; extras = External loose unit only (6N/13E, F-S64I-02) | ✅ ledger-exact subset |
| 2 replacement vs `c1-source-changed-graph.json` | all 118/118 + 350/350 present; 0 blocking conflicts (six `declares` edges replaced, all node IDs stable — as the frozen delta expects); same attributed extras | ✅ ledger-exact subset |
| 3 deletion vs `c1-no-solo-graph.json` | all 107/107 + 330/330 present; 0 blocking conflicts; census = 113 nodes / 343 edges = **exactly −11 nodes / −20 edges** from step 2, matching the documented Solo-removal delta; Solo's graph and occurrence rows removed | ✅ ledger-exact subset |
| 4 repeated equivalent operation | node/edge ID sets identical to step 3 (identity stable; no duplicate rows) | ✅ |
| Physical mirror after the sequence | 113 nodes / 343 edges = logical; manifest 113/343; no duplicates, orphans, manifest-missing rows, or invalid endpoints | ✅ |

## 3. Scenario coverage vs the D3-05/06 targets

| Target | Covered | Evidence |
|---|---|---|
| Existing record replacement | ✅ (App unit replaced by the variant) | step 2 |
| Occurrence replacement | ✅ (publication-level; occurrence authority re-published with the replacement; authority-bound query re-verified in re-entry C4 lane) | step 2; re-entry `c4-occurrences.json` |
| Contributor removal | ✅ (Solo's occurrence/graph contribution removed) | step 3 |
| Contributor preservation where shared | ✅ (C3's shared `Linked.cs` contexts; unchanged records preserved — zero blocking conflicts on all unaffected records) | `c3` lanes, WP-02 |
| Relationship replacement | ✅ (six `declares` edges replaced; `depends-on` set unchanged for replacement) | step 2 |
| Relationship deletion | ✅ (App→Core `depends-on`, and Core-resolved calls/references removed in the reference-missing lane) | WP-02 `c1-reference-missing` |
| Stale physical record removal | ✅ (post-deletion physical census = logical; no stale rows) | §2 physical |
| Stale manifest membership removal | ✅ (manifest entries 124→113 following deletion) | §2 physical |
| Preservation of unaffected records | ✅ (zero blocking conflicts across all unaffected ledger records) | all steps |
| Repeated equivalent operations | ✅ (step 4 stable) | step 4 |
| Logical identity stability | ✅ (node IDs stable across replacement; census identical after repeat) | steps 2, 4 |

## 4. Recorded behavioral evidence (not a defect)

As noted in `D3-04-STAGED-INVISIBILITY.md` §3: a unit-set shrink **without** a
declared deletion triggers the cross-universe coverage-merge refusal
(fail-safe). With the production host's deletion staging wired (as the campaign
does), the deletion completes cleanly. This is recorded as behavioral evidence,
not worked around.

## 5. Exclusions

- Known-failure (D3-07) retry/quarantine sequences: implemented-able in scope but
  their **qualification** under adverse storage conditions is F-S64W-01-deferred;
  the accepted S6.2 fault-injection behavior is not re-adjudicated here.
- H1 historical copies (D3-08/R1-04): storage-blocked.