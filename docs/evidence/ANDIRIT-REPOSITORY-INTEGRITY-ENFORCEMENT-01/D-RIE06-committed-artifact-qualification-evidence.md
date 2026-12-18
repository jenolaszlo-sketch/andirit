# D-RIE06: COMMITTED-ARTIFACT QUALIFICATION EVIDENCE

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 (Phase A)

## 1. Qualified candidate

| Item | Value |
|---|---|
| Candidate commit | `c3c8dc0717247977b4faadc1938708ca8e007aaf` |
| Candidate tree | `29e251dd482f9dbc27bcc13be744e612c99e046a` |
| Subject | Add the source-identity negative control to committed-artifact qualification |
| Parent chain | `58055e7` (remote main) ← `bd632a3` ← `88b49cc` ← … |

## 2. Windows qualification (Git bash)

```
[qualify] candidate commit : c3c8dc0717247977b4faadc1938708ca8e007aaf
[qualify] candidate tree   : 29e251dd482f9dbc27bcc13be744e612c99e046a
[qualify] materialised an exact-blob source export at /d/temp/ri-qualify-5Dpgrm
[qualify] candidate blobs  : 5424
[qualify] matched blobs    : 5424
[qualify] identity match   : yes
[qualify] platform         : MINGW64_NT-10.0-26300 / bash 5.3.15
[qualify] witness exit     : 0
[qualify] RESULT: 52 passed, 0 failed
[qualify] ledger           : 52 pass / 0 fail / 52 executed
[qualify] harness reported : 52 pass / 0 fail
```

## 3. Linux qualification (WSL2)

```
[qualify] candidate commit : c3c8dc0717247977b4faadc1938708ca8e007aaf
[qualify] candidate tree   : 29e251dd482f9dbc27bcc13be744e612c99e046a
[qualify] materialised an exact-blob source export at /mnt/d/temp/ri-qualify-LKAoNV
[qualify] candidate blobs  : 5424
[qualify] matched blobs    : 5424
[qualify] identity match   : yes
[qualify] platform         : Linux / bash 5.3.9
[qualify] witness exit     : 0
[qualify] RESULT: 52 passed, 0 failed
[qualify] ledger           : 52 pass / 0 fail / 52 executed
```

## 4. What the identity check establishes

5,424 of 5,424 committed blobs were reproduced byte-for-byte from
`git cat-file blob` and matched with `git hash-object --no-filters`. The
witnesses were executed from the export directory, using the harness resolved
from the export, so no working-tree file could participate.

## 5. What the reconciliation establishes

The machine-readable ledger records one row per executed witness. Both platforms
produced 52 rows, all `pass`, matching the harness's own summary exactly. The
qualification additionally refuses to report success when fewer than the
registered witness count executes, so an unexecuted witness cannot be reported
as passed.

## 6. Witness population

| Source | Count |
|---|---|
| Inherited from the predecessor (RI-01..RI-28) | 28 |
| Added for closure (CI-01..CI-17, CI-29..CI-31) | 20 |
| Added for this commission (CI-32, source-identity negative control) | 1 |
| **Total executed** | **52** |

No inherited witness was removed, weakened or reclassified.