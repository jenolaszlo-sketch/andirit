# Andirit

[![CI](https://github.com/jenolaszlo-sketch/andirit/actions/workflows/ci.yml/badge.svg)](https://github.com/jenolaszlo-sketch/andirit/actions/workflows/ci.yml)

Andirit is an embedded code knowledge graph for .NET 10. Index a repository and query its symbols, declarations, and relationships to trace dependencies, assess the impact of a change, or select source context for another tool. Language plugins map parser output into a shared graph vocabulary, so consumers can use the same query API across languages and stores. Andirit also provides an MCP server for code intelligence in AI-assisted development workflows.

## Install and try it

The current NuGet release is **0.2.0-preview.10**, a preview of the Stage 2 baseline with optional automatic graph refresh. In a .NET 10 console project, install the runtime and the C# plugin:

```sh
dotnet add package Andirit --version 0.2.0-preview.10
dotnet add package Andirit.CSharp --version 0.2.0-preview.10
```

The optional automatic graph refresh is a separate opt-in package:

```sh
dotnet add package Andirit.Refresh --version 0.2.0-preview.10
```

The experimental Verse frontend is a separate opt-in package:

```sh
dotnet add package Andirit.Verse --version 0.2.0-preview.10
```

Import the `Andirit.Verse` namespace and call `.AddVerse()` on the host builder. Consumers that do not install `Andirit.Verse` never acquire it or any Verse-specific dependency.

This example indexes the local directory passed as the first argument and takes an exact qualified symbol name as the second argument, such as `Example.OrderService`.

```csharp
using Andirit;

await using var host = new AndiritHostBuilder()
    .AddPlugin(new CSharpCodeGraphPlugin())
    .Build();

var repository = new CodeRepositoryDescriptor(
    new CodeRepositoryId("repo:my-app"), Path.GetFullPath(args[0]));
await host.IndexRepositoryAsync(repository, new CodeIndexRunId($"run:{Guid.NewGuid():N}"));

var publication = await host.OpenLatestPublicationAsync(repository.Id)
    ?? throw new InvalidOperationException("No successful index publication.");
var lookup = await publication.FindSymbolAsync(args[1]);
Console.WriteLine($"Matching symbols: {lookup.Result.Candidates.Count}");
```

The default store is in memory. For persistence across processes, install `Andirit.LatticeDb` at the same version, import `Andirit.LatticeDb`, and add `.UseLatticeStore("my-app.ltdb")` before `.Build()`. Reuse the logical repository ID across runs and supply a fresh run ID each time.

## A. Supported languages

Five languages are supported today. Every language capability claim below is bound to commit `c31101d` and released package `0.2.0-preview.10`.

| Language | Package | Provider technology | Analysis approach | Maturity |
| --- | --- | --- | --- | --- |
| C# | `Andirit.CSharp` | Roslyn compilations per discovered SDK-style project | Semantic: resolved calls, references, heritage and scoped imports within the constructed compilation | Mature semantic baseline; the reference provider |
| TypeScript | `Andirit.TreeSitter` | Pinned tree-sitter `typescript`/`tsx` grammars (v0.23.2, ABI 14) | Structural subset plus policy-scoped relative module-file resolution and the bounded EC-6D interface-impact join | Useful structural, actively extended |
| JavaScript | `Andirit.TreeSitter` | Pinned tree-sitter `javascript` grammar (v0.25.0, ABI 15) | Same shared ECMAScript profile as TypeScript, plus Derived prototype-inheritance facts | Useful structural |
| Elixir | `Andirit.TreeSitter` | Pinned `tree-sitter-elixir` grammar (v0.3.5, ABI 14), natives checked in | Pure structural: modules, functions with arities, imports, invocation names | Useful structural; modernization backlog |
| Verse (experimental, opt-in) | `Andirit.Verse` | Managed lexer/parser/projection, `verse-structural-v1` profile | Structural, bounded-admission grammar with diagnostics and revision comparison | Experimental; bounded by design |

**Structural vs. semantic extraction, in plain terms.** A *structural* fact records what the syntax says â€” this file declares a class with this member, this call site spells this name, this import writes this path. A *semantic* fact records what the compiler or the analysis context can prove â€” this call site invokes that exact method, this reference resolves to that exact symbol. Structural facts never become semantic facts because the names match. Andirit labels every fact with how it was established: **Structural** (syntax), **Resolved** (bound by the provider in its analysis context), **Derived** (deterministic pattern recognition, e.g. JavaScript prototype idioms), **Inferred** (probabilistic; never used for deterministic claims). Semantics therefore remain feature-specific: resolved calls do not imply resolved types or all runtime behaviour, and "no usage found" is never "the symbol is unused".

Full per-language profiles: [C#](docs/languages/csharp.md) Â· [TypeScript](docs/languages/typescript.md) Â· [JavaScript](docs/languages/javascript.md) Â· [Elixir](docs/languages/elixir.md) Â· [Verse](docs/languages/verse.md).

## B. Common language capability matrix

Legend â€” support: **S** supported within documented scope Â· **P** partially supported Â· **N** not implemented Â· **C** context-dependent Â· **NA** not applicable Â· **U** not assessed. Evidence (independent of support): **St** Structural Â· **R** Resolved Â· **D** Derived Â· **I** Inferred. A purely Structural feature is **S**, not partial: structural support is full within its documented scope, and its scope is stated in the language profile.

<!-- registry:begin common-matrix -->

| Capability | C# | TypeScript | JavaScript | Elixir | Verse |
| --- | --- | --- | --- | --- | --- |
| Source discovery | S Â· St | S Â· St | S Â· St | S Â· St | S Â· St |
| Declaration discovery | S Â· St | P Â· St | P Â· St | P Â· St | P Â· St |
| Symbol identity | S Â· R | P Â· St | P Â· St | P Â· St | P Â· St |
| Qualified symbol lookup | S Â· R | C Â· St | C Â· St | S Â· St | C Â· St |
| Containment | S Â· St | S Â· St | S Â· St | S Â· St | S Â· St |
| Invocation discovery | S Â· R | S Â· St | S Â· St | S Â· St | S Â· St |
| Resolved calls | S Â· R | N | N | N | N |
| Reference discovery and resolution | S Â· R | N | N | N | N |
| Import discovery | S Â· St+R | S Â· St | S Â· St | S Â· St | S Â· St |
| Module resolution | C Â· R | S Â· R (policy-scoped file target only) | S Â· R (policy-scoped file target only) | N | N |
| Export intelligence | NA | P Â· St | P Â· St | N | NA |
| Type intelligence | P Â· R | N | N | N | P Â· St (written names only) |
| Dependency relationships | S Â· St+R | N | N | N | N |
| Project-level analysis | S Â· St+R+D | P Â· St | N | N | P Â· St |
| Diagnostics | S Â· St | S Â· St | S Â· St | S Â· St | S Â· St |
| Partial-source handling | C Â· St | S Â· St | S Â· St | S Â· St | S Â· St |
| Incremental indexing | S Â· St | S Â· St | S Â· St | S Â· St | S Â· St |
| Impact analysis | S Â· R+D | P Â· St | P Â· St | P Â· St | P Â· St |
| MCP query applicability | S Â· St | P Â· St | P Â· St | P Â· St | P Â· St |
<!-- registry:hash sha256:93da11d9018894d684a3237158fbb429783946b17d18ec74d8b3c3a9ee5bfbb5 -->
<!-- registry:end common-matrix -->

Reading notes:

- **S does not mean complete language coverage.** Any cell is bounded by its language profile; e.g. TypeScript declarations are a documented subset (identifier-named interface and class members, no parameters, no generics).
- TypeScript/JavaScript separate differences: export and import-name retention, TS-only `implements`, TSX handling, and the EC-6D interface-impact query are TypeScript-scoped; prototype inheritance is JavaScript-scoped Derived evidence.
- Module resolution for TypeScript/JavaScript is the policy-scoped `relative-v1` resolver: it identifies an indexed target **file**, never a bound symbol. For C#, module-level resolution is the analyzed project graph.
- MCP: Andirit ships no MCP surface in this release; it is a library a host may embed. MCP exposure is a documented future gate, not current functionality.

## C. Language-specific capabilities

Compact matrices are below; the authoritative per-language matrices, with evidence classifications and test anchors, are the dedicated profiles.

**C#** â€” Roslyn semantic binding, overload resolution, extension methods, interfaces and implementations, inheritance, partial declarations, project references are supported (resolved where the compilation context permits). Assembly intelligence and external dependency intelligence are partial (host platform references bound in-context; `PackageReference` syntax nodes without an evaluated restore). Semantic Find Usages is partial (`FindReferencesAsync` returns resolved references; the occurrence reader is internal and bounded). Call hierarchy is partial (bounded incoming/outgoing traversal over resolved calls).

**TypeScript** â€” interfaces and member signatures (identifier-named subset), type aliases (name only), classes and members (methods, accessors, overload signatures, identifier-named fields), module resolution, import and export intelligence, type-only imports and exports (written state retained), TSX are supported or partial as stated. Generic declarations and declaration merging are not implemented/not verified. The bounded interface-impact query (EC-6D) reports confirmed implementations, importing consumers and classified unknowns.

**JavaScript** â€” classes and members, CommonJS literal `require`, ES modules, module resolution, export intelligence, JSX (as structure), prototype relationships (Derived), dynamic language patterns (subset) are partial/structural. There is no semantic resolution of any kind.

**Elixir** â€” module declarations, function names and arities, multiple function clauses, guards, public/private functions, macros, protocols (declarations only) are structural. Structs, typespecs, behaviours, `defimpl`, pipeline intelligence, Mix projects, OTP/Phoenix/Ecto intelligence are not implemented.

**Verse** â€” local module discovery, explicit module declarations, classes and interfaces, structs and enums (partial), typed bindings, specifiers, written imports, invocation evidence, name mentions, declaration ambiguity handling, revision comparison and partial-source diagnostics are supported structurally within the bounded profile.

## D. Language documentation links and installation

| Language | Profile | Install |
| --- | --- | --- |
| C# | [docs/languages/csharp.md](docs/languages/csharp.md) | `Andirit` + `Andirit.CSharp` |
| TypeScript | [docs/languages/typescript.md](docs/languages/typescript.md) | `Andirit` + `Andirit.TreeSitter` |
| JavaScript | [docs/languages/javascript.md](docs/languages/javascript.md) | `Andirit` + `Andirit.TreeSitter` |
| Elixir | [docs/languages/elixir.md](docs/languages/elixir.md) | `Andirit` + `Andirit.TreeSitter` |
| Verse | [docs/languages/verse.md](docs/languages/verse.md) | `Andirit` + `Andirit.Verse` (opt-in) |

All packages at `0.2.0-preview.10`, `net10.0`. Optional extras: `Andirit.LatticeDb` (durable embedded store), `Andirit.Refresh` (automatic graph refresh coordinator), `Andirit.Testing` (store conformance suite). Tree-sitter natives ship for Windows x64, Linux x64 and macOS ARM64. Configuration details per language (registration calls, provider maps, policies) are in each profile.

Supporting canonical documents: [feature catalogue](docs/language-feature-matrix.md) Â· [language roadmap](docs/language-support-roadmap.md) Â· [evidence/provider ADR](docs/evidence-quality-and-provider-strategy.md) Â· [ECMAScript identity](docs/ecmascript-symbol-identity.md) Â· [module resolution policy](docs/ecmascript-module-resolution.md) Â· [qualified-name lookup guide](docs/consumer-guidance-qualified-name-lookup.md) Â· [runtime guide](docs/runtime-guide.md). The capability tables above are generated from the [capability registry](docs/languages/capability-registry.json) (machine-readable, schema `1.0.0`); the [registry package](docs/languages/registry/README.md) documents its schema, governance and validator.

## E. Limitations and future direction

**Current semantic analysis boundaries.** Only the C# provider emits Resolved calls and references, and only within its constructed compilation context. TypeScript's interface-impact query is a bounded structural join: one-hop import routes and same-file heritage, with classified unknowns â€” not transitive re-export closure, not call or type-use conclusions. No tree-sitter provider emits `calls` or `references`, and a resolved module file is never a resolved symbol binding.

**Language-specific limitations.** C#: no enum-member facts, no generic-parameter nodes, unevaluated project conditions, `returns`/`accepts` not produced. TypeScript/JavaScript: documented subset of members, name-derived top-level symbol convergence, positive-only exports, no parameters/generics/enum members, no `node_modules` intelligence. Elixir: no structs, typespecs, behaviours, pipeline or framework intelligence; aliases unexpanded. Verse: bounded grammar, no binding of any kind, experimental scope.

**Dynamic runtime behaviour.** Reflection, dynamic dispatch, macro expansion, prototype mutation, dynamic `require`, computed member names and generated code are outside static scope; absence of a fact is never proof of absence.

**Compiler and build context requirements.** C# needs project files and a host platform reference set in the analyzed tree; evaluated restores, custom targets and unevaluated MSBuild conditions are not modelled. TypeScript/JavaScript resolve only relative specifiers already present in the plugin's indexed inventory â€” no `tsconfig` paths, no package resolution.

**Planned language intelligence improvements.** The [improvement backlog](docs/languages/improvement-backlog.md) tracks prioritized candidates (EC-6D widening, TypeScript/JavaScript member and identity coverage, Elixir modernization, CI-2 resolved TS/JS calls, DI-3 npm intelligence, and the agent-roadmap candidates CI-1/DI-1/DI-2). Everything there is a candidate: released functionality is what the profiles document; nothing else is promised.

## What the graph can tell you

Semantic facts rely on bindings the provider actually resolves. Structural facts describe supported syntax, such as the name written at an invocation site. Some relationships are derived from recognized patterns. Evidence records the distinction. See the [language feature matrix](docs/language-feature-matrix.md) and [evidence guide](docs/evidence-quality-and-provider-strategy.md).

- **Incremental indexing.** Source hashes and plugin versions identify what changed. An unchanged plugin can skip extraction, while each plugin chooses its replacement unit, such as a file or C# project. A successful run publishes the graph and source state atomically.
- **Deterministic, bounded queries.** Use exact symbol and declaration lookup, references, callers, dependencies, or impact traversals where the plugin supplies the facts. Exact lookup returns every candidate. Traversals have node, edge, and depth limits and report truncation.
- **Publication provenance.** Publication-bound queries identify the successful index and applied query and retain contributing plugin versions and index units. A bound view detects a newer publication between calls. For exact name lookup, see the [consumer guide](docs/consumer-guidance-qualified-name-lookup.md).
- **Embedded persistence.** The LatticeDB provider uses an embedded database file and restores committed state on reopen. Its native file lock limits the database to one owner at a time.

## Packages and platforms

All nine packages target `net10.0` and are published at `0.2.0-preview.10`. `Andirit.Verse` and `Andirit.Refresh` are opt-in and are never pulled in transitively by the other seven.

| Package | Purpose |
| --- | --- |
| [Andirit](https://www.nuget.org/packages/Andirit/0.2.0-preview.10) | Host, incremental indexer, query services, and in-memory store |
| [Andirit.Abstractions](https://www.nuget.org/packages/Andirit.Abstractions/0.2.0-preview.10) | Graph contracts for consumers, plugins, and providers |
| [Andirit.CSharp](https://www.nuget.org/packages/Andirit.CSharp/0.2.0-preview.10) | Roslyn C# plugin |
| [Andirit.TreeSitter](https://www.nuget.org/packages/Andirit.TreeSitter/0.2.0-preview.10) | TypeScript, JavaScript, and Elixir plugins |
| [Andirit.LatticeDb](https://www.nuget.org/packages/Andirit.LatticeDb/0.2.0-preview.10) | Durable embedded graph store |
| [Andirit.Testing](https://www.nuget.org/packages/Andirit.Testing/0.2.0-preview.10) | Reusable provider conformance tests |
| [Andirit.Verse](https://www.nuget.org/packages/Andirit.Verse/0.2.0-preview.10) | Experimental, opt-in Verse structural frontend (`AddVerse()`) |
| [Andirit.Refresh](https://www.nuget.org/packages/Andirit.Refresh/0.2.0-preview.10) | Optional, opt-in automatic graph refresh coordinator |
| [Andirit.Mcp.Server](https://www.nuget.org/packages/Andirit.Mcp.Server/0.2.0-preview.10) | MCP server for code intelligence in AI-assisted development |

Native packages carry Windows x64, Linux x64, and macOS ARM64 assets. The published packages were exercised from NuGet on Windows x64. Linux x64 has native source qualification. The release record lists macOS ARM64 at the asset-evidence level. See the [public-feed qualification](docs/reviews/ANDIRIT-CI1A-S2.5-RELEASE-RECOVERY-01.md) and [grammar pins](src/Andirit.TreeSitter/native/grammar-pins.md).

## Unreleased and planned

The optional `Andirit.Refresh` package is released in `0.2.0-preview.10` as the ninth public package (alongside `Andirit.Mcp.Server` and `Andirit.Mcp.Abstractions`). Stage 2.6 work package S6.3 is closed with qualifications on the unreleased source. The accepted evidence covers native publication correctness, explicit stale-query refusal, deterministic current-query results and result limits. A current query can examine all entries for its target even when returning one result. The S6.1 cancellation and S6.2 durability limits still apply, including the obligation to await native execution once started. Full crash, power-loss and broader platform guarantees remain outside this scope. [S6.3 acceptance](docs/reviews/ANDIRIT-CI1A-S2.6-WP-S63-ACCEPT-01.md) Â· [S6.1 acceptance](docs/reviews/ANDIRIT-CI1A-S2.6-WP-S61-ACCEPT-01.md) Â· [S6.2 acceptance](docs/reviews/ANDIRIT-CI1A-S2.6-WP-S62-ACCEPT-01.md)

The TypeScript interface-impact query (EC-6D, accepted with qualifications) is present in the `0.2.0-preview.10` release. See the [verification report](docs/languages/verification-report.md) for the recorded gap and disposition. Agent-oriented capabilities (Find Usages, dependency intelligence, refactoring preflight) remain candidates in the [agent roadmap](docs/agent-code-intelligence-roadmap.md).

The MCP server (`Andirit.Mcp.Server`) is released in `0.2.0-preview.10` as a .NET tool package, providing seven MCP tools (`search`, `explore`, `impact`, `navigate`, `inspect`, `status`, `refresh`) for code intelligence in AI-assisted development workflows.

The [project roadmap](ROADMAP.md) tracks operational hardening and semantic expansion. Python, Java, Go, Rust, and Kotlin are planned in the [language roadmap](docs/language-support-roadmap.md).

## More documentation

[Language profiles](docs/languages/README.md) Â· [Runtime and integration details](docs/runtime-guide.md) Â· [Verse structural profile (experimental, opt-in)](docs/languages/verse.md) Â· [Development](docs/DEVELOPMENT.md) Â· [Benchmarks](BENCHMARKS.md) Â· [Hetu migration](docs/andirit-migration.md) Â· [Apache-2.0 license](LICENSE)


