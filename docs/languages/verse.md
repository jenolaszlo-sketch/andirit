# Verse language profile

**Status:** current capability profile, recorded 2026-12-10.
**Baseline:** commit `9f64fe7`, released package `Andirit.Verse` `0.2.0-preview.9`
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
dotnet add package Andirit --version 0.2.0-preview.9
dotnet add package Andirit.Verse --version 0.2.0-preview.9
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
2. **Parser** (`VerseParser.cs`): a bounded, admitted-grammar descent parser —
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

Legend — **S**upported (structurally) · **P**artially supported ·
**R**ecognized but not extracted · **D**eferred · **U**nsupported.
Evidence: all emitted facts are **St**ructural unless stated.

| Capability | Status | Notes |
| --- | --- | --- |
| Local module discovery | S | Exact parent-directory module and explicit file membership; no package authority. |
| Explicit module declarations | S | Unique named module with admitted body; no merging of duplicate blocks. |
| Classes and interfaces | S | Named non-parametric classes and interfaces with admitted members; no hierarchy proof. |
| Structs and enums | P | Named container and supported fields recognized; enumerator binding deferred (CV11). |
| Typed bindings | S | Module/type fields with simple written type names; locals and destructured scope excluded. |
| Specifiers | S | Exact written access/effect specifiers on trusted headers; no effective accessibility or effect validation. |
| Written imports | S | Complete written `using` with exact span; target unresolved. |
| Invocation evidence | S | Admitted identifier or dotted callee with complete parenthesized arguments and exact callee range. |
| Name mentions | S | Qualified member spellings and simple type names published as `verse-mentions-name` source mentions. |
| Declaration ambiguity handling | S | Physical `verse-declaration-site` rows retained; ambiguity reported; stable lookup limited to uniquely established buckets; overload candidates unkeyed. |
| Revision comparison | S | `compare BEFORE AFTER` over separate stores under one logical scope; additions/removals/shape changes; no rename identity. |
| Partial-source diagnostics | S | Published file and diagnostic evidence distinguish partial or unavailable regions; independently bounded facts kept. |
| Containment / declarations | S | Smallest admitted owner with exact source ranges. |
| Resolved calls / references / imports | U | No binding of any kind; an import identifies a path spelling only. |
| Subscription spelling | P | Ordinary admitted `Subscribe` spelling can be an `InvokesName` site; no event edge (CV21). |
| Extension methods | R | Receiver-form headers detected and the affected region omitted; no binding (CV22). |
| Bracket expressions and failure contexts | R | Opaque region or omission status where boundaries are proven (CV19). |
| Concurrency and async control | R | Recognized boundary starters; no scheduling edges (CV20). |
| External declarations | D | An authored import remains a written path; no external symbol index (CV23). |
| Anonymous and local scopes | U | No closure or local reference identity (CV25). |
| Attributes and future syntax | P | Recognized and withheld; no grammar-validity claim for other Verse versions (CV26). |
| Aliases/complex annotations | P | Safely delimited recognized source sites where possible; no stable parametric identity (CV14). |
| String interpolation | P | Whole literal boundary when established; content opaque (CV03). |
| Tabs/mixed indentation | U | Outside the profile (CV04). |

## 6. Language-specific capabilities

Particularly useful: (1) an accountably bounded frontend for a language whose
real toolchain is unavailable — diagnostics plus partial regions instead of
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
| Nothing else | — | no `calls`, `references`, resolved types |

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

See the §5 matrix and the CSV. Never available: resolved calls, semantic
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

`0.2.0-preview.9` on the public feed (initial release `0.2.0-preview.8`,
verified at tag `v0.2.0-preview.9`). External MCP transport is not
independently qualified.