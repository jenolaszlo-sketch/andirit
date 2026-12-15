# D-RIC03: REPOSITORY IDENTITY AND BASELINE EVIDENCE

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase A / Phase H)

## 1. Repository identity

| Item | Value |
|---|---|
| Canonical checkout | the registered canonical checkout for this repository (location withheld; identity is established by the remote URL below) |
| Remote `origin` | `https://github.com/jenolaszlo-sketch/andirit.git` |
| Default branch | `main` |
| Visibility | **public** |
| Acting identity | repository owner, `admin=true`, `push=true` |

## 2. Baseline established at admission

| Item | Value |
|---|---|
| Predecessor terminal revision (claimed) | `58055e72b583d2c3d7f83895f2abf8dc53c662f1` |
| Local `HEAD` at admission | `58055e72b583d2c3d7f83895f2abf8dc53c662f1` — **match** |
| `origin/main` at admission | `58055e72b583d2c3d7f83895f2abf8dc53c662f1` — **match** |
| Commits landing between the predecessor's seal and this admission | **none** |
| Adopted baseline for this commission | `58055e7` |

## 3. Working-tree and governance state at admission

| Item | Value |
|---|---|
| Tracked modifications | 0 |
| Staged | 0 |
| Untracked owner directories | `fixtures/`, `scratch-cc/`, `scratch-pub/` — present, untouched |
| Worktrees | 4 (12 at the predecessor's admission; 8 retired by a concurrent commission) |
| `core.hooksPath` | `.githooks` — **the integrity hooks are installed in this checkout** |
| `integrity.manifest` | not configured at admission |
| Hosted `repo-integrity.yml` | present, runs on push/PR, **not a required status check** |
| Remote protection | force-push and deletion disabled; six checks required, none of them integrity |

## 4. Hosted workflow state at admission

| Workflow | Last observed |
|---|---|
| `ci.yml` | success on `58055e7` |
| `repo-integrity.yml` | success on `58055e7` |
| `registry-assurance.yml` | success on `58055e7` |

## 5. Ownership state at admission

| Item | Value |
|---|---|
| Mutation ownership claim | **FREE** — no commission held ownership |
| Ownership mechanism | **did not exist** at admission; created by this commission |

## 6. Workstation resources observed

| Resource | Observed |
|---|---|
| Physical RAM | 15.5 GiB total, ~2.7 GiB free |
| `C:` | ~29 GiB free |
| `D:` | ~118 GiB free |

This commission performs no large build, mutation campaign, restore or container
build, so the workstation toolkit's heavy-work admission is not triggered. All
execution is git- and script-level, and the ownership qualification was run on
synthetic fixtures in temporary directories rather than on the canonical
checkout.