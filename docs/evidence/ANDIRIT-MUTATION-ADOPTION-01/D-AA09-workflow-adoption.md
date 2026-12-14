# D-AA09 / D-AA10: External reusable workflow adoption and revision reconciliation

**Date:** 2026-12-14

---

## 1. Which workflow is consumed

| Item | Value |
|---|---|
| Repository | `jenolaszlo-sketch/penghou` (public) |
| Workflow file | `.github/workflows/mutation-qualification-reusable.yml` |
| Trigger | `workflow_call` |
| Immutable reference | **commit SHA `884b5ec1869970ce4a0941a4b9be3962f1b697e9`** |
| Workflow content at that SHA | byte-identical to canonical main `1e5d60b…` (verified by comparing `git show <sha>:<path>` for both) |
| Contains the RL-02 correction | **yes** — explicit `engine-arguments`, the single "Classify the execution outcome" authority, all eight canonical outcomes, and the manifest it writes |

## 2. Relationship to the published release

The workflow revision `884b5ec…` is:

- the **exact source commit embedded in the published nuspec's
  `<repository commit="…">`** — i.e. the source that produced
  `0.1.0-preview.6`;
- an **ancestor** of canonical main `1e5d60b…` (verified with
  `merge-base --is-ancestor`);
- reachable as the release tag `0.1.0-preview.6`.

So the workflow revision and the package version refer to the **same source
commit**. That is the property that makes the pair coherent: the tool and the
workflow that invokes it were produced from one audited revision.

## 3. Why this revision is appropriate

It is the release commit, not a floating branch. Pinning to `main` would let a
future Penghou change silently alter Andirit's qualification contract — the
charter explicitly forbids mutable branch references as the final qualified
dependency. The release tag is immutable in practice but a tag is still a
movable ref; a full commit SHA is not.

## 4. Effective interface

Inputs Andirit supplies: `engine`, `runner`, `tool-version`, `fixture-path`,
`engine-arguments`, `report-glob`, `campaign`, `project`, and the optional
policy gates (`min-dkr`, `min-strict-effectiveness`, `max-unresolved`) and
`population-path` (cargo-mutants only).

Defaults matter: `tool-source` defaults to `feed`, which is what a downstream
repository must use. `source` is explicitly documented in the workflow as
Penghou-internal.

## 5. Permissions and artifact contract

| Aspect | Contract |
|---|---|
| Andirit job permissions | `contents: read` only |
| Publication permissions | **none** granted to any mutation-testing workflow |
| Credentials | none; the tool is installed from nuget.org |
| Evidence artifact | `mutation-evidence-<campaign>-<engine>-<runner>`, retention 30 days, uploaded `if: always()` so a failed qualification still preserves its evidence |
| Workflow outputs | `qualification` (`qualified` / `failed`), `summary` |

## 6. Release-contract defects found

| ID | Defect | Severity | Disposition |
|---|---|---|---|
| RC-01 | The workflow's artifact-upload `path:` block lists `mutation-evidence/**` twice (a duplicated line) | cosmetic | recorded; harmless — the duplicate glob matches nothing extra. To be raised with Penghou under Phase K rather than silently worked around |
| RC-02 | No component-tier threshold policy exists upstream (DISC-02) | material for threshold policy | Andirit supplies its own tier policy (D-AA07 §3); no Penghou change requested |

Neither defect blocks adoption. No Penghou modification was made during this
commission (Phase K: the external-consumer evidence below proves both defects
reproduce with the published package, so if either is judged material it becomes
a narrowly scoped servicing proposal, not an unannounced edit).