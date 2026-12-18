# D-RIC19: HOSTED QUALIFICATION EVIDENCE — OR EXPLICIT LIMITATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase E)

## 1. Status: NOT PERFORMED, and why

**Hosted qualification of this commission's candidate was not executed.**

The charter states: *"If hosted execution requires publication of the
implementation candidate, obtain the appropriate authorization rather than
bypassing the publication boundary."* Hosted qualification requires the candidate
to be on the remote, and this commission does not have authorisation to publish.

The candidate is held locally as commit `bd632a3` (plus the deliverables of this
commission). It has **not** been pushed, merged, tagged or published.

## 2. What hosted evidence does exist, from the predecessor

| Run | Workflow | Result | What it proves |
|---|---|---|---|
| `49462358735` | `repo-integrity.yml` | success | hosted admission and witnesses pass on ubuntu-latest and windows-latest for the **predecessor's** revision |
| `49463630495` | `repo-integrity.yml` | success | same, for the predecessor's terminal revision |
| `49463630492` | `ci.yml` | success | Andirit's own suites pass on ubuntu, windows and pack |
| `49448288204` | `repo-integrity.yml` | **failure → then success** | the hosted control **caught a real defect** (hooks committed non-executable), which local testing had missed |

That last line is the important one: the hosted layer has already demonstrated it
detects something the local layer could not.

## 3. What is therefore NOT claimed

This commission does **not** claim hosted qualification of the ownership
mechanism, the corrected controls, or the four review-driven fixes. Those are
qualified locally on two platforms and are awaiting the owner's publication
authorisation.

## 4. Dependency recorded for the owner

Publishing the candidate requires, in order:

1. Owner authorisation to push `bd632a3` (and this commission's deliverable
   commits) to `main`.
2. On push, `repo-integrity.yml` executes admission + 45 witnesses on both
   platforms — which is the hosted qualification, at no additional cost.
3. The owner-action register (D-RIC25) records the separate decision to make
   those checks **required**.

## 5. Honest statement

Hosted evidence exists for the predecessor's code. Hosted evidence does **not**
exist for this commission's code, and none is claimed.