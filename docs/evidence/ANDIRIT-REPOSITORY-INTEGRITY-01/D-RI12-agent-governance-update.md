# D-RI12: UPDATED AGENT GOVERNANCE

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01 (Phase E7)
**File changed:** `AGENTS.md`, new section 5, "Repository integrity — mandatory
agent rules".

---

## 1. What was added

Ten mandatory rules, ordered so the ones that prevent the incident come first:

1. **No Git worktrees** — do not create one; pre-existing worktrees are protected.
2. **Single active workstream** in the primary checkout.
3. **Owner files are property, never material** — never stage, delete, move,
   rename, normalize, relocate or tidy them. `fixtures/`, `scratch-cc/` and
   `scratch-pub/` are named as protected paths.
4. **Stage explicitly, by path** — never `git add -A`, `git add .`,
   `git commit -a` or any equivalent.
5. **Commit admission is mandatory** before committing, with the explicit
   command; a rejection means stop and re-scope, never bypass.
6. **Post-commit reconciliation is mandatory** — a `git commit` exit code is not
   evidence of commit contents.
7. **Outgoing-range verification is mandatory** before publishing, examining the
   whole range rather than the final commit.
8. **Verify publication after the fact** — a push exit code is not publication
   evidence.
9. **No unauthorized history rewriting** — no force-push, no `reset --hard` as an
   escape, no temporary Git index to bypass safeguards. Correct forward and
   disclose.
10. **Escalate incidents** — stop, preserve the working tree exactly as it is,
    record the facts, report before repairing. History rewriting, credential
    rotation, visibility and protection changes are owner decisions.

## 2. What was deliberately not changed

The workstation-level instruction files remain authoritative; `AGENTS.md` opens
by saying so and nothing in section 5 overrides or duplicates them. The existing
sections on Andirit's graph disciplines, known limitations and the MCP server
regression witnesses are untouched.

## 3. Two corrections made after writing it

- **The worktree count was removed.** The first version said "the twelve
  pre-existing worktrees are protected". A concurrent commission retired eight of
  them within hours, and a hard-coded number in a rule is wrong the moment the
  repository changes. The rule now protects pre-existing worktrees without naming
  a count.
- **Rule 3 gained `scratch-pub/`.** That directory appeared during this
  commission with 385 owner files and was admitted by the default policy until it
  was added to the deny-list; the rule reflects the corrected policy.

## 4. Limits of governance documents

These are instructions. They govern intent, not enforcement, and this commission
demonstrated the difference: `admit-commit.sh` **rejected** a proposed tree
because the manifest omitted the modify side of several paths, and the operator
committed anyway (D-RI22 §13). The rule was written and the control was right;
the discipline failed. That is why the executable controls and the hosted
workflow exist, and why the rules say a rejection means stop.