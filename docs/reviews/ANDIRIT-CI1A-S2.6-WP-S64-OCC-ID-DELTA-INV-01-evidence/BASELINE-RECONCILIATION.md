# BASELINE-RECONCILIATION — ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01

Independent reconciliation of the authoritative baseline before any
investigation was performed. All identities below were resolved from actual
Git objects in the preceding qualification worktree
(`D:\opencode\s64-qual\occ-id-r2-qual`) and from hosted-run metadata; nothing
was taken on trust from report prose.

## 1. Baseline qualification evidence manifest — independently verified

Method (`harness/scripts/verify-qual-manifest.py`, output preserved in
`machine-readable/qualification-manifest-verification.json` and
`machine-readable/baseline-verification.json`):

| Check | Result |
|---|---|
| Seal commit `0afd0fc2c49a876a0d0cb2eedc4bcab71c4d4f6e` tree | `165b47437dd65bc1f80fd6b59f0b0f8d50cd4db2` ✅ |
| Seal parent | `55a841a193ad169dedce4e2dbcb0d3293390827c` (payload) ✅ |
| Seal delta | exactly `A docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-QUAL-01-R1-evidence/manifest.json` ✅ |
| Payload commit tree | `ca9e0e8f3dbf5b78f318888af99664b576e6329d` ✅ |
| Manifest entries | 29 (the R1 report text says "28"; the manifest itself lists 29 and each verifies) |
| Every entry's git blob at the seal tree | exists; blob content SHA-256 and byte count match the manifest ✅ (0 failures) |
| Seal SHA-256 definition | SHA-256 of the sealed `manifest.json` blob = `dc2d2ef8b0d083c0b80aa4d001449e3a57114c76961ab8a08874f8c6fbe7cb33` ✅ matches the commission |
| Working-tree copies | CRLF-converted (`core.autocrlf=true`, no `.gitattributes`); sealed LF git blobs are authoritative and all match. Six extra untracked files exist in the working tree (`framework-matrix.json`, `seal-run-windows-subject.json`, `successor-*.json`, `audit_trx_r2.py`, `independent-release-tests.log`, `linux-x64-exact-full.log`, `package-pack.log`) — they are local artifacts, not part of the sealed evidence, and were not relied upon. |

The preceding evidence manifest is **verified and reliable**.

## 2. Production candidate and implementation identities (resolved from evidence)

| Object | Identity |
|---|---|
| R2 implementation commit | `b8a748e1f992f60f2a5e4d3bc44e7fe47e1ee83e` |
| C4 freeze commit | `814fe5bceb139a89b1feeb90b35c65cd6b852767` |
| C4 comparison commit | `82ba813fb9eadf95042a8abf46832b31b0a6b2cf` |
| **R2 production candidate commit** | `f8c8a289d3f8a828e87a9833e32dfa13d8044708` |
| **R2 production candidate tree** | `7dde06806d37f2b57f4464ee7adc7ffac14659ce` |
| Earlier R2 seal commit (seal-run tree) | `bea32ec354b698cc47fdac2cb21832001c7d8d1b` (tree `73d2a8356afd54c95efe5b7e27a9f1eb87028d62`) |
| R2 evidence-record commit | `c08c3c2e954a212b53beaae7ffb4739393aa5259` |
| Linux/seal-run binding commit | `1ff56f4abb272d86e78eab676e634b01cd4529e6` |
| **Final commissioned seal commit** | `f8d03fa1c5a531e58c7552c27d6ede7a6cdd163f` |
| **Final commissioned seal tree** | `85886a840b8cac9fcbe2c19123df4067c9acdb96` |
| R1 predecessor candidate | `77ec887368c62b404e0d9a8034d34b7f8cac8007` |

The diff `f8c8a289..f8d03fa` is documentation/evidence only (27 files under
`docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-REMED-01-R2*`); the candidate
tree is the production content for both.

## 3. Dependency identities (verified against the package on disk)

| Dependency | Identity |
|---|---|
| LatticeDbSharp | `0.2.0` (pinned in `src/Andirit.LatticeDb/Andirit.LatticeDb.csproj`; no central package management file) |
| LatticeDbSharp.dll (net8.0) | SHA-256 `d803ca19fad1c0628558b0c8f6b5387471ef72d69db67a543e5b3e7c4555cf46` |
| lattice.dll (win-x64 native) | SHA-256 `3dec7386cf0adbf96962f89ab818a4236afc82bbf80086b30a87cecdbacfd6c1` — matches the package's `build/LatticeDbSharp/native/win-x64/asset.json` exactly |
| LatticeDB upstream | `jeffhajewski/latticedb` v0.15.0, commit `9800159e22e200f2b6888c7c6be1810adb695506` + patch set `latticedb-v0.15.0-durable-recovery` |
| Pinned native header | `include/lattice.h`, 36 070 bytes, SHA-256 `07fcb3900435130ab239d01274b4ef714cfb0bda6041bcca0b439fcc768bee5e` — **recomputed from the downloaded upstream file, hash matches** |
| Binding source | `jenolaszlo-sketch/lattice-db-sharp` @ `40bc81ce8806602d09017037ed3e13c39d342109` (nuspec repository commit) |
| .NET SDK / host runtime | SDK `10.0.401`; host runtime `10.0.12` (win-x64) |

## 4. Repository topology and isolation

- The qualification worktree is a worktree of
  `C:/Users/Laszlos/source/repos/Solo/andirit-wp-s64-entry-01/.git`
  (remote `https://github.com/jenolaszlo-sketch/andirit.git`).
- `D:\projects\Andirit` is a **different clone** without the candidate commit
  (`f8c8a28` unknown there) and was not used.
- This investigation ran in a fresh isolated worktree
  `D:\opencode\s64-delta-inv\occ-id-delta-inv-01`, detached at
  `f8c8a289d3f8a828e87a9833e32dfa13d8044708` (tree `7dde068…`, verified, clean).
- An untracked, unsealed directory
  `docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01-evidence` exists in
  a prior worktree (`D:\opencode\s64-qual\occ-id-delta-inv` at `f8d03fa`). It is
  **unverified prior work** (not committed, not sealed, no manifest); it was
  read only to establish its existence and was **not relied upon**. All results
  in this package derive from experiments executed under this commission.

## 5. Applicable contracts (from the candidate source)

- `LatticeCodeGraphStore` constructor order: preflight → writable open →
  schema init → log replay → occurrence restore (`src/Andirit.LatticeDb/LatticeCodeGraphStore.cs`).
- Preflight: `LatticeDatabase.Open(path, Create=false, ReadOnly=true, EnableWal=false)`
  then reads `AndiritOccurrenceMeta` / `AndiritOccurrenceUnit` labels and refuses
  on schema version ≠ 3, namespace ≠ `andirit-occurrence-facts/3`, or identity
  generation ≠ 3, and on occurrence units without a manifest.
- Writable open default options: `Create=true`, `EnableWal = true`
  (`LatticeDbStoreOptions.EnableWal ?? defaults.EnableWal`).
- Framework resolution: packs root derived from
  `RuntimeEnvironment.GetRuntimeDirectory()` with a `DOTNET_ROOT` fallback;
  supported TFMs `net8.0`, `net9.0`, `net10.0`, `netstandard2.1`; highest
  installed patch per family with a non-empty `ref/<tfm>`;
  `VerifyFrameworkList` requires every `Type="Managed"` manifest entry to exist.