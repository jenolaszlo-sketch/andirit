# HOSTED-PROVENANCE-RECONCILIATION — INV-03

Reconciliation of the reported hosted identities using actual Git objects,
hosted-run metadata (`gh`, authenticated as `jenolaszlo-sketch`), workflow
definitions and repository content. Raw captures:
`machine-readable/hosted-provenance.json` (run metadata embedded),
`machine-readable/git-identities.json`.

## 1. Abbreviated identities resolved

| Abbrev. | Full identity | Kind | Tree |
|---|---|---|---|
| `73d2a835` | `73d2a8356afd54c95efe5b7e27a9f1eb87028d62` | tree | — |
| `bea32ec` | `bea32ec354b698cc47fdac2cb21832001c7d8d1b` | commit (earlier seal) | `73d2a835…` |
| `476beeec` | `476beeec121649fd6709c896c97464bf536ca3cf` | commit (synthetic merge: `bea32ec` into `99b04c0e`) | `73d2a835…` |
| `722b7315` | `722b7315ebf4a2004cdebf42b504612cd8ae9ad6` | commit (synthetic merge: `f8c8a289` into `99b04c0e`) | `7dde068…` |
| `f8d03fa` | `f8d03fa1c5a531e58c7552c27d6ede7a6cdd163f` | commit (final commissioned seal) | `85886a8…` |
| `85886a8` | `85886a840b8cac9fcbe2c19123df4067c9acdb96` | tree | — |
| `99b04c0e` | `99b04c0ebb5dfa43065581bb6489fe2468d9a5aa` | commit (merge base; on `main` and the remediation branches) | `3c0288c5…` |

All three principal commits exist on the remote with the same trees as the
local objects (verified through `gh api .../commits/<sha>`).

## 2. What the hosted jobs actually executed (run metadata)

| Run | head SHA | Tree | Event | Conclusion | Jobs |
|---|---|---|---|---|---|
| `46143882731` (candidate run) | `f8c8a289d3f8a828e87a9833e32dfa13d8044708` | `7dde06806d37f2b57f4464ee7adc7ffac14659ce` | pull_request | success | test windows-latest / ubuntu-latest / macos-latest |
| `46145138043` (seal run) | `bea32ec354b698cc47fdac2cb21832001c7d8d1b` | `73d2a8356afd54c95efe5b7e27a9f1eb87028d62` | pull_request | success | pack + test windows-latest / ubuntu-latest / macos-latest (all success) |

Chronology (committer dates, UTC): candidate `f8c8a289` 12:14:08 → earlier seal
`bea32ec` 12:31:20 → **seal run starts 12:32:06 on `bea32ec`** → evidence
binding `1ff56f4` 12:45:15 → final commissioned seal `f8d03fa` 12:45:28. The
final seal was therefore created **after** the hosted seal run finished; the
hosted run never saw the commissioned seal tree.

**Finding (confirmed with authoritative metadata):** the hosted seal run
executed the tree of `bea32ec` (`73d2a835`), not the commissioned final seal
tree `85886a8`. The qualification's recorded exception is accurate. (Minor
wording correction: the run's head was `bea32ec` itself, not the synthetic
merge `476beeec`; the two share a tree, so the executed tree is unchanged.)

## 3. Complete diff between the executed seal tree and the commissioned seal tree

`git diff --name-status 73d2a835… 85886a8…` — 7 files, all under
`docs/reviews/`:

```
M docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-REMED-01-R2-evidence/cross-host.md
M docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-REMED-01-R2-evidence/evidence/hosted-provenance.json
A docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-REMED-01-R2-evidence/evidence/seal-run-windows-subject.json
M docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-REMED-01-R2-evidence/findings-gates.md
M docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-REMED-01-R2-evidence/identities.json
M docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-REMED-01-R2-evidence/manifest.json
M docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-REMED-01-R2.md
```

## 4. Do the documentation changes affect execution-relevant inputs?

**No.** Independently established:

1. **Tree diff restricted to execution-relevant paths is empty**: no differences
   in `src`, `tests`, `.github`, `Directory.Build.props`, `Directory.Packages.props`,
   `*.sln*`, `README.md`, or the test-input subtree
   `docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-REMED-01-R2-evidence/expected`
   (`machine-readable/git-identities.json: execution_input_diff` = `[]`).
2. **Workflows** (`.github/workflows/ci.yml`, `publish.yml`, `benchmarks.yml`)
   contain no `docs` references or paths filters; CI runs `restore`, `format`
   (C# only), four test+coverage projects, and `.github/scripts/verify-s63-results.ps1`.
3. **CI's own binding guard is explicitly scoped to non-docs**:
   `verify-s63-results.ps1 -Capture` requires `git diff --quiet HEAD -- src tests .github`
   clean — the repository's own automation contract treats `docs/**` as
   non-execution-relevant.
4. **Test inputs**: the only tests reading `docs/reviews/...-REMED-01-R2-evidence`
   read `expected/…` ledger files (`S64D3C4SuccessorTests`) — untouched by the
   diff. Other tests read `docs/planning/**` and the `ENTRY-01-R1` corpus —
   also untouched.
5. **Versioning**: `Directory.Build.props` sets a constant `Version`; no doc
   influence. **Source generation**: none in the repository (no generator/
   analyzer project references). **Package contents**: `Pack` items are
   `README.md` and the TreeSitter native runtimes only — no docs.

## 5. Sufficiency

- **Candidate run**: executed the exact candidate commit/tree — exact-object
  hosted evidence for the production candidate itself.
- **Seal run**: executed a tree that differs from the commissioned seal tree by
  documentation only, with every execution-relevant input identical. On that
  basis, **execution-relevant equivalence is independently established**: the
  hosted seal-run results (pack + three-platform tests, all success) apply to the
  commissioned tree. Exact-object hosted execution of `f8d03fa`/`85886a8` never
  occurred, and the two are not conflated here: the equivalence claim rests on
  the exhaustive content diff and the input-independence analysis above, not on
  a hosted run of the commissioned object.
- The changed files are themselves *evidence artifacts* (hosted-provenance.json,
  identities.json, manifest.json, cross-host.md, findings-gates.md, the R2
  report): the hosted run's captured provenance describes the earlier seal,
  which is exactly the qualification exception recorded (and confirmed) in
  qualification Q-1. No workflow, build, or test outcome is falsified.

## 6. INV-03 adjudication

**SUPPORTED WITH QUALIFICATIONS** — qualification **Q-PROV-1**: the hosted seal
run executed tree `73d2a835` (`bea32ec`), not the commissioned tree `85886a8`
(`f8d03fa`); execution-relevant equivalence is independently established from
tree content and input-independence analysis, but exact-object hosted execution
of the commissioned seal was never performed. A hosted rerun of
`f8d03fa` would upgrade this to exact-object evidence; it is **not required** to
support execution-relevant equivalence, and it is not recommended as a
prerequisite for R2 closure (owner decision).