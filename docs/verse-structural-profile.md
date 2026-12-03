# Standalone Verse structural profile

`Andirit.Verse` is an opt-in managed Andirit frontend for local Verse source. Call `AddVerse()` on an `AndiritHostBuilder` after importing the `Andirit.Verse` namespace. The candidate builds against .NET 10. Normal indexing opens only the source streams admitted by your repository provider. The default Andirit host stays language-neutral.

The fixed `verse-structural-v1` profile admits local directory modules, supported explicit named modules, nonparametric functions, classes and interfaces, selected struct/enum and typed binding declarations, written `using` paths, written specifiers and source ranges. Supported invocations use a simple or dot-qualified spelling with a complete parenthesized argument list of the admitted forms. Type annotations and selected dotted member spellings are published as source mentions. Directory membership establishes a repository-local scope. It establishes no package authority.

The frontend records declaration, containment, written import, `invokes-name` and `verse-mentions-name` evidence. A written import identifies a path spelling whose target remains unresolved. An invocation edge identifies the written callee at an exact source site. Consumers can fetch repeated sites through explicit structural query filters, independent of the semantic caller/reference presets. `CodeOccurrenceId`, `asmctx3` and semantic Find Usages belong to existing verified providers. A Verse site does not satisfy those contracts.

| Input or boundary | Behavior |
|---|---|
| Local discovery | Ordinal-ignore-case `.verse` suffix, excluding `.digest.verse`. The admitted root and provider determine scope. Split multiple independently scoped projects at intake. |
| Locations | One-based UTF-16 inclusive start and exclusive end. LF and CRLF parse equivalently. File content hash remains byte-exact. |
| Incomplete source | Published file and diagnostic evidence distinguish partial or unavailable regions. Keep only independently bounded declarations and uses. |
| Duplicate and uncertain declaration | Retain physical `verse-declaration-site` rows and report ambiguity. Stable symbol lookup is limited to uniquely established buckets. Overload candidates remain unkeyed. |
| Unsupported syntax | Tabs/mixed indentation, complex expression forms, extension/parametric forms, unqualified attributes, failable bracket forms, interpolation content, enum members, failure and concurrency semantics are omitted or diagnosed. Indented and braced supported forms are bounded by recognized delimiters. |
| External context | No installed Epic tooling, generated digests, network operations, dependency guessing, or setting-dependent language behavior during indexing. |
| Publication | One atomically replaced Verse scope unit. Every changed run recomputes the whole Verse projection. Resource failures or cancellation abort the replacement. The prior publication retains its original snapshot and freshness. |
| Shape limits | Up to 1,000 sources, 1 MiB per file, 8 MiB project raw, 100,000 facts, 128 nested structures and 2,048 retained diagnostic sites. Additional token limits are 150,000 per file, 600,000 per project and 1,024 UTF-16 units per individual token. Very long signatures and path spellings are also bounded. |

Use the [query sample](../samples/Andirit.Verse.Sample/Program.cs) for local snapshots and revision comparison. Build it with `dotnet build samples/Andirit.Verse.Sample`. Run with `index PROJECT`, `index PROJECT DATABASE`, `read DATABASE`, or `compare BEFORE AFTER` after a `--` separator. A durable database path belongs outside the source root. The comparison uses separate stores under one logical scope and reports additions/removals/shape changes, without assigning rename identity. A filesystem read is a live capture. Use isolated revision directories for meaningful Git revision labels.

The [language coverage matrix](verse-structural-coverage.csv) records the specified profile and its implementation boundary. Broader real-project compatibility, compiler validation, production-scale operation and platform qualification remain separate gates.
