# D-RIE08: HOSTED QUALIFICATION REPORT

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 (Phase B)
**Vehicle:** pull request #17, candidate `6609b4a1421b6705f64e343a24ff9be26bc31e7`

## 1. Hosted repository integrity results

| Check identity | Result |
|---|---|
| `outgoing-range admission (windows-latest)` | **SUCCESS** |
| `outgoing-range admission (ubuntu-latest)` | **SUCCESS** |
| `qualification witnesses (windows-latest)` | **SUCCESS** |
| `qualification witnesses (ubuntu-latest)` | **SUCCESS** |

## 2. Witness population executed on the hosted runner

```
RESULT: 50 passed, 0 failed, 2 skipped (property untestable on this host): CI-03 CI-04
```

| Outcome | Count | Meaning |
|---|---|---|
| pass | 50 | the property was tested and held |
| fail | 0 | no control failed |
| skip | 2 | cross-shell ownership consistency is untestable on a single-shell runner |

A skip is a recorded third outcome. It is not a pass and is not a failure. It is
used where a property cannot be exercised on the host — here, cross-shell
ownership requires both Git bash and WSL2, and a hosted runner carries neither or
only one.

## 3. A real hosted defect was found by hosted execution

The first hosted run of the witness population **failed on both platforms** with
CI-03 and CI-04: they assumed both shells were present. This was found only by
running on a hosted runner; the local workstation passed both. The witnesses were
corrected to record a skip where the other shell does not exist, and hosted
qualification then passed. Had this commission relied on local qualification
alone, the defect would have shipped as a permanently red hosted check — or been
"fixed" by weakening the witnesses.

## 4. Source attribution

Every hosted result is attributed to the candidate SHA. The admission control
examines the outgoing range for the integration, and the witness suite executes
against the checked-out source; both were green on the same SHA that was locally
qualified.

## 5. Existing mandatory Andirit workflows

`ci.yml` (test ×3, pack) and `registry-assurance.yml` (×2) all completed SUCCESS
on the candidate. **No regression in existing mandatory workflows.**

## 6. Limitation recorded

Cross-shell ownership consistency is qualified on the workstation only. It is
not testable on a hosted runner, and this commission does not claim hosted
coverage of it.