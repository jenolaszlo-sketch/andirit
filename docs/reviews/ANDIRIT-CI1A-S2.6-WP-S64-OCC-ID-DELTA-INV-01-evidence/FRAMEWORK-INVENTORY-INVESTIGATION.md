# FRAMEWORK-INVENTORY-INVESTIGATION — INV-02

**Question.** Can incomplete framework-inventory consumption undermine the
correctness of the declared framework reference context or its identity?

**Actual requirement (per the commission).** The effective reference context
must be correctly derived, sufficiently validated, deterministically identified,
and incapable of silently accepting a materially inconsistent framework
installation.

## 1. Contract and implementation investigation

### 1.1 Resolution pipeline (candidate `f8c8a289`)

1. Target-framework declaration/normalization: `FrameworkReferenceResolver.Resolve`
   trims and requires membership in `net8.0, net9.0, net10.0, netstandard2.1`
   (else `UnsupportedTargetFramework:<tfm>`); empty → `MissingTargetFramework`.
2. Reference-pack discovery: `PacksRoot()` = `../../../packs` relative to
   `RuntimeEnvironment.GetRuntimeDirectory()`, falling back to
   `DOTNET_ROOT/packs` only if the first does not exist; family =
   `NETStandard.Library.Ref` (netstandard*) else `Microsoft.NETCore.App.Ref`.
3. Pack version selection: highest installed `major.minor` match, tie-broken by
   directory ordinal, whose `ref/<tfm>` directory exists and contains at least
   one managed assembly.
4. Inventory parsing: `data/FrameworkList.xml`; only `Type="Managed"` entries are
   considered.
5. Assembly enumeration/filtering: `*.dll` in `ref/<tfm>` (top directory only),
   filtered by `IsManagedAssembly` (PE with assembly metadata), sorted ordinal
   by path.
6. Reference assembly loading: `VerifiedMetadataReference.Capture` reads the
   file into memory (128 MiB bound), computes `refctx1|<name>|<version>|<culture>|
   <public-key-token>|sha256:<file>` (content-bound, path-free), and runs the
   bounded Q-F3 structural name/signature validation.
7. Effective compiler references: the Roslyn `PortableExecutableReference`s,
   ordered by identity, ordinal.
8. Identity derivation: `FrameworkReferenceSet.ReferenceSetHash` = SHA-256 over
   the joined identities; the compilation descriptor `compctx3` hashes contract
   version, repository/project/assembly identity, metadata identity, module,
   options, sources, and the reference identity strings.
9. Persistent compatibility identity: occurrence-store schema/namespace/
   generation 3 (INV-01) — unchanged by this investigation.

### 1.2 The inventory-consumption finding, made precise

`VerifyFrameworkList` requires **every** `Type="Managed"` manifest entry to
**exist** (`missing listed assembly` refusal), but it never requires the
inventory to be **fully consumed**: after removing the names of listed files
from the set of files found in `ref/<tfm>`, the leftover set is discarded
(code comment documents this as deliberate). Consequences:

- Removing **any** listed assembly (consumed or not) → refused.
- Files present but **not listed** are silently included as references.

### 1.3 Method

Isolated pack copies were used at all times; the machine-wide installation was
never modified. The production resolver/compiler path was exercised through a
harness whose assembly name matches the production `InternalsVisibleTo`
(`Andirit.CSharp.Tests`), published in two forms: a framework-dependent build
(baseline against the real packs) and a self-contained build whose
`GetRuntimeDirectory()` makes the resolver derive packs root
`D:\opencode\s64-delta-inv\packs` (isolated copies of `ref/` + `data/FrameworkList.xml`
per family). Fixture assemblies were compiled in-proc with Roslyn against the
netstandard2.1 closure (read-only use of the real pack). Expected outcomes were
derived from the implementation contract before running. Raw logs:
`logs/framework/` (56 files); results: `machine-readable/fw-results.json`.

## 2. Results

Baseline (real packs, independently reproduced): net8.0 = 163 refs,
net9.0 = 164, net10.0 = 167 (ReferenceSetHash
`9973286b42c11decd9ef2bd4111e72067cb67d9f227160bd6ed4fd3969a63c82`),
netstandard2.1 = 121; `netstandard2.1` with `System.Half`/`System.Range` refused
(`FrameworkReferenceErrors:…CS0234`); `netstandard2.0`, `net6.0`,
`net10.0-windows` refused (`UnsupportedTargetFramework:…`). These counts and the
net10.0 hash match the R2 qualification's recorded matrix — the harness is
cross-validated against the sealed evidence.

| Case | Variation | Result |
|---|---|---|
| F-01 | Unmodified isolated copy | Resolved for all four TFMs; **reference set hashes and descriptor digests identical to the real packs** (content-bound, path-independent). Reference counts 163/164/167/121. |
| F-02/F-03 | Removal of a listed assembly (unused `Microsoft.Win32.Registry.dll`) | **Refused**: `InvalidReferencePack:net10.0; missing listed assembly ref/net10.0/Microsoft.Win32.Registry.dll`. No silent omission; consumption is irrelevant to detection. |
| F-04/F-09 | Added unlisted valid assembly `Probe.Marker.dll` | **Accepted**: 168 references, ReferenceSetHash changed. A probe source using `Probe.Marker.Only.Tag` **compiled** — the unlisted assembly entered the effective compilation context. No refusal. |
| F-05 | Substituted `System.Collections.dll` file with a different valid assembly (same file name) | **Accepted**: 168 references, hash and descriptor changed; identity honestly reflects the substituted content. |
| F-06 | Substituted `System.Runtime.dll` with the net8.0 pack's assembly | **Accepted**: hash/descriptor changed; no refusal. |
| F-07 | Same assembly name (`System.Collections`), different content/API surface | **Accepted**: hash/descriptor changed; compilation of a probe that does not use the replaced types still completes — semantic divergence is observable only through identity change or by using the affected types. |
| F-08 | Inventory entry `ref/net10.0/Ghost.Assembly.dll` with no file | **Refused**: `missing listed assembly`. |
| F-10 | FrameworkList.xml truncated mid-element | **Refused**: `malformed FrameworkList.xml`. |
| F-10b | FrameworkList.xml removed | **Refused**: `missing data/FrameworkList.xml`. |
| F-11 | FrameworkList.xml File order shuffled | Same ReferenceSetHash and descriptor digest as the ordered manifest — **deterministic, order-independent**. |
| F-12 | Two files with the same assembly identity (`Dup.Identity` 1.0.0.0), different content | **Accepted**: both captured (169 references); identities differ only in the content SHA-256; descriptor includes both; no identity collision. Potential Roslyn-level ambiguity is visible only in diagnostics (a warning), not in identity. |

Multi-patch boundary probe (targeted, bounded): with both `10.0.12` and a
higher `10.0.20` present, the resolver selected **10.0.20** and produced the
identical ReferenceSetHash — highest-patch selection is deterministic.

Refusal non-mutation: every refusal occurred before any Andirit persistent
state exists; the resolver only reads pack files; the isolated pack contents
are byte-identical before/after each run (no writes).

## 3. Required invariants — determinations

1. **Required references can be absent without detection?** No. Every
   `Type="Managed"` manifest entry must exist; removal of any listed assembly
   is refused (F-02/F-03/F-08). (Caveat: "required" is defined by the pack's own
   manifest; a manifest that omits an entry makes that file "extra" rather than
   missing — F-04/F-09.)
2. **Unexpected references can silently enter the effective compilation
   context?** Mechanically yes (F-04/F-09: the marker probe compiled against an
   unlisted assembly). In identity terms no: every addition/substitution changes
   the content-bound `refctx1` identities, the reference-set hash and the
   `compctx3` descriptor (F-04/F-05/F-06/F-07). The context cannot change
   without its identity changing.
3. **Materially different effective contexts can produce identical
   identities?** No. Identity binds assembly name, version, culture, public-key
   token and the file's SHA-256; all substitution/addition cases produced
   distinct hashes and digests. F-12's duplicate identity is content-
   distinguished, not collapsed.
4. **Equivalent effective contexts remain deterministically identified?** Yes —
   same content at a different path (F-01: isolated copy vs real packs) and
   different manifest ordering (F-11) yield identical identities.
5. **Invalid or inconsistent reference packs can be accepted as valid
   representations of the declared framework?** Structurally invalid packs
   (missing listed file, malformed/missing manifest) are refused (F-02/F-03/F-08/
   F-10/F-10b). *Semantically* inconsistent packs — extra unlisted assemblies
   (F-04/F-09), substituted file content (F-05/F-06/F-07), duplicate identities
   (F-12) — are **accepted**, with identities honestly reflecting the tampered
   content. This is a documented design decision (resolver comment), and it
   means pack-content integrity rests on filesystem trust of the installation
   (Microsoft-signed SDK packs), not on resolver-level authenticity checks.
6. **Refusal preserves the non-mutation guarantees?** Yes — no writes in any
   case; refusals carry actionable diagnostics.

## 4. INV-02 adjudication

**SUPPORTED WITH QUALIFICATIONS.**

- The reference context is correctly derived, deterministically identified, and
  incapable of *silently* accepting a materially inconsistent installation in
  the identity sense: any material difference changes the effective identities.
- Qualification **Q-FW-1**: pack-content integrity (extra unlisted assemblies,
  substituted files, duplicate identities) is accepted without refusal; the
  installed packs must be trusted at the filesystem level. The supported scope
  is an unmodified, Microsoft-signed pack installation; resolver-level
  enforcement of manifest completeness for *extra* files is a hardening option,
  not a correctness defect, because identity change makes any divergence
  observable.
- Qualification **Q-FW-2** (carried from the baseline): framework inventory
  membership does not imply consumption; that asymmetry is intentional and
  harmless *provided* Q-FW-1 holds, because presence of every listed assembly is
  enforced and identity is content-bound.
- Qualification **Q-FW-3** (single installed patch per family — now partially
  exercised): highest-patch selection verified with a synthetic higher patch
  (10.0.20 > 10.0.12, deterministic, identical content hash). Multi-patch
  selection among packs with *differing contents* remains outside the
  empirically exercised matrix; the selection rule itself is proven.