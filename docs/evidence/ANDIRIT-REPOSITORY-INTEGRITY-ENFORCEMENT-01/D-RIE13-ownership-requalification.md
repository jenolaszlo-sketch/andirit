# D-RIE13: MUTATION OWNERSHIP REQUALIFICATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 (Phase F)

## 1. Coverage against the exact committed artifact

The ownership implementation was requalified as part of the committed-artifact
qualification: the 52-witness population executed against a materialised export
of the exact candidate commit, with source identity verified before any witness
ran.

| Predecessor coverage | Witness | Result |
|---|---|---|
| Valid ownership acquisition | CI-01 | pass |
| Competing ownership claims (10-way race) | CI-02 | pass |
| Owner release | CI-01 (release asserted) | pass |
| Expiration handling / stale detection | CI-06 | pass |
| Input validation (`--ttl` non-integer) | CI-31 | pass |
| Windows and WSL interoperability | CI-03, CI-04 | pass locally; **skipped** on hosted (single shell) |
| Commission and manifest consistency | CI-29 (self-ownership admitted), CI-30 (manifest-argument gate) | pass |
| Ownership-aware admission | CI-05 | pass |
| Fail-closed handling of malformed ownership state | CI-16 | pass |
| Owner-authorised recovery requires a token | CI-07 | pass |
| No silent takeover (audit) | CI-17 | pass |
| Read-only coexistence | CI-08 | pass |
| Hooks fail closed when dependencies are missing | CI-09 | pass |

## 2. Cross-shell witnesses establish platform identity

CI-03 and CI-04 both begin by asserting that the shell they are about to invoke is
**genuinely the other platform**, via `uname -s`. This was added after a real
defect: an earlier "portable" cross-shell fix substituted `bash.exe` for the
explicit Git-bash path, and `bash.exe` from WSL resolves to the WSL launcher
itself — the witnesses would have silently become same-shell tests passing while
testing nothing. Without the platform assertion, a green cross-shell witness
proves nothing about cross-shell behaviour.

## 3. Lifecycle and failure semantics reviewed

| Property | Semantics | Honest classification |
|---|---|---|
| Acquisition | `O_CREAT|O_EXCL` create, then nonce verification | atomic among cooperating processes |
| Release | explicit, refuses another commission's claim | cooperative |
| Staleness | heartbeat TTL, decisive | cooperative |
| Recovery | owner token + reason, audited | cooperative |
| Heartbeat refresh | manual | **limitation** — exclusivity silently expires after the TTL if a long commission does not refresh |

## 4. What mutation ownership is not

| It is | It is not |
|---|---|
| coordination among compliant agents | an OS security boundary |
| local process identity | repository mutation authority |
| a local control | GitHub integration authority |

An agent that ignores the mechanism can still commit. The mechanism's value is
that a *cooperating* commission cannot accidentally overlap another, and that the
overlap is detectable after the fact. This is stated rather than softened.