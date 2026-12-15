# D-RI19: OWNER-CONTROLLED INCIDENT REMEDIATION OPTIONS

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01
**Nature of this document:** a decision register. **None of these options was
executed.** Each requires explicit owner authorization.

---

## The exposure being decided about

| Fact | Status |
|---|---|
| 2,315 owner files were published to a **public** repository | **confirmed** |
| They remain retrievable by an **unauthenticated** HTTP request | **confirmed** (HTTP 200 from two public endpoints) |
| They are removed from the current tree | **yes** |
| They remain reachable from `origin/main` history | **yes** |
| External retention (forks, caches, CI logs, downloads) | **unknown** |
| Live credential material among them | **none detected** by this commission's scan |

Removing the files from the tree did **not** remove them from history. Nothing
below changes that except the options themselves.

---

## Option A — Accept and monitor (no action)

| Aspect | Assessment |
|---|---|
| Residual exposure | all 2,315 files remain publicly readable indefinitely |
| Cost | none |
| Risk | proprietary source (1,534 files) and local environment scripts (54) remain public |
| Reversible? | yes — any later option remains available |

**Reasonable if** the owner considers the contents acceptable to be public.

## Option B — History rewrite + force-push

| Aspect | Assessment |
|---|---|
| Effect on current history | removes the defective commit from `main` |
| Effect on external copies | **unknown and probably incomplete** — forks, caches and prior downloads are not recalled |
| Requires | owner authorization; repository settings permit it today only because force-push is **disabled** on `main` — enabling it is itself an owner decision |
| Additional effect | the forward-correction commit `5d0c767` and everything after it would be rewritten; every collaborator would need to re-clone |
| Cost | high — and it rewrites the record of a disclosed incident |

**Note:** the protective value is partly illusory if external copies exist, and
it destroys the audit trail of an incident that has already been disclosed.
Not recommended without evidence that external retention is nil.

## Option C — Rotate anything that appeared in the exposed files

| Aspect | Assessment |
|---|---|
| Trigger | the scan found **no** credential material |
| Cost | low, precautionary |
| Value | covers the scan's blind spots (unusual formats, split values, base64, binaries ≥ 2 MiB) |
| Requires | owner decision on **what** to rotate |

**Recommended as a precaution** for anything that has ever appeared in
`scratch-cc/` or `fixtures/`, because a clean scan is evidence about the scan,
not a guarantee about the population.

## Option D — Reduce repository visibility

| Aspect | Assessment |
|---|---|
| Effect | stops *new* unauthenticated retrieval |
| Effect on existing copies | none — already-served content is not recalled |
| Requires | owner authorization |

## Option E — Replace the published packages / artefacts

Not applicable to this incident: the two NuGet artefacts found were never
published to git, and were already public through the owner's own registry
pipeline.

---

## Explicitly not done by this commission

No history rewrite. No force-push. No credential revocation or rotation. No
visibility change. No branch-protection change. No external notification. No
removal of owner files or worktrees. No deletion of the `correction` branch.

## Recommendation

**C first, then A.** Rotate precautionarily whatever could plausibly have been in
the exposed scripts and configuration; then accept the historical exposure
rather than rewriting the record, unless the owner has evidence that external
retention is nil and the content is unacceptable to be public.

The preventative controls in this commission prevent recurrence regardless of
which option is chosen — and that is the part that is now actually fixed.