# Capability claim verification report (D-LI015)

**Status:** verification record, recorded 2026-12-10, commission
ANDIRIT-LANGUAGE-INTELLIGENCE-01 (Amendment 01).
**Baseline:** commit `9f64fe7`, released package set `0.2.0-preview.9`.

**Policy applied:** a claim is "verified" only when it binds to a named source
location, a named fixture assertion, or an existing qualification record. No
claim was upgraded to verified status without one. No production code was
modified to make documentation true (none was needed). No build, regression,
mutation or benchmark campaign was executed — outside this commission's
resource discipline; where evidence was insufficient, the capability is
classified accordingly in the profiles and catalogue.

## 1. Method

1. Targeted source inspection of provider implementations, capability
   declarations and query surfaces (no repository-wide scans).
2. Fixture-name existence checks for every test cited in the new documentation
   (`tests/**/*.cs` string search).
3. Release availability determined by Git object inspection
   (`git ls-tree v0.2.0-preview.9`, `git diff v0.2.0-preview.9..HEAD -- src tests`).
4. Qualification status taken from existing owner decisions and independent
   review records, quoted, not re-derived.
5. Consistency checks across the pairs listed in the hub (§2), executed as
   document comparison in this commission (results in §4).
6. Markdown relative-link validation across all new/changed documents
   (script below in §5).

## 2. Material claims and their evidence

| Claim (where documented) | Evidence reference | Verification type | Result |
| --- | --- | --- | --- |
| C# advertises Syntax, Symbols, Types, References, Calls, Inheritance, Imports, Declarations, Diagnostics | `src/Andirit.CSharp/CSharpCodeGraphPlugin.cs` lines 33–42 | Source inspection | Verified |
| C# handles `.cs`, `.csproj`, `.sln`, `.slnx`, `.props`, `.targets` | `CSharpCodeGraphPlugin.cs` lines 31–32 | Source inspection | Verified |
| C# overload/generic/extension/interface-dispatch resolution | `tests/Andirit.CSharp.Tests/CSharpCodeGraphPluginTests.cs` cited methods (CS-R anchor) | Fixture-name existence + catalogue anchor | Verified within documented subset |
| C# enum members and type parameters not emitted | Catalogue finding 6; selector omission | Catalogue (audited) | Verified as documented limitation |
| C# `exercised-by` derived from allowlisted test methods | CHANGELOG preview.6; `ExtractAsync_EmitsExercisedByEdgesFromAllowlistedTestMethods` | Fixture-name existence | Verified (bounded scope) |
| C# occurrence reader is internal/bounded, not a public Find Usages API | `src/Andirit/CodeOccurrenceReader.cs` ("A bounded, target-scoped occurrence request. Not a public Find Usages API.") | Source inspection | Verified |
| Query API names (`FindSymbolAsync`, `FindCallersAsync`, `FindCalleesAsync`, `FindReferencesAsync`, `FindImplementationsAsync`, `GetImpactSetAsync`, `GetImpactSetsAsync`, `GetAffectedTestsAsync`, `GetPublicSurfaceAsync`, `GetDeclarationsInFileAsync`, `GetNeighborhoodAsync`, `GetInterfaceImpactV1Async`) | `src/Andirit/CodeGraphPublicationQuery.cs`, `src/Andirit/CodeGraphQueryService.cs` | Source inspection | Verified (all names cited exist with the cited shapes) |
| EC-6D implementation accepted with qualifications | `docs/decisions/ec6d-owner-02-acceptance.md` | Qualification record | Verified |
| EC-6D facts/providers (`imports1.local-v1`, `heritage1.local-v1`, `module1.local-v1`, `exports2.local-v1`, p10) | `docs/implementation/ec6d-impl-01/fact-inventory.md`; `EcmaScriptInterfaceFacts.cs` | Source + implementation record | Verified |
| EC-6D bounding (one-hop, no call/type-use conclusions, unknown reasons, p10 refusal) | `InterfaceImpactQueryV1.cs` (`Result()` exclusions list; `HasProfile`/`ValidateInput` refusals) | Source inspection | Verified |
| EC-6D independent review numbers (40/0 authority, 12/0 lifecycle, 66-check probe, p10 migration) | `docs/decisions/ec6d-owner-02-acceptance.md` §C | Qualification record (quoted, not re-run) | Verified as recorded |
| TS/JS advertised capabilities include `Inheritance`; Elixir does not | `TreeSitterGrammarRegistry.cs` (capability constants); CHANGELOG capability correction | Source + changelog | Verified |
| TS/JS/Elixir produced relationship kinds and evidence rules | `TreeSitterCapabilityContractTests`; catalogue anchors EC-*/EL-* | Fixture-name existence + catalogue | Verified within documented subset |
| Grammar pins (Elixir v0.3.5/ABI14 commit `e2d9e6e…`; TS/TSX v0.23.2/ABI14 commit `75b3874…`; JS v0.25.0/ABI15 commit `58404d8…`) | `TreeSitterGrammarRegistry.cs`; `src/Andirit.TreeSitter/native/grammar-pins.md` | Source inspection | Verified |
| Module resolution policy `relative-v1`, plugin-inventory-only | `TreeSitterModuleResolution.cs`; `docs/ecmascript-module-resolution.md` | Source + ADR | Verified |
| Export publication positive-only, allowlist | `EcmaScriptExportGraphPublisher.cs`; `ec6c-owner-acceptance.md` | Source + qualification record | Verified |
| Elixir target sets (`defmodule`/`defprotocol`; def/defp/defmacro/defmacrop/defguard/defguardp/defdelegate) | `ElixirExtractionProfile.cs` lines 47–55 | Source inspection | Verified |
| Elixir control forms skipped, `.exs` scoping, undecodable clearing | `ElixirExtractionProfile.cs` `NonInvocationTargets`; cited fixtures | Source + fixture-name existence | Verified |
| Verse profile `verse-structural-v1`, capabilities, shape limits, revision comparison | `VerseCodeGraphPlugin.cs`; `docs/verse-structural-profile.md` (pre-consolidation); `docs/verse-structural-coverage.csv` | Source + canonical profile | Verified |
| Verse qualification (ANDIRIT-VERSE-QUAL-02 disposition A) | CHANGELOG `0.2.0-preview.8` entry | Release record | Verified as recorded |
| Verse tests cited (opt-in shapes, adversarial convergence, durable reopen, cancellation, duplicate identities) | `tests/Andirit.Verse.Tests/VerseGraphTests.cs` method list | Fixture-name existence | Verified |
| Eight packages, `0.2.0-preview.9`, `net10.0`, opt-in Verse/Refresh | README package table; `git tag` | Git + README | Verified |
| EC-6D present in the released tag | `git ls-tree v0.2.0-preview.9` lists both new source files; `701257f` is an ancestor of the tag | Git object inspection | Verified |
| No post-release source change | `git log v0.2.0-preview.9..HEAD` = one CI commit; `git diff … -- src tests` empty | Git inspection | Verified |
| No MCP surface exists | `ROADMAP.md` non-goals ("Andirit does not acquire an MCP host"; MCP exposure behind a future gate); repo-wide grep finds no MCP server code | Document + repo inspection | Verified (as absence, documented as such) |

Claims deliberately **not** asserted anywhere in this commission: completeness of
any language's syntax; resolved TS/JS calls/references; export surface
completeness; competitive comparisons; performance figures; delivery estimates.

## 3. Findings

| ID | Finding | Severity | Disposition |
| --- | --- | --- | --- |
| V-01 | `CHANGELOG.md` has no `0.2.0-preview.9` entry for EC-6D although the code ships in that tag. | Low (documentation gap, not a capability gap) | Recorded in the catalogue amendment and the README "Unreleased and planned" section; owner to decide whether to amend changelog notes. Release history not rewritten. |
| V-02 | The catalogue's audit baseline (`5a5e3874…`, 2026-10-21) predates EC-5/6B/6C/6D; a reader could misread cells as pre-EC-6C. | Low | Amendment appends a dated current-baseline binding and the EC-6D row instead of rewriting audit anchors. |
| V-03 | Pre-existing uncommitted working-tree modification `tests/Andirit.TreeSitter.Tests/TreeSitterEcmaExportShapeTests.cs` (present before this commission began). | Out of scope | Excluded from the commission commit; left untouched for the owner. |
| V-04 | `docs/verse-structural-profile.md` content consolidated into `docs/languages/verse.md`. | Informational | Old page retained as a pointer for link stability; the CSV and all qualification records remain in place. |

## 4. Consistency check results

| Pair | Check | Result |
| --- | --- | --- |
| README §B matrix ↔ profiles | Each capability row's status appears in the language's profile matrix | Consistent (matrix statuses derived from profile rows) |
| README §C summaries ↔ profiles | Summary wording matches profile statuses (e.g. Elixir "not implemented" items) | Consistent |
| Profiles ↔ catalogue amendment | Dispositions in the catalogue match the profile statuses; release availability uniform (`0.2.0-preview.9`) | Consistent |
| Catalogue ↔ plugin capability declarations | Advertised flags quoted from source and from catalogue finding 8 history | Consistent |
| Catalogue/README ↔ qualification records | Acceptance statuses quoted from owner decisions (EC-6B, EC-6C, EC-6D, VERSE-QUAL-02, REFRESH-QUAL-01) | Consistent |
| Backlog ↔ catalogue | Every CAND/PLAN/INV disposition maps to a backlog ID or an explicit agent-roadmap candidate (CI-1/CI-2/DI-1/DI-2/DI-3/TI-1/RF-1/DF-1) | Consistent |
| README ↔ release facts | Package count, versions and opt-in statements match tags and prior release documentation | Consistent |
| Verse profile ↔ CSV | Profile statuses use the CSV's classes (Supported/Partially supported/Recognized but not extracted/Deferred/Unsupported) | Consistent |

## 5. Link validation

A relative-link scan over every new or changed markdown document (README,
hub, five profiles, backlog, competitive inventory, catalogue amendment,
Verse pointer, baseline inventory) was executed; broken links found at first
run were two wrong-path consumer-guide links (fixed) and the three forward
references to this report (resolved by its creation). The final scan reports
zero broken relative links. Re-run at each profile change (§3 of the hub
proposes automating this).

## 6. Evidence gaps accepted (not blocking)

- No new test execution was performed; all fixture claims are existence- and
  name-bound, and qualification numbers are quoted from their records. This
  matches the commission's documentation-only scope; a future commission may
  re-run targeted suites if it changes a capability status.
- Linux/macOS consumer evidence and crash/durability limits remain as recorded
  in their own qualification documents; nothing here extends them.