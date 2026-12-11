# D-LI001 — Baseline admission and documentation inventory

**Commission:** ANDIRIT-LANGUAGE-INTELLIGENCE-01 — Amendment 01
**Branch:** `commission/language-intelligence-01` (isolated commission branch)
**Inspected commit:** `9f64fe7` (canonical checkout `D:/projects/Andirit`, single worktree, `main` parent)
**Inspection date:** 2026-12-10
**Released package version:** `0.2.0-preview.9` (tag `v0.2.0-preview.9`, eight packages, `net10.0`)

## 1. Baseline admission

The documentation baseline is admitted against the commit and release above.
All capability statements in this commission are bound to that baseline. The
catalogue (`docs/language-feature-matrix.md`) retains its own recorded
implementation baseline revisions; they are historical audit anchors, not the
current release statement, and are preserved unchanged.

Repository-current versus published distinction used throughout:

| Evidence class | Meaning |
| --- | --- |
| Released | Present at tag `v0.2.0-preview.9` and published to the public feed. |
| Repository-current | Present on `main`/`commission/...` but later than the released tag, or accepted-with-qualifications without a documented release entry. |
| Unreleased-future | Documented direction only; not implemented. |

## 2. Inspected documentation inventory

| Document | Role | Disposition in this commission |
| --- | --- | --- |
| `README.md` | Public overview, install, packages | Updated (D-LI002, D-LI003, D-LI004 links) |
| `docs/language-feature-matrix.md` | Canonical feature catalogue (46 features, 4 dimensions) | Amended, not rewritten (D-LI010) |
| `docs/language-support-roadmap.md` | Approved language phases | Unchanged; linked from profiles |
| `docs/agent-code-intelligence-roadmap.md` | Candidate agent capabilities (CI/DI/RF/TI/DF) | Unchanged; input to improvement backlog |
| `docs/verse-structural-profile.md` | Verse canonical profile | Consolidated into `docs/languages/verse.md`; old page becomes a pointer |
| `docs/verse-structural-coverage.csv` | Verse construct inventory CV01–CV26 | Unchanged; referenced from the Verse profile |
| `docs/evidence-quality-and-provider-strategy.md` | Accepted evidence/provider ADR | Unchanged; evidence semantics source |
| `docs/ecmascript-symbol-identity.md` | ECMAScript identity policy | Unchanged; referenced from TS/JS profiles |
| `docs/ecmascript-module-resolution.md` | EC-6B resolver policy and consumer limits | Unchanged; referenced from TS/JS profiles |
| `docs/consumer-guidance-qualified-name-lookup.md` | Exact lookup consumer guide | Unchanged; referenced from profiles |
| `docs/runtime-guide.md` | Runtime/integration guide | Unchanged; referenced |
| `docs/decisions/ec6c-owner-acceptance.md`, `ec6b-owner-acceptance.md`, `ec6d-owner-02-acceptance.md`, `ec5-closure.md` | Qualification closures | Unchanged (preserved evidence) |
| `docs/implementation/ec6d-impl-01/*` | EC-6D implementation/fact inventory | Unchanged; primary TS interface-impact evidence |
| `docs/reviews/ANDIRIT-CI1A-S2.5-RELEASE-RECOVERY-01.md` | Public-feed release qualification | Unchanged; release evidence |
| `CHANGELOG.md` | Release notes | Unchanged (release history preserved) |
| `ROADMAP.md` | Project roadmap, non-goals (MCP) | Unchanged; MCP classification source |

## 3. Inspected implementation and test evidence (targeted, not exhaustive)

| Area | Implementation anchors | Test/qualification anchors |
| --- | --- | --- |
| C# | `src/Andirit.CSharp/CSharpCodeGraphPlugin*.cs`, `CSharpProjectDiscovery.cs`, `VerifiedCSharp*.cs` | `tests/Andirit.CSharp.Tests/*` (CS-D/CS-R/CS-P anchors in the catalogue) |
| TypeScript/JavaScript | `src/Andirit.TreeSitter/EcmaScriptExtractionProfile.cs`, `EcmaScriptExportGraphPublisher.cs`, `EcmaScriptInterfaceFacts.cs`, `TreeSitterModuleResolution.cs`, `TreeSitterGrammarRegistry.cs` | `tests/Andirit.TreeSitter.Tests/*` (EC-D/I/H/M/C/F/5/6B/6C anchors; EC6D-QUAL-02 report) |
| Elixir | `src/Andirit.TreeSitter/ElixirExtractionProfile.cs`, `TreeSitterElixirPlugin.cs` | `tests/Andirit.TreeSitter.Tests/TreeSitterElixirPluginTests.cs` (EL-D/EL-I) |
| Verse | `src/Andirit.Verse/*` (plugin, lexer, parser, projection, identity) | `tests/Andirit.Verse.Tests/VerseGraphTests.cs`; ANDIRIT-VERSE-QUAL-02 disposition A |
| Runtime | `src/Andirit/*` (query service, traversal presets, interface impact V1, occurrence reader, planner, lifecycle) | `tests/Andirit.Tests`, `tests/Andirit.LatticeDb.Tests`, `tests/Andirit.Refresh.Tests` |
| Capability declarations | `CodeGraphCapabilities` per plugin (see each language profile) | `TreeSitterCapabilityContractTests` (advertised flags bound to produced coverage) |

## 4. Findings recorded during baseline inspection

1. **EC-6D is implemented and accepted but is absent from the feature
   catalogue.** `EcmaScriptInterfaceFacts.cs` and `InterfaceImpactQueryV1.cs`
   exist, EC6D-OWNER-02 accepted the implementation with qualifications, and the
   files are present at tag `v0.2.0-preview.9` (verified with `git ls-tree`).
   `CHANGELOG.md` contains no `0.2.0-preview.9` entry for EC-6D. Classification:
   repository-current and tag-present; release documentation coverage gap.
2. **Catalogue baseline label.** The catalogue records its 2026-10-21 audit
   baseline; this commission binds a current-baseline label rather than altering
   those audit anchors.
3. **No competing sources of truth were created.** Existing qualification
   records, decision documents and the coverage CSV are referenced, not copied
   or superseded, except the Verse profile page which becomes a pointer to the
   consolidated `docs/languages/verse.md`.

## 5. Out-of-scope confirmations

No production source, provider implementation, package version, runtime
behaviour, dependency or public API was modified by this inspection. No build,
full test, mutation or benchmark campaign was executed (commission scope:
targeted inspection only).