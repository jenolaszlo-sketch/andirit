# D-RIC12: REPOSITORY MUTATION OWNERSHIP CONTRACT

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase D)

## 1. The problem

Two mutating commissions treated one canonical checkout as their exclusive
environment — observed directly: a concurrent commission advanced `main` and
retired eight of twelve worktrees while the predecessor commission was executing.
There was no mechanism to detect or prevent it.

## 2. The contract

| Class | May it mutate? | Concurrent? |
|---|---|---|
| Read-only commission | no | **may coexist** with any number of other read-only commissions |
| Mutating commission | yes | **exactly one at a time** |
| Canonical integration | yes | requires ownership |
| Maintenance | yes | requires ownership |
| Owner-authorised recovery | yes | requires an explicit token |

## 3. Properties required, and where they are satisfied

| Requirement | Implementation |
|---|---|
| Canonical repository identity | state lives in the repository's **common git directory**, so it is per-repository, not per-checkout, and shared by all worktrees |
| Atomic acquisition | `set -o noclobber` opens with `O_CREAT\|O_EXCL`; the kernel admits exactly one contender. Winning the race **and then verifying the installed nonce** is the acquisition |
| Commission identity | `owner` field |
| Timestamps | `acquired` and `heartbeat` (epoch) |
| Process / session identity | `pid`, `platform` (windows/wsl), and a `nonce` that only the acquirer knows |
| Windows/WSL2 interoperability | one physical file, one namespace. A Windows claim refuses a WSL claim and vice versa (CI-03, CI-04) |
| Concurrent acquisition attempts | exactly one winner of ten (CI-02, re-verified over 15 consecutive runs on Linux) |
| Abnormal termination / staleness | heartbeat TTL; a claim whose heartbeat is older than its own TTL is stale |
| Explicit release | `release` refuses to release another commission's claim |
| Owner-authorised recovery | `recover` requires `--auth <token>` **and** `--force <reason>`, and is audited |
| No silent takeover | every stale takeover writes an audit record before acquiring (CI-17) |
| Interaction with worktrees | state is in the common dir, so worktrees share it |
| Interaction with hooks | the pre-commit gate consults `requires` |
| No new infrastructure | bash + git only; no service, database or broker |

## 4. What the contract explicitly is not

**This is cooperative governance, not an operating-system security boundary.**
Any process on this workstation can delete the claim file or edit the manifest.
The mechanism prevents honest mistakes and concurrent commissions; it does not
resist a privileged or malicious process. Stated here, and in the tool's own
header, so that nobody discovers it later.

## 5. Mandatory integration — what is actually gated

`admit-commit.sh admit` consults `claim-ownership.sh requires`:

| Caller | Gated? |
|---|---|
| A commission that has configured `integrity.manifest` (i.e. a mutating commission) | **YES** — the commit is refused while another commission holds ownership (CI-05) |
| Ordinary owner/maintenance work with no manifest configured | **NO** — no ownership required, by design |
| Direct `git commit` without the hook | **NO** — cooperative only, documented as such |

This is the precise boundary between technically enforced and cooperative. It is
not overstated.