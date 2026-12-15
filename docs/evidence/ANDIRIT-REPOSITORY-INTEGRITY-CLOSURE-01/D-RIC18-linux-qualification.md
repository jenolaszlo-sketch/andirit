# D-RIC18: LINUX / WSL2 QUALIFICATION EVIDENCE

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase E)
**Platform:** WSL2, kernel 6.6.114.1-microsoft-standard-WSL2, bash 5.3.9, git 2.53.0

## 1. Witness execution

```
  PASS  RI-01 .. RI-28   (all 28 predecessor witnesses, unchanged)
  PASS  CI-01 .. CI-17   (all 17 closure witnesses)
----------------------------------------------------------------
RESULT: 45 passed, 0 failed
ALL MANDATORY WITNESSES PASSED
```

**Three consecutive full runs were performed**, because the ownership race proved
sensitive to a defect that appeared on Linux only. All three runs: 45/45.

## 2. A Linux-only defect, found and fixed

The first ownership implementation rewrote a single claim file. Under a 10-way
race on Linux, contenders read that file mid-rewrite and observed an impossible
mixture of fields (`owner` and `heartbeat` absent, `platform` present), which made
a one-second-old claim look 56 years stale and let several racers "take over".
The audit log captured the exact sequence.

- Reproduced: 8 of 15 races produced more than one winner.
- Fixed: immutable claim file, owner-written heartbeat, single-snapshot reads.
- Verified after the fix: 15 consecutive 10-way races produced exactly one
  winner every time, and three full witness runs passed.
- Pinned by CI-02, which would fail again if the regression returned.

## 3. Why this platform mattered

The same code passed 45/45 on Windows repeatedly while failing intermittently on
Linux. Without executing on Linux the defect would have shipped as a
"platform difference" rather than a data race. This is the strongest argument in
this commission for platform qualification rather than assuming portability.

## 4. Cross-shell checks executed from this platform

| Check | Result |
|---|---|
| WSL claim refuses a Git bash acquisition (CI-04) | refused |
| Git bash claim refuses a WSL acquisition (CI-03) | refused |
| Both shells observe the same physical claim file | confirmed |