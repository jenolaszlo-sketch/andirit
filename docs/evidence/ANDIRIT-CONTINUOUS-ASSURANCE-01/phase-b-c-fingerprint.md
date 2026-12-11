# Phases B/C — Semantic fingerprint design and qualification (D-CA04–D-CA09)

**Commission:** ANDIRIT-CONTINUOUS-ASSURANCE-01 · **Recorded:** 2026-12-11.

## D-CA04 — Existing fingerprint field and dependency analysis

**Implementation (single site, test-only):** `PreExportSemanticFingerprint` in
`tests/Andirit.TreeSitter.Tests/TreeSitterEcmaExportShapeTests.cs`. The
predecessor's `PreExportGraphFingerprint` serialized and hashed:

- `Nodes` (excluding `CodeNodeKinds.Export`) — id, kind, name, qualified name,
  symbol id, properties
- `Declarations` — id, symbol id, symbol node, location, properties
- `Edges` (excluding `Exports` edges and `ec6d.data`-carrying edges) — id,
  source, target, kind, **evidence**, properties

**Identity categories in the serialized payload:**

| Category | Carried by | Coupling |
| --- | --- | --- |
| Structural graph semantics | node/declaration/edge identity, kinds, names, properties, locations | intended |
| Fact vocabulary & relationship semantics | edge kinds, graph topology | intended |
| Provider identity | `CodeEvidence.Provider` (e.g. `penghou.hetu.tree-sitter.typescript`) | intended |
| Provider semantic contract identity | `CodeEvidence.ProviderVersion` suffix: `{grammar}.v{x}.abi{n}` / `.rem1.p{rev}` / `resolver{n}.{policy}` / `exports1.local-v1` | intended |
| **Package distribution version** | `CodeEvidence.ProviderVersion` **prefix** before the first `+` (e.g. `0.2.0-preview.9`) | **defect (CB-R01)** |
| Build/publication provenance | same prefix; `CodeFactOrigin` is not in the payload | partial (prefix only) |

**Coupling mechanism verified independently:** provider versions are composed by
`TreeSitterTypeScriptPlugin` as
`$"{TreeSitterPluginSupport.PackageVersion(...)}+{GrammarVersion}.abi{AbiVersion}.rem1.p{ProfileRevision}"`,
by `EcmaScriptModuleResolver` as `$"{packageVersion}+resolver{Revision}.{Policy}"`,
and by `EcmaScriptExportGraphPublisher` as `$"{packageVersion}+{ProviderRevision}"`.
`TreeSitterPluginSupport.PackageVersion` reads
`AssemblyInformationalVersionAttribute` and strips build metadata — i.e. the
`+`-prefix is precisely the distribution identity.

**Other regression fingerprints:** a repository-wide scan for hardcoded 64-hex
pins in test assertions found **exactly two** — the two in this test. No other
fingerprint consumer exhibits the coupling, so the defect scope is closed and no
unrelated consumer was touched.

## D-CA05 — Semantic fingerprint contract

| Identity category | Required behaviour | Implemented as |
| --- | --- | --- |
| Structural semantic identity | Changes when relevant graph semantics change | all node/declaration/edge content hashed |
| Fact vocabulary and relationship semantics | Changes when relevant facts/relationships change | edge kinds and endpoints hashed |
| Provider identity | Changes when the provider identity changes | `CodeEvidence.Provider` hashed |
| Provider semantic contract identity | Changes when grammar/ABI/resolver/extraction-profile revisions change | the `+`-suffix of `ProviderVersion` is hashed (`SemanticContractComponent`) |
| Distribution identity | Changes when package/build identity changes, **without** invalidating the semantic pin | the `+`-prefix is projected out and asserted separately |

Additional contract properties:

- **Canonical ordering:** nodes, declarations and edges are ordered by their
  content-addressed identifier before serialization, so admission/emission order
  cannot change the fingerprint while any content change still does.
- **Determinism:** content is hashed as UTF-8 JSON via System.Text.Json with
  ordinal ordering; property dictionaries are already `SortedDictionary`
  (ordinal), so no ordering ambiguity remains.
- **Provenance preservation:** the assertion block additionally proves that each
  retained edge still records its provider identity and a distribution-qualified
  version whose prefix equals the current package version — distribution
  provenance is asserted, not dropped.

## D-CA06 — Corrective implementation and justification

**Change scope: test infrastructure only.** No production source, public API or
serialization contract was modified. The effective provider versions remain on
production graph facts exactly as before; only the test's *projection* changed.

Rejected alternatives (with reasons):

- Removing effective provider versions from production facts — would weaken
  production provenance and the publication/invalidation contract; withheld.
- Introducing a public fingerprint API in production — testing convenience must
  not expand the public surface; withheld.
- Normalizing arbitrary differences — would suppress genuine semantic changes;
  refused.

## D-CA07 — Release-version invariance evidence

Same source revision, same test, three distinct package versions:

| Package version | Result |
| --- | --- |
| `0.2.0-preview.8` | pass (7/7 fingerprint tests) |
| `0.2.0-preview.9` (current release) | pass (7/7) |
| `9.9.9-qualification.never.published` (synthetic, never published or tagged) | pass (7/7) |

The semantic pins are therefore distribution-invariant. The baseline test
simultaneously proves the pins are *not* vacuous: they assert concrete values.

## D-CA08 — Semantic sensitivity negative-control evidence

Six permanent controls were added to the test suite (they fail if the projection
becomes permissive). Each changes one dimension and requires a changed
fingerprint:

| Control | Mutated dimension | Result |
| --- | --- | --- |
| `SemanticFingerprintDetectsAddedSymbol` | added symbol/file | detects (fingerprint differs) |
| `SemanticFingerprintDetectsChangedFactKind` | class vs interface (fact kind) | detects |
| `SemanticFingerprintDetectsChangedRelationship` | import edge removed | detects |
| `SemanticFingerprintDetectsChangedProviderContractIdentity` | extraction-profile revision `.pN` and resolver policy `relative-v1` bumped | detects |
| `SemanticFingerprintIsInvariantToHarmlessSourceAdmissionOrder` | source file admission order swapped | invariant (passes equality) |
| `SemanticFingerprintProjectionLeavesDistributionComponentOut` | distribution prefix rewritten to `9.9.9-never-published+…` | invariant, and the distribution prefix is asserted present on production facts |

These controls use in-memory fixtures; no canonical production source was
contaminated. A control proving that the normalization is not excessively
permissive is the pair (contract bump detects / distribution prefix does not).

## D-CA09 — Cross-platform fingerprint qualification

| Platform | Mechanism | Result |
| --- | --- | --- |
| Windows (local, this commission) | `dotnet test` at three package versions | pass — identical values at all three versions |
| Linux (WSL2 Ubuntu, dotnet 10.0.114) | `dotnet test` at the current version | pass — recorded below |
| Windows + Ubuntu + macOS | hosted `ci` | to be recorded in Phase G receipts |

WSL2 detail: the same assertions pass; LF-canonical hashing means Windows CRLF
and Linux LF checkouts produce identical pins.

**Gates G-CA02, G-CA03, G-CA04, G-CA05, G-CA06, G-CA07: PASS.**