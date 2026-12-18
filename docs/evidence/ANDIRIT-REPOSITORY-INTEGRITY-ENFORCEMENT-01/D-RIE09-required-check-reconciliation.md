# D-RIE09: REQUIRED-CHECK IDENTITY RECONCILIATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 (Phase C)

## 1. Why this deliverable exists

The predecessor's owner-action register named the integrity checks
`admission (windows-latest)` and `witnesses (windows-latest)`. Those are the
**workflow job names**, not the provider's emitted check identities. Configuring
them as required checks would have produced a rule that matches nothing and
provides no enforcement at all — a silent total failure of the mechanism.

This deliverable records the identities as read from the provider.

## 2. Reconciliation

| Workflow file | Job name | Emitted check identity | In required list |
|---|---|---|---|
| `.github/workflows/repo-integrity.yml` | `admission` (matrix os) | `outgoing-range admission (windows-latest)` | **yes** |
| `.github/workflows/repo-integrity.yml` | `admission` (matrix os) | `outgoing-range admission (ubuntu-latest)` | **yes** |
| `.github/workflows/repo-integrity.yml` | `witnesses` (matrix os) | `qualification witnesses (windows-latest)` | **yes** |
| `.github/workflows/repo-integrity.yml` | `witnesses` (matrix os) | `qualification witnesses (ubuntu-latest)` | **yes** |

Both identities were read from the provider's own status output for a live run
of the workflow, never inferred from the workflow's YAML.

## 3. How the names were obtained

The workflow defines jobs named `admission` and `witnesses` with an `os` matrix.
GitHub renders matrix jobs as `<job-name> (<matrix-value>)`, and the workflow's
job `name:` fields are the display strings used. Both were confirmed against a
live run's check names before any configuration change.

## 4. Residual risk of this class of error

If the workflow's job `name:` fields are ever changed, the required checks stop
matching and enforcement silently disappears. This is recorded as an operational
hazard with a recommendation: any change to the workflow's job names must be
accompanied by a matching update to the required-check configuration, and the
`repo-integrity` workflow itself should fail if its own emitted identities drift
from the required configuration. That self-check is **not implemented** and is
recorded as a limitation rather than assumed.