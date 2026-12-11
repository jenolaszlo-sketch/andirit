# Phase E — Native watcher determinism (D-CA14–D-CA16)

**Commission:** ANDIRIT-CONTINUOUS-ASSURANCE-01 · **Recorded:** 2026-12-11.

## The reported failure

`Andirit.Refresh.Native.Tests.NativeWatcherTests.GitCheckoutBranchSwitch_IsReconciled` —
intermittent in full-solution local runs; green on hosted CI in the predecessor
commission; green standalone locally in some runs and failing in others.

## D-CA14 — Watcher nondeterminism investigation

### Intended behavioural contract

After a git branch switch (or any working-tree mutation) the refresh coordinator
must converge: publish the new state and report
`IsCurrent` with an increased `PublicationChangedCount`. The test asserts the
service contract, not a timing budget.

### Existing synchronization (already condition-based, not delay-based)

`NativeWaits.WaitUntilAsync` polls a **condition** every 50 ms — no sleeps:
`snapshot.IsCurrent && snapshot.PublicationChangedCount > previous`. The
coordinator is configured `RefreshMode.Hybrid` with
`ReconciliationInterval = 1s` and `NotificationSafetyNetInterval = 1s`, so a
missed notification should be recovered by the periodic safety net within about
a second.

### Bounded repeated targeted execution (current conditions)

| Attempt set | Environment | Pass | Fail |
| --- | --- | ---: | ---: |
| 10 targeted runs before the fix | concurrent Stryker campaign in an unrelated repo (18 dotnet/testhost processes; ~7% CPU) | 3 | 7 |
| 12 targeted runs after the fix | same | **12** | 0 |
| 8 further targeted runs after the fix | same | **8** | 0 |
| full native suite after the fix | same | 9/9 | 0 |

Failing runs before the fix took 47–48 s (the wait budget), passing runs took
~3 s.

### Captured failure signature (decisive)

```
System.TimeoutException : Condition not satisfied within 45s.
feature-change: state=Current publications=N current=True watcher=Healthy
```

The coordinator reports **Current** with a **Healthy** watcher, yet
`PublicationChangedCount` never exceeds the baseline. The wait is for a
publication that has *already happened*.

### Root-cause classification: **test synchronization defect**

The test captured its baseline **after** the mutation it was meant to observe:

```csharp
repository.Write("Fixture.App/Service.cs", …);
Git(repository.Root, "commit -am change");      // mutation
var baseline = coordinator.GetSnapshot(…).PublicationChangedCount;   // ← after the mutation
var changed = await WaitForChangeAsync(…, baseline, "feature-change"); // waits for a further publication
```

Between the commit and the snapshot read, the coordinator's 1 s reconciliation
may already publish the feature revision. The baseline then already includes it,
and the subsequent wait for a *further* publication waits forever — no future
mutation exists. The system reconciled correctly; the *test* then required an
impossible event.

Contributing factor (why it is load-sensitive): the race window is the
coordinator's reconciliation interval (1 s) and its scheduling, so CPU/IO
contention widens the window in which the coordinator wins the race.

This is not: a product concurrency defect (the coordinator converged and
reported `Current`), not a platform limitation (it reproduced on Windows only in
this environment and never on hosted CI), and not merely environmental noise
(the failure is deterministic in mechanism and was eliminated by removing the
race).

Every other test in the file already used the correct pattern
(`WaitForCurrentAsync` → capture baseline → mutate → `WaitForChangeAsync`).

## D-CA15 — Corrective implementation

**Change scope: test synchronization only** (`NativeWatcherTests.cs`).

1. Insert `await NativeWaits.WaitForCurrentAsync(coordinator, descriptor.Id);`
   **before** the baseline capture, with a comment documenting why a baseline
   must be taken while the coordinator is quiescent.
2. Move the baseline capture to precede the `Write` + `commit -am change`
   mutation, so the subsequent `WaitForChangeAsync` observes a mutation that is
   guaranteed to follow its baseline.
3. Improve the timeout diagnostic to report `state`, `publications`, `current`
   and `watcher` instead of only the state — the misleading
   `state=Current`-only message is what previously obscured the cause.

No assertion was removed or weakened; no timeout was increased; no retry or
sleep was added. The test still proves that a branch-switch revision is
published before switching back (the original comment's intent), now
deterministically.

## D-CA16 — Targeted watcher qualification evidence

| Evidence | Result |
| --- | --- |
| Reproducibility before the fix | 3/10 pass under load; deterministic failure signature captured |
| After the fix, targeted | 20/20 pass (12 + 8 runs under the same load) |
| After the fix, full native suite | 9/9 pass |
| After the fix, full solution suite | 1,097/1,097 pass (all suites) |
| `dotnet format --verify-no-changes` on the changed projects | pass |
| Assertions/scope | unchanged (same 9 tests, same conditions asserted) |

**Gates G-CA11, G-CA12: PASS** — the nondeterminism was corrected, not deferred,
and the correction is evidenced rather than asserted.