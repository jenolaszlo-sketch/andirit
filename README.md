# Andirit

[![CI](https://github.com/jenolaszlo-sketch/andirit/actions/workflows/ci.yml/badge.svg)](https://github.com/jenolaszlo-sketch/andirit/actions/workflows/ci.yml)

Andirit is an embedded code knowledge graph for .NET 10. Index a repository and query its symbols, declarations, and relationships to trace dependencies, assess the impact of a change, or select source context for another tool. Language plugins map parser output into a shared graph vocabulary, so consumers can use the same query API across languages and stores.

## Install and try it

The current NuGet release is **0.2.0-preview.9**, a preview of the Stage 2 baseline with optional automatic graph refresh. In a .NET 10 console project, install the runtime and the C# plugin:

```sh
dotnet add package Andirit --version 0.2.0-preview.9
dotnet add package Andirit.CSharp --version 0.2.0-preview.9
```

The experimental Verse frontend is a separate opt-in package:

```sh
dotnet add package Andirit.Verse --version 0.2.0-preview.9
```

The optional automatic graph refresh is a separate opt-in package:

```sh
dotnet add package Andirit.Refresh --version 0.2.0-preview.9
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

## What the graph can tell you

| Language | Extraction in preview.8 |
| --- | --- |
| C# | Project-aware Roslyn extraction of declarations and selected resolved calls, references, inheritance, and project dependencies. SDK-style project discovery uses a lightweight model with host runtime references and leaves MSBuild conditions and custom targets unevaluated. |
| TypeScript and JavaScript | Tree-sitter extraction of supported declarations, imports, invocation names, and a positive-only inventory of supported written export entries. Bounded relative-module resolution can identify an indexed target file. Import-to-export symbol binding and compiler-equivalent type resolution are outside this coverage. |
| Elixir | Tree-sitter extraction of modules, functions, imports, containment, and invocation names. Invocation targets are syntax observations. |
| Verse (experimental, opt-in) | Structural code intelligence for local `.verse` files: declarations, containment, written imports, name-based invocation evidence, name mentions, diagnostics and revision comparison via `AddVerse()` from the `Andirit.Verse` package. Not a resolved semantic call graph, not general semantic reference resolution, not compiler-equivalent validation, not gameplay-behaviour analysis; bounded grammar; independently developed, not affiliated with or endorsed by Epic Games. See [Verse structural profile](docs/verse-structural-profile.md). |

Semantic facts rely on bindings the provider actually resolves. Structural facts describe supported syntax, such as the name written at an invocation site. Some relationships are derived from recognized patterns. Evidence records the distinction. See the [language feature matrix](docs/language-feature-matrix.md) and [evidence guide](docs/evidence-quality-and-provider-strategy.md).

- **Incremental indexing.** Source hashes and plugin versions identify what changed. An unchanged plugin can skip extraction, while each plugin chooses its replacement unit, such as a file or C# project. A successful run publishes the graph and source state atomically.
- **Deterministic, bounded queries.** Use exact symbol and declaration lookup, references, callers, dependencies, or impact traversals where the plugin supplies the facts. Exact lookup returns every candidate. Traversals have node, edge, and depth limits and report truncation.
- **Publication provenance.** Publication-bound queries identify the successful index and applied query and retain contributing plugin versions and index units. A bound view detects a newer publication between calls. For exact name lookup, see the [consumer guide](docs/consumer-guidance-qualified-name-lookup.md).
- **Embedded persistence.** The LatticeDB provider uses an embedded database file and restores committed state on reopen. Its native file lock limits the database to one owner at a time.

## Packages and platforms

All eight packages target `net10.0` and are published at `0.2.0-preview.9`. `Andirit.Verse` and `Andirit.Refresh` are opt-in and are never pulled in transitively by the other six.

| Package | Purpose |
| --- | --- |
| [Andirit](https://www.nuget.org/packages/Andirit/0.2.0-preview.9) | Host, incremental indexer, query services, and in-memory store |
| [Andirit.Abstractions](https://www.nuget.org/packages/Andirit.Abstractions/0.2.0-preview.9) | Graph contracts for consumers, plugins, and providers |
| [Andirit.CSharp](https://www.nuget.org/packages/Andirit.CSharp/0.2.0-preview.9) | Roslyn C# plugin |
| [Andirit.TreeSitter](https://www.nuget.org/packages/Andirit.TreeSitter/0.2.0-preview.9) | TypeScript, JavaScript, and Elixir plugins |
| [Andirit.LatticeDb](https://www.nuget.org/packages/Andirit.LatticeDb/0.2.0-preview.9) | Durable embedded graph store |
| [Andirit.Testing](https://www.nuget.org/packages/Andirit.Testing/0.2.0-preview.9) | Reusable provider conformance tests |
| [Andirit.Verse](https://www.nuget.org/packages/Andirit.Verse/0.2.0-preview.9) | Experimental, opt-in Verse structural frontend (`AddVerse()`) |
| [Andirit.Refresh](https://www.nuget.org/packages/Andirit.Refresh/0.2.0-preview.9) | Optional, opt-in automatic graph refresh coordinator |

Native packages carry Windows x64, Linux x64, and macOS ARM64 assets. The published packages were exercised from NuGet on Windows x64. Linux x64 has native source qualification. The release record lists macOS ARM64 at the asset-evidence level. See the [public-feed qualification](docs/reviews/ANDIRIT-CI1A-S2.5-RELEASE-RECOVERY-01.md) and [grammar pins](src/Andirit.TreeSitter/native/grammar-pins.md).

## Unreleased and planned

The optional `Andirit.Refresh` package is released in `0.2.0-preview.9` as the eighth public package. Stage 2.6 work package S6.3 is closed with qualifications on the unreleased source. The accepted evidence covers native publication correctness, explicit stale-query refusal, deterministic current-query results and result limits. A current query can examine all entries for its target even when returning one result. The S6.1 cancellation and S6.2 durability limits still apply, including the obligation to await native execution once started. Full crash, power-loss and broader platform guarantees remain outside this scope. [S6.3 acceptance](docs/reviews/ANDIRIT-CI1A-S2.6-WP-S63-ACCEPT-01.md) · [S6.1 acceptance](docs/reviews/ANDIRIT-CI1A-S2.6-WP-S61-ACCEPT-01.md) · [S6.2 acceptance](docs/reviews/ANDIRIT-CI1A-S2.6-WP-S62-ACCEPT-01.md)

The [project roadmap](ROADMAP.md) tracks operational hardening and semantic expansion. Python, Java, Go, Rust, and Kotlin are planned in the [language roadmap](docs/language-support-roadmap.md).

## More documentation

[Runtime and integration details](docs/runtime-guide.md) · [Verse structural profile (experimental, opt-in)](docs/verse-structural-profile.md) · [Development](docs/DEVELOPMENT.md) · [Benchmarks](BENCHMARKS.md) · [Hetu migration](docs/andirit-migration.md) · [Apache-2.0 license](LICENSE)
