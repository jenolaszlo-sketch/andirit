# D-RIC14: IMPLEMENTATION AND CHANGE REGISTER

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase D)

## 1. Files created or modified

| Path | Change |
|---|---|
| `tools/repo-integrity/claim-ownership.sh` | **new** — exclusive mutation ownership: claim, heartbeat, release, recover, requires, status |
| `tools/repo-integrity/admit-commit.sh` | **modified** — ownership gate in the `admit` path |
| `tools/repo-integrity/git-integrity-lib.sh` | **modified** — CR-tolerant manifest parsing, staged-content sanitization, batched classification |
| `tools/repo-integrity/admit-staged.sh` | **modified** — content sanitization, one-process payload sizing, snapshot file |
| `tools/repo-integrity/admission-manifest.txt` | **modified** — this commission's declared scope (local only) |
| `tests/repo-integrity/run-witnesses.sh` | **modified** — witnesses CI-01..CI-17 added; 28 predecessor witnesses preserved unchanged |
| `.githooks/pre-commit`, `pre-push` | unchanged in this commission; **installed** by the predecessor and firing |
| `.github/workflows/repo-integrity.yml` | unchanged |
| `docs/evidence/ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01/*` | **new** — this commission's 28 deliverables |
| `AGENTS.md` | unchanged in this commission |

## 2. Defects found during this commission's implementation, and fixed

Every one of these was found by execution, not by reading.

| # | Defect | Found by | Fix |
|---|---|---|---|
| 1 | A fresh claim was declared **stale** because the owning process had exited; the PID check overrode the heartbeat | CI-01 | the heartbeat TTL is decisive; liveness is corroborating only |
| 2 | `claim` compared staleness against the **caller's** TTL instead of the claim's own, so a `--ttl 1` claim looked fresh to a default-TTL takeover | CI-06 | staleness uses the claim's own TTL |
| 3 | Two of ten racers acquired on Linux because contenders read the claim file **mid-rewrite** and saw an impossible mixture of fields | CI-02 (Linux only) | immutable claim file + owner-written heartbeat + single-snapshot reads |
| 4 | `local` used outside a function, and `release`/`heartbeat`/`recover` read fields **without loading the snapshot**, so release failed on a valid claim | CI-01 | both fixed |
| 5 | The cross-shell witness translated the wrong path and the ownership control **silently operated on the real repository** while a synthetic fixture was under test | CI-03 | `--repo` is now mandatory when outside a repo; there is no silent fallback |
| 6 | `grep -c ... \|\| echo 0` produced a two-line value that broke integer comparison | CI-17 | `\|\| true` |
| 7 | The race wrote to fixed `/tmp` filenames shared across runs, producing phantom winners | CI-02 | per-fixture output directory |
| 8 | A manifest written with **CRLF** line endings silently disabled the rule on that line | the independent review | trailing carriage returns stripped from every value; RI-26 pins it |
| 9 | The default policy protected only `fixtures/` and `scratch-cc/`, so `scratch-pub/` (385 owner files) was admitted | the independent review | added; RI-27 pins it |
| 10 | The hooks **failed open** when `tools/repo-integrity` was absent | the independent review | fail closed; CI-28 pins it |

Defect 5 is the one that would have been worst in production: a governance
control quietly acting on the wrong repository.

## 3. Controls that rejected this commission's own work, and were obeyed

| Rejection | Response |
|---|---|
| `admit-commit.sh admit` refused the evidence tree because `docs/reviews/*` was not in the declared scope | the scope was extended explicitly and the tree re-admitted. The control was not overridden. |
| `admit-commit.sh reconcile` rejected a commit whose entry count did not match the receipt | the unpublished commit was soft-reset, admitted, re-committed and reconciled. No published history was rewritten. |
| The staged-content sanitizer refused a report containing an absolute workstation path | the path was redacted. |
| CI-03/CI-04 refused until the cross-shell path translation was correct | the translation was fixed rather than the assertion weakened. |

## 4. State at the end of the authorised execution scope

Commission ownership was **claimed, exercised and released**; the real repository
was left with no outstanding claim. No push, merge, tag or package was produced.
The candidate is held locally pending owner authorisation (D-RIC25).