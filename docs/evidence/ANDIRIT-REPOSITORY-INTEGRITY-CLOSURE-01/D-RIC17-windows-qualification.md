# D-RIC17: WINDOWS QUALIFICATION EVIDENCE

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase E)
**Platform:** Windows, Git bash 5.3.15 (cygwin), git 2.55.0.windows.3

## 1. Witness execution

```
================================================================
ANDIRIT-REPOSITORY-INTEGRITY-01 - executable qualification witnesses
================================================================
  PASS  RI-01 .. RI-28   (all 28 predecessor witnesses, unchanged)
  PASS  CI-01 .. CI-17   (all 17 closure witnesses)
----------------------------------------------------------------
RESULT: 45 passed, 0 failed
ALL MANDATORY WITNESSES PASSED
```

Per-witness expected/actual/evidence records are emitted to the configured
`AA_WITNESS_EVIDENCE` file; the commission's copy is preserved with the local
receipt set.

## 2. Platform-specific checks executed

| Check | Result |
|---|---|
| Atomic acquisition primitive under a 20-way race (`O_EXCL`) | 1 winner |
| Same for `mkdir` and `ln` | 1 winner each |
| Windows claim refuses a WSL acquisition attempt (CI-03) | refused |
| WSL claim refuses a Windows acquisition attempt (CI-04) | refused |
| Ownership gate refuses a commit by a non-owning mutating commission (CI-05) | refused |
| Installed pre-commit hook fired on this commission's real commit | admitted 19 entries, strict scope |
| Staged-content sanitization refuses an absolute path in file content (CI-13) | refused |

## 3. Performance measured on this platform

| Operation | Elapsed |
|---|---|
| `admit-staged.sh --default-policy`, nothing staged | ~1.6 s |
| `admit-commit.sh reconcile` of a 19-entry commit | ~2.4 s |
| Defective-commit tree check via `admit-publication.sh` (2,315 paths) | ~1.4 s |
| Defective-commit reconciliation (2,315 paths) | ~3.9 s |

The predecessor's first implementation needed 1,048.6 s for the last of these.
The difference is the removal of per-path subprocess spawning, measured at
~76 ms per process on this workstation.