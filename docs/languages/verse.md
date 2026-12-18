# Verse language profile

**Status:** current capability profile, recorded 2026-12-10.
**Baseline:** commit `9f64fe7`, released package `Andirit.Verse` `0.2.0-preview.10`
(experimental, opt-in edition).

This page consolidates the standalone
[Verse structural profile](../verse-structural-profile.md) and the
[construct inventory CSV](../verse-structural-coverage.csv). The CSV remains the
canonical per-construct record; this page adds the standard language-profile
structure and supersedes the prose of the old page, which now points here.
`Andirit.Verse` is independently developed and is not affiliated with or
endorsed by Epic Games.

## 1. Overview

`VerseCodeGraphPlugin` (plugin ID `andirit.verse.structural`, language `verse`,
version `1.0.0`) is an opt-in managed frontend for local `.verse` files. It
implements the fixed `verse-structural-v1` profile: declarations, containment,
written imports, name-based invocation evidence, source mentions, diagnostics
and revision comparison. It is **not** a resolved semantic call graph, not
general semantic reference resolution, not compiler-equivalent validation and
not gameplay-behaviour analysis. Normal indexing opens only the source streams
admitted by your repository provider; the default host stays language-neutral.

## 2. Installation and configuration

```sh
dotnet add package Andirit --version 0.2.0-preview.10
dotnet add package Andirit.Verse --version 0.2.0-preview.10
```

```csharp
await using var host = new AndiritHostBuilder()
    .AddVerse()      // requires `using Andirit.Verse;`
    .Build();
```

Consumers that do not install `Andirit.Verse` never acquire it. There is no
native dependency; the lexer, parser and projection are managed code in the
package.

## 3. Provider architecture and analysis approach

1. **Lexer** (`VerseLexer.cs`): UTF-8 aware tokenization; ordinate
   one-based UTF-16 inclusive-start/exclusive-end locations; LF and CRLF parse
   equivalently; comments and interpolation are bounded.
2. **Parser** (`VerseParser.cs`): a bounded, admitted-grammar descent parser â€”
   indented and braced forms, written specifiers, complete parenthesized
   argument lists for admitted invocation forms.
3. **Projection** (`VerseGraphProjection.cs`): maps admitted declarations to
   graph nodes with `verse-declaration-site` physical rows, containment,
   `imports`, `invokes-name` and `verse-mentions-name` evidence; ambiguity is
   retained and reported.
4. **Identity** (`VerseIdentity.cs`): directory modules are the
   repository-local scope; explicit modules are distinct from directory modules;
   duplicate/uncertain declarations keep physical rows without stable symbol
   identity.
5. **Publication**: one atomically replaced Verse scope unit; every changed run
   recomputes the whole Verse projection; failures/cancellation abort the
   replacement and the prior publication keeps its snapshot and freshness.

## 4. Supported file types

`.verse` (ordinal-ignore-case suffix), excluding `.digest.verse`. Generated
digest files are excluded by the file matcher.

## 5. Comprehensive capability matrix

Legend â€” **S**upported (structurally) Â· **P**artially supported Â·
**R**ecognized but not extracted Â· **D**eferred Â· **U**nsupported.
Evidence: all emitted facts are **St**ructural unless stated.

This table is generated from the canonical capability registry (capability-registry.json, schema 1.0.0) by dotnet run --project tools/Andirit.LanguageRegistry -- generate. Do not hand-edit it; edit the registry and regenerate. Legend â€” support: **S**upported within documented scope Â· **P**artially supported Â· **N**ot implemented Â· **C**ontext-dependent Â· **NA** not applicable Â· **U**nassessed. Evidence: **St**ructural, **R**esolved, **D**erived, **I**nferred, recorded independently of support.
<!-- registry:begin feature-matrix -->

**Common capabilities** (full legend and cross-language matrix: [README section B](../../README.md#b-common-language-capability-matrix)):

| Capability | Support | Evidence | Extent and limitations |
| --- | --- | --- | --- |
| Source discovery (`source-discovery`) | S (supported within documented scope) | St | Ordinal-ignore-case .verse suffix excluding .digest.verse; admitted root and provider scope. |
| Declaration discovery (`declaration-discovery`) | P (partial) | St | Admitted modules, classes, interfaces, structs/enums containers, functions and typed fields. Limitations: bounded admitted grammar; enumerators, parametric forms and anonymous scopes excluded. |
| Symbol identity (`symbol-identity`) | P (partial) | St | Directory modules and explicit modules as scope; duplicate/uncertain declarations keep physical rows with ambiguity reported. Limitations: stable lookup limited to uniquely established buckets; overload candidates unkeyed. |
| Qualified symbol lookup (`qualified-lookup`) | C (context-dependent) | St | Exact lookup for uniquely established declaration buckets. Limitations: ambiguous or duplicate declarations are reported, not resolved to one identity. |
| Containment (`containment`) | S (supported within documented scope) | St | Smallest admitted owner with exact source ranges. |
| Invocation discovery (`invocation-discovery`) | S (supported within documented scope) | St | Admitted identifier or dotted callee with complete parenthesized arguments at exact callee ranges. Limitations: no resolved calls; bracket and failure forms recognized but not extracted. |
| Resolved calls (`resolved-calls`) | N (not implemented) | â€” | Out of scope for the bounded profile. |
| Reference discovery and resolution (`reference-resolution`) | N (not implemented) | â€” | verse-mentions-name records written spellings only, not bound references. |
| Import discovery (`import-discovery`) | S (supported within documented scope) | St | Complete written using with absolute admitted path and exact span. Limitations: target unresolved. |
| Module resolution (`module-resolution`) | N (not implemented) | â€” | Written using paths remain unresolved spellings. |
| Export intelligence (`export-intelligence`) | NA (not applicable) | â€” | Verse has no module export construct in the admitted grammar. |
| Type intelligence (`type-intelligence`) | P (partial) | St | Simple written type names and dotted chains published as source mentions. Limitations: no resolved types. |
| Dependency relationships (`dependency-relationships`) | N (not implemented) | â€” | No dependency facts; directory membership is scope, not dependency. |
| Project-level analysis (`project-analysis`) | P (partial) | St | One atomically replaced Verse scope unit per admitted project scope; split independently scoped projects at intake. Limitations: no package authority. |
| Diagnostics (`diagnostics`) | S (supported within documented scope) | St | Diagnostic evidence distinguishes partial or unavailable regions; up to 2,048 retained diagnostic sites. |
| Partial-source handling (`partial-source`) | S (supported within documented scope) | St | Only independently bounded declarations and uses are kept; unsupported regions are diagnosed. |
| Incremental indexing (`incremental-indexing`) | S (supported within documented scope) | St | Every changed run recomputes the whole Verse projection atomically. Limitations: no incremental projection. |
| Impact analysis (`impact-analysis`) | P (partial) | St | Revision comparison over two indexed snapshots (additions/removals/shape changes). Limitations: no rename identity; no semantic impact. |
| MCP query applicability (`mcp-query`) | P (partial) | St | Bounded structural frontend over the MCP surface; coverage is provider-reported and experimental. |

**Catalogue features**:

| Feature | Support | Evidence | Extent and limitations |
| --- | --- | --- | --- |
| Module declaration (`declaration.module`) | S (supported within documented scope) | St | Repository-local directory modules and explicit named modules; no package authority. |
| Class declaration (`declaration.class`) | S (supported within documented scope) | St | Named non-parametric classes with admitted members. Limitations: no hierarchy proof. |
| Struct declaration (`declaration.struct`) | P (partial) | St | Named struct container with supported fields. Limitations: enumerator binding deferred. |
| Interface declaration (`declaration.interface`) | S (supported within documented scope) | St | Named interfaces with admitted function signatures. Limitations: no conformance or dispatch. |
| Enum declaration (`declaration.enum`) | P (partial) | St | Named enum container recognized. Limitations: enumerator binding deferred. |
| Enum member declaration (`declaration.enum-member`) | N (not implemented) | â€” | Enumerators deferred in the profile. |
| Type alias declaration (`declaration.type-alias`) | N (not implemented) | â€” | No alias declarations in the admitted grammar. |
| Callable declaration (`declaration.callable`) | S (supported within documented scope) | St | Admitted nonparametric functions and methods with simple parameters. |
| Field declaration (`declaration.field`) | P (partial) | St | Module and type fields with simple written types and var marker. Limitations: local binders and destructured scope excluded. |
| Property declaration (`declaration.property`) | N (not implemented) | â€” | No property construct distinct from fields. |
| Parameter declaration (`declaration.parameter`) | N (not implemented) | â€” | Parameter lists are not joined into declarations. |
| Nested declaration (`declaration.nested`) | S (supported within documented scope) | St | Explicit module child scopes and admitted nesting. |
| Generic parameter declaration (`declaration.generic-parameter`) | N (not implemented) | â€” | Parametric forms omitted. |
| Anonymous function declaration (`declaration.anonymous-function`) | N (not implemented) | â€” | Anonymous and local scopes unsupported (CV25). |
| Merged declaration (`declaration.merged`) | P (partial) | St | Duplicate declarations retain physical rows with ambiguity reported. Limitations: no merging claim. |
| Containment relationship (`relationship.contains`) | S (supported within documented scope) | St | Smallest admitted owner. |
| Declares relationship (`relationship.declares`) | S (supported within documented scope) | St | Physical verse-declaration-site rows. |
| Inheritance relationship (`relationship.inherits`) | N (not implemented) | â€” | No hierarchy facts in the admitted grammar. |
| Implements relationship (`relationship.implements`) | N (not implemented) | â€” | No conformance or dispatch facts. |
| Module import (`module.import`) | P (partial) | St | Complete written using paths with exact spans. Limitations: target unresolved. |
| Depends-on relationship (`relationship.depends-on`) | N (not implemented) | â€” | Not implemented. |
| Calls relationship (`relationship.calls`) | N (not implemented) | â€” | Out of scope for the bounded profile. |
| Invokes-name relationship (`relationship.invokes-name`) | S (supported within documented scope) | St | Admitted identifier or dotted callee with complete parenthesized arguments. Limitations: bracket/failure forms recognized but not extracted. |
| References relationship (`relationship.references`) | N (not implemented) | â€” | Name mentions are not references. |
| Type reference (`type.reference`) | P (partial) | St | Simple written type names published as source mentions. Limitations: no resolved types. |
| Alias relationship (`relationship.alias`) | N (not implemented) | â€” | Not implemented. |
| Annotation (`language.annotation`) | P (partial) | St | Recognized and withheld; unqualified attribute forms recovered at verified siblings where possible (CV26). Limitations: no grammar-validity claim for other Verse versions. |
| Callable extension (`callable.extension`) | P (partial) | St | Receiver-form headers detected and the affected region omitted (CV22). Limitations: no stable function symbol or binding. |
| Sealed type (`type.sealed`) | N (not implemented) | â€” | No restricted-hierarchy facts in the admitted grammar. |

**Language-specific capabilities**:

| Capability | Support | Evidence | Extent and limitations |
| --- | --- | --- | --- |
| Verse attributes and future syntax (`verse.attributes`) | P (partial) | St | Recognized and withheld; recovery at verified siblings. |
| Aliases, complex annotations and parametric types (`verse.complex-annotations`) | P (partial) | St | Recorded where boundaries are proven. |
| String interpolation (`verse.interpolation`) | P (partial) | St | Whole literal boundary when established. |
| Bracket expressions and failure contexts (`verse.bracket-and-failure`) | P (partial) | St | Opaque region or omission status where boundaries are proven. |
| Concurrency and async control (`verse.concurrency`) | P (partial) | St | Reported omitted regions when reliably tokenized. |
| Subscription spelling (`verse.subscription`) | P (partial) | St | Admitted Subscribe spelling can be an InvokesName site. |
| External declarations (`verse.external-declarations`) | N (not implemented) | â€” | An authored import remains a written path; explicit external forms may be reported opaque. |
| Tabs and mixed indentation (`verse.tabs-mixed-indentation`) | N (not implemented) | â€” | Unsupported; consistent spaces with supported header continuation and brace balance are admitted. |
| Anonymous and local scope identities (`verse.anonymous-and-local-scopes`) | N (not implemented) | â€” | Unsupported. |

Not applicable to Verse: Namespace declaration (`declaration.namespace`); Trait declaration (`declaration.trait`); Constructor declaration (`declaration.constructor`); Trait implementation relationship (`relationship.trait-implementation`); Module export (`module.export`); JavaScript prototype inheritance (`javascript.prototype-inheritance`); JavaScript CommonJS (`javascript.commonjs`); Union type (`type.union`); Intersection type (`type.intersection`); Mapped type (`type.mapped`); Conditional type (`type.conditional`); Decorator (`language.decorator`); Go embedding (`go.embedding`); Go implicit interface satisfaction (`go.implicit-interface`); Macro declaration boundary (`language.macro-boundary`); Callable overload (`callable.overload`); Kotlin companion object (`kotlin.companion-object`); TypeScript interface binding (EC-6D) (`typescript.interface-binding`).
<!-- registry:hash sha256:682894379666d5acf3e0d2a181362d7ff4344e678166239249643edb261450f9 -->
<!-- registry:end feature-matrix -->

Particularly useful: (1) an accountably bounded frontend for a language whose
real toolchain is unavailable â€” diagnostics plus partial regions instead of
silent omission; (2) duplicate/ambiguous declarations retain physical rows with
an ambiguity report rather than a guessed identity; (3) revision comparison over
two independently indexed snapshots with explicit change classes.
`CodeOccurrenceId`, `asmctx3` and semantic Find Usages belong to the verified
C# providers; a Verse site does not satisfy those contracts.

## 7. Symbol identity conventions

Directory membership establishes a repository-local module scope. Explicit
module blocks are separate identities. Duplicate or uncertain declarations keep
physical `verse-declaration-site` rows and are reported as ambiguous; stable
lookup is limited to uniquely established buckets and overload candidates
remain unkeyed.

## 8. Relationship and evidence classifications

| Fact | Representation | Evidence |
| --- | --- | --- |
| Declarations, containment, file links | nodes + `contains`/`declares` | Structural |
| Written imports | `imports` to unresolved written paths | Structural |
| Invocations | `invokes-name` at exact callee ranges | Structural |
| Mentions | `verse-mentions-name` source mentions | Structural |
| Nothing else | â€” | no `calls`, `references`, resolved types |

## 9. Representative source examples

```verse
# module.verse  (repository-local directory module)
using { /Fortnite.com/Characters }     # written import, unresolved

class MyWeapon : weapon:
    var Damage<public>:float = 10.0     # typed binding with specifier
    OnBegin<override>():                # declared override spelling (syntax only)
        Print("armed")

GetAmmo(Weapon:weapon):int = 42         # nonparametric function
Spawn(Game.Weapon)                      # invocation spelling (invokes-name)
```

## 10. Supported query examples

The package sample (`samples/Andirit.Verse.Sample`) is the reference consumer:

```sh
dotnet build samples/Andirit.Verse.Sample
dotnet run --project samples/Andirit.Verse.Sample -- index PROJECT [DATABASE]
dotnet run --project samples/Andirit.Verse.Sample -- read DATABASE
dotnet run --project samples/Andirit.Verse.Sample -- compare BEFORE AFTER
```

`index` snapshots graph/publication/query evidence as JSON; `read` reopens a
durable database; `compare` reports added/removed/changed sites with source
changes. A durable database path belongs outside the source root; a filesystem
read is a live capture. In code, queries use the standard publication-bound
surface (`FindSymbolAsync` for uniquely established symbols,
`GetDeclarationsInFileAsync`, `GetNeighborhoodAsync` with `invokes-name` or
`contains` edge kinds), within the bounded profile above.

## 11. Partial and unsupported features

See the Â§5 matrix and the CSV. Never available: resolved calls, semantic
references, resolved imports, compiler-equivalent validation, gameplay-behaviour
analysis, extension/parametric function identity, enumerator binding, event
edges, local/closure identity, digest files.

## 12. Context-dependent functionality

- Trusted vs untrusted regions: interpolation bodies, unclosed comments and
  unsupported forms produce omitted/diagnosed regions rather than facts.
- Indented and braced admitted forms are bounded by recognized delimiters.
- Directory membership scopes depends on the admitted root and repository
  provider; split independently scoped projects at intake.

## 13. Inherent technical limitations

Shape limits (documented in the profile): up to 1,000 sources, 1 MiB per file,
8 MiB project raw, 100,000 facts, 128 nested structures, 2,048 retained
diagnostic sites; token limits 150,000 per file, 600,000 per project, 1,024
UTF-16 units per token; very long signatures and paths are bounded. No installed
Epic tooling, generated digests, network operations, dependency guessing or
setting-dependent behaviour during indexing. Broader real-project compatibility,
compiler validation, production-scale operation and platform qualification
remain separate gates.

## 14. Future improvement opportunities

Tracked in the [improvement backlog](improvement-backlog.md): external
declaration handling (CV23), enumerator binding (CV11), extension-form
identity (CV22), richer annotation recovery (CV26), and any move toward semantic
support, each behind a separately scoped gate.

## 15. Platform and dependency requirements

`net10.0`; no native dependency; opt-in package only.

## 16. Relevant tests and qualification evidence

- `tests/Andirit.Verse.Tests/VerseGraphTests.cs`: opt-in shapes, adversarial
  revision convergence, unsupported-region gating, durable publication/reopen,
  cancellation non-replacement, duplicate module/directory identity separation,
  licensed-example accountability, comment and boundary handling.
- Qualification: ANDIRIT-VERSE-QUAL-02 (disposition A, per `CHANGELOG.md`
  0.2.0-preview.8) and ANDIRIT-VERSE-PACK-01 distribution qualification.
- Construct inventory: [`docs/verse-structural-coverage.csv`](../verse-structural-coverage.csv).

## 17. Released version availability

`0.2.0-preview.10` on the public feed (initial release `0.2.0-preview.8`,
verified at tag `v0.2.0-preview.10`). External MCP transport is not
independently qualified.

