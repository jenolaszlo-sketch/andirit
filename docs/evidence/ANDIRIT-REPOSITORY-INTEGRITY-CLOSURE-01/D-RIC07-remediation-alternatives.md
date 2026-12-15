# D-RIC07: REMEDIATION ALTERNATIVES AND RESIDUAL RISK ASSESSMENT

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase A)

Nothing in this document was executed. All four options require explicit owner
authorisation.

## 1. The verified basis for the decision

| Fact | Source |
|---|---|
| 2,315 files exposed in exactly one revision, none duplicated | D-RIC04 |
| **~1,049 tracked files currently disclose the owner's Windows user-profile path; 983 disclose a secondary-checkout path** | D-RIC04 §3 |
| No credential-shaped material anywhere in the public history | D-RIC04 §4 |
| The repository is public and unauthenticated retrieval succeeds | D-RIC02 |
| External retention is **unknown** | D-RIC05 §4 |

## 2. Options

### Option A — Accept without history rewriting

| | |
|---|---|
| Residual exposure | all 2,315 incident files **plus ~2,200 tracked evidence files** remain publicly readable |
| Cost | none |
| Limitation | none of the topology exposure is removed |
| Reversible | yes — all other options remain available |

### Option B — Precautionary credential rotation

| | |
|---|---|
| Trigger | the scan found **no** live credential material |
| Cost | low |
| Value | covers the scan's blind spots: unusual formats, split values, base64, binaries ≥ 2 MiB, and anything in files this commission never read |
| Requires | owner decision on **what** to rotate |

### Option C — Targeted remediation

Remove or redact the specific tracked files that disclose private topology
(`docs/reviews/**` environment and change-diff artefacts, `docs/agent-guidance.md`,
`.githooks/integrity-hooks.conf`) in a new commit. This is the only option that
addresses the **larger** exposure rather than the noticed one, and it does not
require history rewriting.

| | |
|---|---|
| Residual exposure | the historical versions of those files remain in history (reachable by SHA) |
| Cost | moderate; touches files produced by prior commissions, so it needs the owner's agreement on which artefacts are expendable |
| Value | highest per unit of disruption |

### Option D — Repository history rewriting

| | |
|---|---|
| Effect on current history | removes `3697eb2` from `main` |
| Effect on the **larger** exposure | **none**, unless the ~2,200 tracked evidence files are also rewritten |
| Effect on external copies | **unknown and probably incomplete** — forks, caches and prior downloads are not recalled |
| Requires | owner authorisation; force-push is currently disabled on `main`, so enabling it is itself an owner decision |
| Additional effect | rewrites the published record of an incident that has already been disclosed, and every collaborator must re-clone |

## 3. Recommendation

**B and C, in that order.** Rotate precautionarily whatever could plausibly have
been in the exposed scripts and configuration; then perform targeted redaction
of the tracked files that disclose private topology — because that is where the
real exposure is, and it is 450× the incident that prompted this work.

**Do not choose D on the strength of the incident alone.** History rewriting
addresses 2,315 already-public files, cannot recall external copies, destroys the
audit trail of a disclosed incident, and leaves the larger disclosure untouched.
It becomes worth considering only if combined with the targeted redaction of C
and if the owner has evidence that external retention is nil.

## 4. Residual risk that no option removes

External retention of every exposed file is unknown and unverifiable from inside
the repository. No remediation choice can be represented as eliminating it.