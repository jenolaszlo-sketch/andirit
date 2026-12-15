# D-RI01: COMMISSION ADMISSION AND PREDECESSOR RECONCILIATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01
**Date:** 2026-12-15
**Admitted candidate:** `76ec7b6ac34bd5ea919c0ec71fbfea20a27094be`
**Repository:** `jenolaszlo-sketch/andirit` (public)
**Gate:** sealed terminal owner-review boundary.

---

## 1. Admission

The predecessor commission `ANDIRIT-MUTATION-ADOPTION-01` reported its candidate,
incident and correction. Every material assertion below was independently
reconstructed from repository facts rather than accepted.

The candidate was verified first, before any change:

```
local  main : 76ec7b6ac34bd5ea919c0ec71fbfea20a27094be
remote main : 76ec7b6ac34bd5ea919c0ec71fbfea20a27094be   (git ls-remote)
match       : true
```

## 2. Predecessor assertions and independent findings

| # | Predecessor assertion | Independent finding | Verdict |
|---|---|---|---|
| 1 | Candidate `76ec7b6…` | local == remote, verified by ref query | **CONFIRMED** |
| 2 | Accidental commit of 2,407 pre-existing owner files | see §3 — the **committed** population is 2,315; 2,407 is the **on-disk** population | **RECONCILED — assertion imprecise** |
| 3 | Affected dirs `fixtures/` and `scratch-cc/` | exactly those two, and nothing else | **CONFIRMED** |
| 4 | Forward correction removing them from the current tree | `5d0c767`, parent `3697eb2`; tree verified free of both paths | **CONFIRMED** |
| 5 | Defective commit remains in history | reachable from `main` **and from `origin/main`** (§ D-RI05) | **CONFIRMED, and stronger than reported** |
| 6 | Seven `.gitattributes` files affected | seven at admission; all line-ending-only; agent-created; restored byte-identically | **CONFIRMED** |
| 7 | Twelve pre-existing Git worktrees | **twelve at admission**, and this commission created none — but see the correction in D-RI02 §4: a concurrent commission retired eight of them at 00:37 on 2026-12-15, leaving four | **CONFIRMED AS AT ADMISSION, SUPERSEDED BY A CONCURRENT ACTOR** |
| 8 | No intentional owner-file modifications | 0 of 2,315 published files differs in content; 144 differ in line endings only (§ D-RI03) | **CONFIRMED** |
| 9 | Remote candidate verified by ref query | performed here independently | **CONFIRMED** |
| 10 | CI "queueing, outside my control" | run `49399538281` completed **success** (8m29s) afterwards | **CORRECTED — not an open risk** |
| 11 | Branch is protected, force-push disabled | protection API: `allow_force_pushes: false`, `allow_deletions: false`, `enforce_admins: false`, six required checks | **CONFIRMED** |
| 12 | 92 scratch-cc files were never published | 92 exactly (68 inside git-ignored dirs, 24 individually ignored) | **CONFIRMED, provenance established** |

One additional fact the predecessor did not establish: **the repository is
public** (`visibility: public`, `private: false`). This changes the exposure
classification from "potential" to "confirmed" (D-RI05) and is the single most
consequential finding of this commission.

## 3. The 2,407 / 2,315 discrepancy — resolved

The predecessor's figure counts **files on the workstation**, not files that
were committed:

| Population | Count | Published by `3697eb2`? |
|---|---|---|
| `fixtures/` on disk | 1,536 | yes — all 1,536 |
| `scratch-cc/` on disk | 871 | no — 779 of 871 |
| **Total on disk** | **2,407** | — |
| `scratch-cc/` files git never staged | 92 | no — git-ignored |
| **Total committed to the defective commit** | **2,315** | — |

The 92 unexposed `scratch-cc/` files were never staged because repository ignore
rules matched them (68 inside `bin/`, `obj/` and `tool-feed/` directories; 24
individually ignored). They therefore never left the workstation and are not part
of the exposure population. The predecessor's narrative "2,407 files were
published" overstates the exposure population by 92 files and understates the
precision of what was actually published.

**Consequence for exposure accounting:** every figure in this commission uses
2,315 as the published population, and the two numbers are never conflated.

## 4. Operating constraints accepted

- Existing primary checkout `D:\projects\Andirit`; no worktrees created.
- No `git add -A` / `git add .` / `git commit -a`; explicit file-level staging only.
- No temporary Git indexes (the mechanism that caused the `.gitattributes`
  damage is prohibited by this commission and was **not** used again here).
- No destructive Git commands, no stash, no overwrite or relocation of owner files.
- No history rewrite, no force-push, no branch-protection or visibility change.
- No packages, no tags, no Penghou or portfolio changes.
- Sensitive inventories kept local and outside published evidence.
- Resource admission: this commission performs no large build, mutation campaign,
  restore or container build, so the toolkit's heavy-work admission is not
  triggered. Free RAM on this workstation is 2.7 GiB (below the toolkit's 4 GiB
  heavy-work floor), which independently rules out local heavy builds; all
  execution is script- and git-level.