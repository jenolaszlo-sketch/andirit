# D-CI16 — Canonical package identity and provenance manifest

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13
**Generated from:** frozen canonical source at `fbd9e0676ae3b08fbed6c2b43d513c0d84b38614`
(tree-identical to the qualified candidate; local tree clean at pack time; `git rev-parse HEAD`
recorded before packing; provenance commit embedded in the nuspec by
`GenerateDocumentationFile`/`PublishRepositoryUrl` packaging).

## Package identity

| Field | Value |
|---|---|
| Package ID | **`Andirit.Mcp.Server`** |
| Version | **`0.2.0-preview.9`** (unchanged — no version bump; charter §11.1 forbids bumping for appearance) |
| Tool command | **`andirit-mcp`** (verified in `DotnetToolSettings.xml` → `Andirit.Mcp.Server.dll`) |
| Package type | `<packageType name="DotnetTool" />` |
| Target frameworks | net10.0 (tool framework contract; runtime deps carried by `Andirit.Mcp.Server.deps.json`) |
| Runtime requirements | .NET 10 runtime (tools/net10.0/any; native tree-sitter libraries for win x64/x86/arm64, linux x64/x86/arm/arm64, osx x64/arm64 — 352 entries total) |
| License | MIT (expression); project URL the canonical repository |
| Repository provenance (embedded in nuspec) | branch `refs/heads/main`, commit `fbd9e0676ae3b08fbed6c2b43d513c0d84b38614` |
| Build provenance | local `dotnet pack -c Release` from the frozen canonical checkout; feed `scratch-cc/canonical-feed/`; source revision recorded in `canonical-feed/source-revision.txt` |

## Hashes (this commission's canonical package)

| File | SHA-256 | SHA-512 |
|---|---|---|
| `Andirit.Mcp.Server.0.2.0-preview.9.nupkg` | `c3098952d19556dfe577c5ee1455e2b631af4fde8968280767f1947bedac75df` | `843ecaa853fa64a2824f40eaf0764d4dd67926dba0e96e238819bc22ad48ea3e030a682365900a5b2357431e298e5caa16fd4c736137ee4c372064f7bc41b8e8` |
| `Andirit.Mcp.Server.0.2.0-preview.9.snupkg` | `4caed2a9142a32795b5afff80c7b4428461fdd9a597b31e462034458bbc24493` | `c1785b0b98d093cb7d108b70aa210be6d7949f3af2015e83dc371febcdcae7197b04265e5bc90cb44c78f3fd6d68f1fd6d29b5b6fa545da5e6354d61e8b014ad` |

**Hash change rationale:** the predecessor package (SHA-256 `1EDB5C94…`) was built from
candidate `1ce271d`; this commission's package is built from canonical `fbd9e06` after the
DEV-01 wording commit. Tree content of the payload assemblies is substantially the same
(tool chain only), but the package bytes differ as expected. Both identities are preserved;
**predecessor hashes remain historically valid for their revision**.

## Contents inspection

- 352 entries; payload assemblies: Andirit(.Abstractions/.Refresh/.TreeSitter/.Verse) + Andirit.Mcp(.Abstractions/.Server/.Tools) + Roslyn + tree-sitter native runtimes + `appsettings.json` + `DotnetToolSettings.xml`.
- **Suspect-entry scan: none** (no test, mutation, Stryker, scratch or evidence artifacts).
- nuspec dependency groups: none (tool framework contract; runtime deps in deps.json).
- Note recorded: `authors` metadata carries non-ASCII names (Hungarian diacritics) — this
  mojibake appears only in the console codepage rendering here; the nuspec bytes are UTF-8.

## Public registry state (verified at generation time)

- `Andirit.Mcp.Server`: **absent** from nuget.org (flat-container BlobNotFound) — no
  collision; the tool package has never been published.
- Public library packages that DO exist (relevant distinction, charter §11.1): `Andirit`,
  `Andirit.Abstractions`, `Andirit.LatticeDb`, `Andirit.CSharp`, `Andirit.Refresh` (.9),
  `Andirit.Verse` — including `0.2.0-preview.9` versions. Publication-decision note for a
  future commission: publishing `Andirit.Mcp.Server@0.2.0-preview.9` would be the first of
  that package id but shares its version string with already-published library packages;
  a decision (same-version coexistence vs. coordinated bump) belongs to
  ANDIRIT-MCP-PUBLICATION-01.

## Publication state

**NOT PUBLISHED.** No `nuget push`, no GitHub release, no tag. Local feed + isolated install
directories only.