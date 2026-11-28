# REPRODUCTION-INSTRUCTIONS — ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01

Environment used: Windows 11 (10.0.26200) x64, .NET SDK 10.0.401, host runtime
10.0.12, LatticeDbSharp 0.2.0 (managed `d803ca19…`, native win-x64
`3dec7386…`), candidate `f8c8a289d3f8a828e87a9833e32dfa13d8044708` checked out in
a clean detached worktree. Original scratch trees:
`C:\Windows\Temp\opencode\s64-delta-inv` (drivers/hosted captures) and
`D:\opencode\s64-delta-inv` (harness builds, isolated packs, run outputs).

## 1. Baseline qualification-evidence verification

```
python harness/scripts/verify-qual-manifest.py
```
(repoint `QUAL` at the qualification worktree) — verifies the seal structure,
all 29 manifest entries against the sealed git blobs, and recomputes the seal
SHA-256 (`dc2d2ef8…`). Machine output preserved in
`machine-readable/qualification-manifest-verification.json`.

## 2. WAL-aware preflight experiments (INV-01)

Build and drive:
```
dotnet publish inv-harness/WalPreflightHarness.csproj -c Release   # in a worktree at f8c8a289
python harness/scripts/run-wal-experiments.py      # cases W-01 … W-10d
python harness/scripts/run-wal-experiments-2.py    # W-09, W-09b, ReadOnly isolation
python harness/scripts/run-lock-case.py            # W-09b re-run with tolerant snapshot
```
The harness (source in `harness/wal/`) pins the native library through
`LATTICEDBSHARP_NATIVE_LIBRARY` to the NuGet-cached `lattice.dll`, builds
fixtures by writing production-shaped rows through LatticeDbSharp transactions,
creates committed/uncommitted/torn WAL states by hard-killing a child writer
after a ready-file handshake, invokes the production preflight via its private
entry point (`PreflightOccurrenceCompatibilityCore`, reflection), and snapshots
SHA-256 + byte length of every store file before and after each operation.

## 3. Framework-inventory experiments (INV-02)

```
dotnet publish inv-harness/FrameworkBaseline.csproj -c Release -o <out>/baseline      # real packs
dotnet publish inv-harness/FrameworkInventoryHarness.csproj -c Release -o D:\opencode\s64-delta-inv\fw\bin\app  # self-contained → isolated packs root D:\opencode\s64-delta-inv\packs
python harness/scripts/run-fw-experiments.py        # F-01 … F-12 + baseline
```
The self-contained app's `RuntimeEnvironment.GetRuntimeDirectory()` makes the
production resolver derive the packs root from the app directory; isolated packs
are `ref/` + `data/FrameworkList.xml` copies of the machine packs (only
`Type="Managed"` manifest entries are read by the resolver, so `ref/`+`data/`
is a complete isolated pack). The harness assembly is named
`Andirit.CSharp.Tests` to use the production `InternalsVisibleTo` and exercises
`FrameworkReferenceResolver.Resolve` and `CSharpCodeGraphPlugin.PrepareAnalysisAsync`
directly. Fixture assemblies are compiled in-proc (`mkasm`). The machine-wide
.NET installation is never modified.

## 4. Hosted provenance (INV-03)

```
gh run view 46143882731 --repo jenolaszlo-sketch/andirit --json headSha,jobs,...
gh run view 46145138043 --repo jenolaszlo-sketch/andirit --json headSha,jobs,...
git diff --name-status 73d2a8356afd54c95efe5b7e27a9f1eb87028d62 85886a840b8cac9fcbe2c19123df4067c9acdb96
git diff --name-only  <same> -- src tests .github Directory.Build.props *.sln* README.md docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-REMED-01-R2-evidence/expected   # empty
git cat-file -p <commit>   # identity evidence
```
Captures: `machine-readable/hosted-provenance.json`, `machine-readable/git-identities.json`.

## 5. Multi-patch boundary probe (INV-04)

Copy the isolated `Microsoft.NETCore.App.Ref/10.0.12` pack as `10.0.20` and run
`resolve net10.0` from the self-contained app; selection is `10.0.20` with the
identical ReferenceSetHash.

## 6. Rebuilding the evidence bundle

`python harness/scripts/build-evidence-bundle.py` regenerates
`machine-readable/*.json` from the Git objects, sealed blobs and hosted-run
captures.

## Notes and limitations

- Abrupt writer termination uses OS process kill on Windows; equivalent
  `kill -9` semantics are assumed on other platforms.
- The heterogeneous WAL fixtures (W-03/W-04/W-06/W-08/W-09-incompatible) require
  direct native-level writes; they are not producible by supported Andirit write
  paths and are labelled accordingly throughout.
- F-07's "identical binding identity" variant is not constructible without the
  Microsoft signing key; the content-substitution and duplicate-identity cases
  bracket it (F-05/F-06 accept; identity always changes).