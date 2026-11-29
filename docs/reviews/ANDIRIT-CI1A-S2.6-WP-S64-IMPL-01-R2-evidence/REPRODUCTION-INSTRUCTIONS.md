# REPRODUCTION-INSTRUCTIONS — ANDIRIT-CI1A-S2.6-WP-S64-IMPL-01-R2

Environment: Windows 11 x64 (or Linux x64 with the pinned native library), .NET
SDK 10.0.401 / host runtime 10.0.12, LatticeDbSharp 0.2.0, exact candidate
`f8c8a289d3f8a828e87a9833e32dfa13d8044708` checked out in a clean detached
worktree. Reference packs: `Microsoft.NETCore.App.Ref` 10.0.12 (Windows anchor)
— note host-bound occurrence identities on other pack versions
(`HOSTED-EXECUTION-RECORD.md` §3).

## 1. Build the campaign harness

```
dotnet build <worktree>/inv-harness-like location: reentry/campaign/D3CampaignHarness.csproj -c Release
```
(the project references the candidate's `src/Andirit.CSharp` +
`src/Andirit.LatticeDb`; the assembly is named `Andirit.CSharp.Tests` to use the
production `InternalsVisibleTo` — no production change).

## 2. Corpus lanes (WP-02)

```
python harness/run-impl-r2.py        # C1 baseline + variants, C3 + no-ALib, mirror
                                     # lanes, lifecycle, visibility, targeted tests
python harness/recompare-impl-r2.py  # comparator-only re-run from existing censuses
```
Corpus roots are resolved from the worktree
(`docs/planning/adr-ci1-01-ci1a-s2-0/corpus/repo` for C1,
`docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1-evidence/corpus/*` for
C3/C4, `docs/reviews/CI1A-S2.5-WP-S25-4-QUAL-01-evidence/fixture` for C2).
Variant trees are constructed by the documented transformations
(`harness/run-impl-r2.py` `build_tree`): swap the frozen variant file, remove the
Solo directory, remove the App→Core ProjectReference, remove the ALib directory.

## 3. Lifecycle lanes (WP-04)

```
python harness/run-lifecycle.py      # baseline → replacement → deletion → repeat,
                                     # then a physical census (no re-publication)
```

## 4. Mirror census (WP-03) and invisibility (WP-05)

```
d3-campaign census-mirror <corpus-root> <db> <out.json>   # publish with mirror + physical census + reopen census
d3-campaign physical <db> <out.json>                      # physical-only census of an existing store
d3-campaign visibility <db> <base-root> <staged-root> <out.json>
d3-campaign census <corpus-root> <db> <out.json>          # ordinary publication + census
d3-campaign reopen <db> <out.json>                       # fresh-process reopen census
d3-campaign compare <ledger> <census> <report>            # exact-identity comparison
d3-campaign occurrences <db> <corpus-root> <target> <out> # authority-bound occurrence query
d3-campaign inspect-units <db> <out>                      # raw occurrence-unit inspection
```

## 5. Hosted and Linux lanes (WP-07)

- Hosted exact-candidate CI: reference run `46143882731`
  (`gh run view 46143882731 --repo jenolaszlo-sketch/andirit`).
- WSL Linux campaign:
```
wsl -d Ubuntu -- bash -lc 'export LATTICEDBSHARP_NATIVE_LIBRARY=/mnt/c/<user>/.nuget/packages/latticedbsharp/0.2.0/runtimes/linux-x64/native/liblattice.so; dotnet <harness>.dll census <c4-corpus> /tmp/c4.lattice /tmp/c4-census.json && dotnet <harness>.dll compare <expected/c4-graph.json> /tmp/c4-census.json /tmp/c4-report.json'
```

## 6. Comparator conventions (documented, not inferred)

- Blocking fields: ID sets, counts, by-kind, edge evidence tuple
  (kind/source/target/path/lines), node identity fields (kind/canonical/
  qualified name/coarse category).
- Advisory fields: node display name (F-S64I-03), edge quality (F-S64I-01).
- Repository scope `review:s64:d3-c4` and the loose-source TFM setting
  `csharp.targetFramework=net10.0` are required for comparability.
- The mirror manifest payload follows the store's durable record convention
  (base64 of a JSON string containing the manifest JSON); the harness decodes
  defensively.

## 7. Known environmental limitations

- Occurrence identities are reference-pack-content-bound: a different installed
  patch (e.g. WSL 10.0.14) legitimately changes `compctx3`/`asmctx4` values.
- C1/C3 exact-set ledger equality requires the F-S64I-02 adjudication
  (oracle compile-scope/external-image conventions); superset-with-zero-conflicts
  is the producer-reported result.
- The harness must run the obsolete-unit deletion staging before completing a
  shrinking publication (production host behavior), otherwise the store
  correctly refuses the cross-universe coverage merge.