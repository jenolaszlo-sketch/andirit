# HOSTED-EXECUTION-RECORD — WP-07

## 1. Hosted CI on the exact candidate (authoritative hosted evidence)

| Item | Value |
|---|---|
| Repository | `jenolaszlo-sketch/andirit` |
| Run | `46143882731` (pull_request event) |
| **Head SHA (exact candidate)** | `f8c8a289d3f8a828e87a9833e32dfa13d8044708` (tree `7dde06806d37f2b57f4464ee7adc7ffac14659ce`) |
| Started | `2026-11-28T12:17:08Z` |
| Jobs | `pack` ✅, `test (windows-latest)` ✅, **`test (ubuntu-latest)` ✅**, `test (macos-latest)` ✅ |
| Conclusion | success |
| Provenance qualification | DELTA-INV-01 INV-03: execution-relevant equivalence independently established; exact-object execution of the *commissioned seal tree* (`85886a8`) was never hosted (seal run `46145138043` executed `bea32ec`/tree `73d2a835`, documentation-only diff) |

Capture: `machine-readable/hosted-run-46143882731.json` (retrieved with `gh`).

## 2. Campaign execution on genuine Linux (WSL Ubuntu x64)

The campaign harness (the C4 lane) was executed on WSL Ubuntu x64 (SDK/runtime
10.0.114, `Microsoft.NETCore.App.Ref` 10.0.14), native library pinned to the
package's `runtimes/linux-x64/native/liblattice.so`
(`machine-readable/c4-wsl-*.json`):

| Check | Result |
|---|---|
| C4 graph ledger comparison (fresh Linux publication) | **exact pass** — 42/42 nodes, 107/107 edges, counts, by-kind, per-record evidence |
| Fresh-process reopen on Linux | identical census ✅ |
| Cross-platform graph identity (Windows vs Linux) | node and edge ID sets **identical** (graph identities are content-derived) |
| Cross-platform `compctx3` descriptor digests | **different** (see §3) |

## 3. Cross-platform identity qualification (by-design behavior)

`compctx3` embeds the reference-set content hash (`refctx1` identities are
file-content-bound). Windows resolves `Microsoft.NETCore.App.Ref` **10.0.12**;
WSL Linux has **10.0.14**. Consequently:

- the C4 `compctx3` digests differ per platform (Windows
  `Caller 01db455b…`, Linux `Caller 322fb466…`);
- the successor occurrence **target identity** `asmctx4:…` is therefore
  platform-pack-bound: the Windows-minted target query on the Linux store
  returns 0 hits, and the Linux store's facts carry the Linux target.

This is the documented content-bound identity behavior (the R2 qualification's
C4 successor test states: "Exact digests are bound to the reference file
contents of the producing runtime … The frozen ledger is the Windows x64 10.0.12
anchor. On any other host the independent oracle recomputes this host's expected
values and the semantic relations stay frozen."). Recorded here as
qualification-relevant: **occurrence-ledger comparisons are anchor-host-bound;
graph-ledger comparisons are platform-independent.**

## 4. Workflow and dependency identities

| Item | Identity |
|---|---|
| Workflow definitions (unchanged by this commission) | `.github/workflows/ci.yml` at candidate tree (restore → `dotnet format --verify-no-changes` → four test+coverage projects → `verify-s63-results.ps1` capture/verify → artifacts) |
| LatticeDbSharp | `0.2.0` (managed `d803ca19…`, native win-x64 `3dec7386…`, linux-x64 native from the same package) |
| .NET SDK | Windows `10.0.401`; WSL `10.0.114` |
| Runner environments | GitHub-hosted windows/ubuntu/macos-latest (run 46143882731); local WSL Ubuntu x64 |

## 5. Limitations

- No new hosted run was commissioned: production release workflows were not
  modified, and a hosted rerun is not required — the exact-candidate hosted
  regression already exists (run 46143882731, ubuntu-latest success) and the
  campaign harness is evidence-only tooling outside CI by design.
- The campaign's Linux lane covers C4 (graph + reopen). The remaining corpora's
  Linux execution is not a qualification blocker (graph identities are
  platform-independent; occurrence anchors are host-bound by design) but is
  recorded as available evidence if the qualification commission extends it.