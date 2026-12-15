# D-RI08: ROOT-CAUSE ANALYSIS

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01

---

## 1. The failure chain

```
1.  A commission changed ONE file under tests/.
2.  Staging used `git add -A` - the "stage everything untracked" mechanism.
3.  `fixtures/` (1,536 files) and `scratch-cc/` (779 of 871 files) were
    untracked and only partially covered by ignore rules, so all 2,315 were
    staged silently in one operation.
4.  No control compared the proposed tree against an authorized scope, so the
    commit contained 2,316 files against a repository whose ordinary commits are
    single-digit.
5.  No control inspected the outgoing range, so the push published it.
6.  The repository is PUBLIC and force-push is disabled, so removal from the
    tree could not remove it from history.
7.  The error was noticed only after the push, by the agent, not by a control.
```

Every step was possible; none was detected.

## 2. Contributing causes, classified

### Operator error (the agent)

| # | Cause | Evidence |
|---|---|---|
| A1 | Indiscriminate staging (`git add -A`) | the staging command itself |
| A2 | No pre-staging inventory of untracked files | 2,407 untracked files existed and none were enumerated before staging |
| A3 | No inspection of the proposed commit tree | the commit was created from the same command |
| A4 | No inspection of the outgoing range before publishing | the push followed immediately |
| A5 | No incident escalation before attempting repair | repair was attempted in-flight |

### Process deficiency

| # | Cause | Evidence |
|---|---|---|
| P1 | No commission change-scope document existed to check against | nothing to compare the tree to |
| P2 | No distinction between owner assets and commission deliverables | owner scratch directories were treated as "repository content" |
| P3 | No abnormal-population signal | a 2,316-file commit passed unremarked |
| P4 | No reconciliation that the *actual* commit matched intent | success was inferred from the exit code |
| P5 | Repair used a mechanism (temporary Git index) that damaged tracked files | seven `.gitattributes` files gained CRLF (D-RI07) |

### Missing technical controls

| # | Cause | Consequence |
|---|---|---|
| T1 | No staged-file admission control | step 3 was undetectable |
| T2 | No commit admission control | step 4 was undetectable |
| T3 | No outgoing-range admission control | step 5 was undetectable |
| T4 | No hosted CI admission job | nothing re-checked the pushed range |
| T5 | `core.autocrlf=true` with no line-ending admission | silent working-tree rewriting |
| T6 | `core.hooksPath` pointed outside the repository | repo-local hooks could not be installed at all |

## 3. Preventable vs only-detectable

| Failure | Preventable by a control? | Detectable after the fact? |
|---|---|---|
| A1 indiscriminate staging | **yes** — protected paths and population ceilings reject it | yes |
| A2 no untracked inventory | yes — admission forces the population to be enumerated | yes |
| A3 no tree inspection | **yes** — commit admission inspects the index | yes |
| A4 no outgoing inspection | **yes** — range admission | yes |
| A5 no escalation | partially — instructions require it; only partially enforceable | n/a |
| P1..P4 process gaps | yes — the admission manifest and reconciliation | yes |
| P5 temporary index | **yes** — prohibited by the commission and by AGENTS.md | yes |
| T1..T4 missing controls | yes — now implemented | n/a |
| T5 autocrlf | **no** — inherited workstation setting; detectable and classifiable only | yes — classified as line-ending-only |
| T6 hooksPath | yes — documented install procedure + hosted fallback | yes |

The honest summary: everything except the inherited `core.autocrlf` setting was
**preventable**, and it is now prevented. `core.autocrlf=true` cannot be removed
without a workstation-level decision, so the controls *detect and classify*
line-ending-only changes instead of pretending they cannot happen.

## 4. Why the correction itself was imperfect

The repair was made with a temporary Git index to avoid touching the owner's
working tree. That mechanism rewrote the working tree from the index under
`core.autocrlf=true`, damaging seven tracked `.gitattributes` files. The
instruction "do not rewrite history" was honoured; the instruction "do not
damage tracked files" was not, because no control covered the *repair* either.
D-RI07 restored all seven files byte-identically, and this commission prohibits
temporary-index usage outright.