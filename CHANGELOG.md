# Changelog

Notable changes to Penghou.Hetu are recorded here. The project follows
[Semantic Versioning](https://semver.org/) for package versions. Preview
releases may still revise public contracts.

## Unreleased

## 0.2.0-preview.12

- **Server version reporting.** `ServerInfo.Version` reported during MCP
  `initialize` now reflects the installed package version
  (`0.2.0-preview.12`) instead of a stale hardcoded value, so client-visible
  version identity matches the installed package.

## 0.2.0-preview.11

### ANDIRIT-MCP-OPERATIONAL-HOTFIX-RELEASE-01 (Policy Store operational failure)

- **Root cause fixed — `NullReferenceException` in repository router.** The
  Policy Store consumer registered its repository via the `Path` configuration
  field while the server model bound only the canonical `Location` field. The
  configuration binder does not enforce `required`, so `Location` bound to
  `null` and `RepositoryRouter.NormalizeLocation(null)` dereferenced it during
  server startup, terminating the MCP server before it accepted any request.
  `RepositoryRegistration.Path` is now accepted as an alias for `Location`
  (exposed through `GetEffectiveLocation()`), `NormalizeLocation` is null-safe,
  and a missing location fails fast with an actionable configuration error
  rather than an avoidable null reference. The same guard was applied to
  `McpServerHost.RegisterRepositoriesAsync` and `LazyRepository.InitializeAsync`.
- **Structured, correlated diagnostic logging.** Consistent diagnostics across
  the MCP request lifecycle (startup/shutdown, protocol initialization, request
  receipt, tool selection, argument validation, repository selection and
  routing, repository initialization, completion, failure, cancellation,
  duration) emitted to stderr only — never to protocol stdout. Each event carries
  timestamp, severity, server version, protocol method, tool name, requested vs
  resolved repository id, correlation identifier, validation outcome, phase,
  result classification, elapsed duration, and (for failures) exception type and
  diagnostic correlation id. Severity is configurable via `Logging:LogLevel:*`;
  optional diagnostic destinations never fail server operation when unavailable.
- **Request validation and classified errors.** Explicit validation of missing,
  null, empty/whitespace, and unsupported arguments before domain operations and
  repository routing, across all seven tools. Errors return stable codes
  (`missing_parameter`, `not_registered`, `no_repositories`, `internal_error`)
  with actionable messages, a `diagnosticCorrelationId` for log correlation, and
  no stack traces or implementation details leaked to clients. Unexpected
  exceptions are recorded in sanitized diagnostics, return an internal error
  response when possible, preserve correlation, and do not compromise subsequent
  requests.
- **Regression witnesses.** `RepositoryRouterRegressionTests` reproduces the
  baseline `NullReferenceException` and verifies the fix (Path alias, null-safe
  normalization, fail-fast validation, meaningful not-found errors, implicit
  first-repository selection); `StartupRegressionWitness` starts the real server
  DLL with a `Path`-only `appsettings.json` (mirroring the Policy Store
  configuration) and verifies MCP initialization and `status` succeed; plus
  `ConfigurationCompatibilityTests` and `OperationalToolCoverageTests` covering
  configuration precedence and all seven tools.

## 0.2.0-preview.10

- **R-01 — strict textual `freshnessPolicy` contract.** The five query tools (`search`,
  `explore`, `impact`, `navigate`, `inspect`) now share one canonical parser.
  Documented values are `require_current`, `allow_stale` and `reconcile`
  (case-insensitive, underscore optional for compatibility); numeric strings such as
  `"1"` are no longer accepted as CLR enum ordinals. Missing, null, empty, numeric,
  unknown and malformed values resolve conservatively to `require_current` and can
  never silently downgrade to `allow_stale`.
- **R-04 — failed repository initialization is visible in `status`.** A configured
  repository whose initialization fails (invalid/unavailable storage path, missing
  repository path, storage failure) is reported as `Degraded` with a truthful
  initialization-failure reason and no publication identity, instead of being
  silently omitted. Healthy repositories are unaffected, repeated status calls keep
  reporting the failure without poisoning the retry path, and the repository recovers
  on a later status call once the blocker is removed.
- **Startup failure diagnostics.** A startup failure inside the host (for example
  persistent storage mode without `DatabaseRoot`) now logs the real `DatabaseRoot`
  diagnostic and exits non-zero instead of throwing a secondary
  `ObjectDisposedException` while trying to resolve a logger from the disposed host.
- **L-01 — Linux native library resolution.** The `Andirit.Mcp.Server` tool package
  places the Linux `liblattice.so` directly in the tool content root, so Linux hosts
  with distro-specific runtime identifiers (for example `ubuntu.26.04-x64`) resolve
  the bundled native library without `LATTICEDBSHARP_NATIVE_LIBRARY` override.
- Corrective release candidate prepared after
  `ANDIRIT-MCP-FINAL-RELEASE-QUALIFICATION-AND-PUBLICATION-01`; not published by
  the qualification commission itself (owner publication approval required).

## 0.2.0-preview.9

- **Optional automatic graph refresh.** Adds the `Andirit.Refresh` package
  (eighth public package, initial version `0.2.0-preview.9`), providing an
  opt-in coordinator for automatic graph refresh driven by filesystem
  notifications and scheduled authoritative reconciliation. Four refresh modes
  are supported: `Manual` (default, no background activity), `Notifications`,
  `Scheduled`, and `Hybrid`. The coordinator exposes an orthogonal freshness
  contract with seven composite states and three consumer policies
  (`ReturnLastKnown`, `RequireCurrent`, `ReconcileThenReturn`), per-repository
  single-flight indexing, bounded retries and backoff, watcher health reporting,
  and .NET diagnostics (`ActivitySource`, `Meter`). Notifications are treated
  as invalidation hints only; every `Current` claim requires a completed
  authoritative `CheckFreshnessAsync`. The package qualifies within the
  `refresh-v1` profile (ANDIRIT-REFRESH-QUAL-01, disposition A): 1,500+ tests
  on Windows x64 and Linux x64 (WSL2/ext4 and hosted Ubuntu), including
  deterministic, semantic and native filesystem qualification.
- Package distribution qualified under ANDIRIT-REFRESH-PUB-01 (eight-package
  inventory, dependency graph, isolated packages-only consumers, negative
  controls). No changes to the public API of the seven previously published
  packages.
- **TypeScript interface-impact query (EC-6D) — retrospective documentation of
  shipped functionality.** This release also contains the EC-6D implementation
  (accepted with qualifications by `EC6D-OWNER-02`, 2026-10-30; verified present
  in tag `v0.2.0-preview.9`): the additive single-file fact inventory
  (`imports-name`, `export-reference`, `export-attribution`,
  `heritage-context`, `declaration-context`, `interface-profile`,
  `resolver-status` association) in an effective TypeScript/JavaScript profile
  p10, and the publication-bound `GetInterfaceImpactV1Async` query joining them
  into confirmed interface implementations, importing consumers and classified
  unknowns. Preserved qualifications: published-fact trust boundary, platform
  qualification via hosted CI records, operational qualification, and bounded
  analysis (one-hop import routes and same-file heritage only). This entry is a
  documentation correction recorded by ANDIRIT-LANGUAGE-REGISTRY-01: it adds no
  release, tag or package. Details: `docs/decisions/ec6d-owner-02-acceptance.md`,
  `docs/implementation/ec6d-impl-01/fact-inventory.md`, and the canonical
  capability registry (`docs/languages/capability-registry.json`, feature
  `typescript.interface-binding`).

## 0.2.0-preview.8

- **Experimental Verse structural frontend.** Adds an opt-in managed frontend for
  local Verse source files: *experimental, opt-in structural code intelligence for
  local Verse source files, including declarations, containment, written imports,
  name-based invocation evidence, name mentions, diagnostics and revision
  comparison.* Enable it with `AddVerse()` on the host builder (see
  `docs/verse-structural-profile.md` and `samples/Andirit.Verse.Sample`).
  The frontend is **not** a resolved semantic call graph, does not provide general
  semantic reference resolution, does not perform compiler-equivalent validation,
  and does not analyse gameplay behaviour; the supported grammar is bounded and
  external MCP transport is not independently qualified. It is independently
  developed and is not affiliated with or endorsed by Epic Games. The frontend
  ships as its own opt-in NuGet package, `Andirit.Verse` (the seventh public
  package, initial version `0.2.0-preview.8`); the other six package identities
  and their dependency contracts are unchanged and none of them depends on
  `Andirit.Verse`.
- Independently qualified within the `verse-structural-v1` profile
  (ANDIRIT-VERSE-QUAL-02, disposition A): 1,032 tests on each of local Windows,
  WSL Ubuntu, hosted Windows and hosted Ubuntu; findings VQ-001..VQ-004 closed.
  Package distribution qualified under ANDIRIT-VERSE-PACK-01 (seven-package
  inventory, dependency graph, isolated packages-only consumers A/B/C and the
  PUB-01 negative control).
- No changes to the public API of the six previously published packages beyond
  the additive Stage 2.6 members already accepted on `main` since preview.7.

## 0.2.0-preview.7

Andirit **Stage 2 baseline**: C# method-invocation occurrence extraction with
canonical identity (`usage4`/`asmctx3`), verified-compilation binding, native
LatticeDb persistence, authority-gated publication, bounded reader queries,
semantic coverage, and conservative refusal. Stage 2 is **accepted with
qualifications** and closed within its qualified boundary (2026-11-22);
`0.2.0-preview.6` remains the previously released version.

- **Occurrence extraction and identity**: supported invocation sites extract
  as facts with exact spans; canonical identities recompute independently from
  the frozen R2 oracle vectors (185/185); unsupported categories are counted,
  never facts, and the conservative refusal states (External, Ambiguous,
  Unsupported, ConditionalInactive, Incomplete, Unresolved) are operative.
- **Authority-gated minting and publication**: `asmctx3` minting requires a
  non-null recorded defining compilation; every non-Complete resolution
  refuses; the unresolved classification never reaches publication without a
  verified authority envelope.
- **Native persistence**: atomic publication with durable reopen; schema,
  namespace, page-binding and stale-publication refusals; authority-masking
  refusals.
- **Reader surface**: bounded target-index queries with continuation,
  `Examined` accounting, and truthful availability mapping.
- **Cross-platform**: genuine hosted Ubuntu x64 execution of the 75-case
  native suite (Ubuntu 26.04.1, SDK 10.0.404); the corrected revision produced
  a green full-matrix CI run (exact-byte formatting, four coverage-gated
  suites, pack with pack-consume-load smoke).
- **Packages**: six packages (`Andirit`, `Andirit.Abstractions`,
  `Andirit.CSharp`, `Andirit.LatticeDb`, `Andirit.Testing`,
  `Andirit.TreeSitter`) with Tree-sitter natives for `win-x64`, `linux-x64`
  and `osx-arm64`; pack-consume-load smoke evidence for `win-x64` and
  `linux-x64`.
- Fixes since the last preview: exact-byte formatting gate passes (exit 0)
  without configuration changes; LatticeDb branch coverage raised above the
  repository 70% policy via focused regression tests (368/466 branches =
  78.96%; 900/969 lines = 92.87%).

### Qualified boundary (binding on this release)

- Linux scope is restricted to the demonstrated hosted environment (Ubuntu
  26.04.1 x64, SDK 10.0.404, hosted runner) and 75-case-suite behavior; other
  generations, distributions, architectures and full platform certification are
  not claimed.
- Managed fault injection only; no crash/power-loss/multi-process durability
  claim.
- M5.4 is satisfied under an amended contract with a conservative
  false-negative direction; constructed-control evidence does not establish
  natural reachability; an exhaustive Roslyn symbol-association proof remains
  unproven.
- Preview release: public contracts may be revised.

### Deferred (Stage 6, not discharged by this release)

Full D3 real-fixture part (DF-1); D4.5 full native fault matrix (DF-2); full
S-02 ten-invariant native matrix (DF-3); F-02 crash/power-loss/multi-process
durability (DF-4); Q2-F09/Q2-F12/I-04 cancellation paths (DF-5); full platform
certification (DF-6); WP-S24-3 optional cross-target scope, public Find Usages
and optimization (DF-7); M9.5 cancellation path and M12.1-M12.3 full native
matrix (DF-8).


ECMAScript structural export-name publication (EC-6C.2; isolated implementation):

- TypeScript and JavaScript advance to profile p9 and publish one module-scoped
  `export` entry per supported exported name plus one Structural `exports` edge
  per written occurrence. Entries have deterministic module/name IDs, no
  `SymbolId`, and no declaration relationship. Edges retain exact public-name
  token locations, syntax form, written local name, explicit type-only state,
  and syntax-grounded namespace projection.
- The existing graph facts remain byte-identical through p8→p9: unchanged
  evidence keeps its p8 provider version while p9 source-unit metadata triggers
  re-extraction. Export edges use `exports1.local-v1`; module resolution stays
  `resolver2.relative-v1`. Both graph stores, source replacement/deletion,
  failure/cancellation retention, exact-name queries, durable reopen, Unicode
  boundaries, and an authentic p8 LatticeDb migration were locally verified.
- EC-6C.1 was independently verified and EC-6C.2 independently qualified by
  the GLM-Q1 review; the owner closed both as **accepted with qualifications**
  with no demonstrated production defect (two LOW documentation/evidence
  qualifications resolved or preserved as recorded limitations —
  `docs/decisions/ec6c-owner-acceptance.md`). Declaration attribution,
  re-export publication, export completeness, Track B, EC-6D, integration, and
  release remain outside this milestone and unauthorized.

Phase 0: conservative ECMAScript relative module resolution (EC-6B):

- TypeScript and JavaScript Tree-sitter plugins now emit policy-scoped
  `resolves-to` edges from an importing file to an existing target file in
  that same plugin's indexed source inventory. The `relative-v1` policy uses
  exact matches, the accepted ordered language suffixes, and `index` files;
  it does not inspect package metadata, configuration, the filesystem, or the
  network. Literal `require` and supported import/re-export module references
  are covered; unsupported and missing targets remain edge-free and are
  reflected in relationship coverage.
- The resolver records the written specifier, module-reference form, policy,
  matching rule, and explicit type-only flag, with policy-scoped `Resolved`
  evidence. Edges keep occurrence-based deterministic identities and existing
  file endpoints. The stable `{language}:modules` unit is rebuilt after
  per-file units, including an empty replacement; atomic publication retains
  the prior graph on failure or cancellation. Impact presets and structural
  `imports` facts are unchanged. No export or import-symbol binding is claimed.
- EC-6B-R1 corrective pass (independent review EC6B-GLM-Q1):
  - Escaped module specifiers are rejected instead of being truncated at the
    first grammar fragment, so `'./a\b'` and `'./caf\u00e9'` can no longer
    produce a false `resolves-to` edge; the sites count as unsupported and
    retain no specifier text.
  - A binding literally named `type` is no longer classified as a TypeScript
    type modifier; genuine statement-level and inline type-only syntax keeps
    `type-only: true`.
  - Consumer documentation and the resolved contract now state the actual
    evidence coordinate system: one-based UTF-16 code-unit columns, not UTF-8
    byte columns. Emitted identities are unchanged.
  - The nested literal `require` inside `export =` is documented and pinned by
    a regression test: the outer form stays unsupported while the `require`
    call is a separate captured site.
  - Because emitted resolver facts changed, the effective ECMAScript profile
    advances p7 → p8 and the resolver revision 1 → 2, so existing p6/p7
    publications re-extract under the accepted single invalidation axis
    (D-16). Unaffected source identities and facts are unchanged.
  - Evidence: [`ec6b-r1-relative-module-resolution-remediation`](docs/evidence/ec6b-r1-relative-module-resolution-remediation/README.md).
- EC-6B owner acceptance and closure (`EC6B-OA2` under `EC6B-OA1`): EC-6B is
  **ACCEPTED WITH QUALIFICATIONS** after the independent `EC6B-GLM-Q2`
  re-review returned **VERIFIED WITH QUALIFICATIONS** with no P0/P1/P2
  findings. The closure record is
  [`docs/decisions/ec6b-owner-acceptance.md`](docs/decisions/ec6b-owner-acceptance.md);
  findings dispositions, hash-bound evidence, and remaining limitations are in
  [`docs/evidence/ec6b-owner-acceptance/`](docs/evidence/ec6b-owner-acceptance/README.md).
  This is a documentation-only closure; no runtime behavior changed. EC-6C
  planning may be commissioned separately; EC-6C implementation, integration,
  and release are not authorized.
- The shared ECMAScript profile advances from p6 to p7. The implementation
  policy and consumer limits are documented in
  [`ecmascript-module-resolution.md`](docs/ecmascript-module-resolution.md);
  EC-6B implementation and verification evidence are in
  [`ec6b-relative-module-resolution-handoff.md`](docs/evidence/ec6b-relative-module-resolution-handoff.md).

Phase 0: ECMAScript file-level variable declarations (EC-5):

- TypeScript and JavaScript now emit named top-level `const`, `let`, and `var`
  declarators as `field` nodes with file containment/declaration edges, exact
  physical declarator locations, and existing `modifiers` metadata. Directly
  written `export` is retained as a modifier; export lists, bindings, type
  resolution, constant evaluation, local scopes, and destructuring remain
  unsupported. Function-valued variables retain the previous callable
  projection, and initializer calls keep their prior lexical attribution.
- Variable identities use the `variable` discriminator and source path plus
  written name. Duplicate same-file occurrences share a candidate node while
  each physical declaration preserves its location and written metadata; this
  does not claim declaration merging. The shared ECMAScript profile moves to
  revision 6 so p5 source units invalidate and re-extract.
- Deterministic TypeScript/JavaScript fixtures, incremental published-graph
  tests, and the EC-4 website commit comparison are recorded in
  `docs/evidence/ec5-variable-declarations-handoff.md`.
- EC-5 closure (2026-10-23): independent GLM qualification (EC5-GLM-Q1)
  reported no material correctness defects. Closure corrections are
  documentation- and test-only and change no emitted fact: the identity-hash
  casing statement now says lowercase hexadecimal, the variable location
  assertion derives its expectation from the fixture instead of the checkout's
  line endings, and the reuse of the generic `field` node kind plus the
  exclusion of ambient `declare` declarations are recorded as accepted
  limitations. EC-4's consumer lookup guidance is incorporated into
  `docs/consumer-guidance-qualified-name-lookup.md`; the closure record is
  `docs/evidence/ec5-closure.md`.

Phase 0: ECMAScript heritage target identity correction (EC-3D):

- Written `extends` and `implements` names now use file-scoped declaration-less
  `type` nodes in the `language:heritage-target:` identity namespace. Their
  spelling and relationship provenance remain available, and same-name class
  or interface declarations stay separate. Heritage edges remain Structural;
  recognized prototype-pattern edges remain Derived.
- The Tree-sitter profile cannot bind heritage names semantically. Revision 5
  changes both ECMAScript plugin versions so p4 manifests invalidate and units
  re-extract. Ordinary reindexing removes old heritage targets and edges.
- The GLM review's three minor observations are documented without expanding
  implementation scope: static-block calls are attributed to the class node,
  decorator calls to the decorated member node, and repeated same-name members
  with the same kind and ownership converge while retaining each declaration.

Phase 0: ECMAScript class identity and class members (EC-3A/3B/3C):

- Class declarations now bind the source path like interfaces, and class
  members derive identity from the owning class node plus member kind and
  static/instance ownership, so same-name classes in separate modules, members
  of unrelated classes, static versus instance members, methods versus
  accessors, and class/interface collisions can never silently converge.
  Nested class declarations retain their owner; duplicate same-file class
  declarations still converge by name with one declaration each, documented as
  a limitation because structural extraction cannot verify declaration
  merging. Top-level functions, enums, namespaces, imports, and invocation
  placeholders keep the previous name-based model.
- Heritage targets use separate file-scoped declaration-less identities, so
  written base and interface names never converge with same-name declarations.
- TypeScript `public_field_definition` and JavaScript `field_definition` nodes
  now emit `property` members with exact declarations, `contains`/`declares`
  edges, and written metadata: sorted `modifiers` (`abstract`, `declare`,
  `optional`, `override`, `readonly`, `static`) and an explicitly written
  `access` keyword without fabricated defaults. Field initializer invocations
  attribute to the field instead of the class. Computed, string, numeric, and
  `#private` names and `accessor` auto-accessor fields are skipped; accessors
  remain callable members. Partial recovery emits no fabricated members.
- The shared ECMAScript extraction-profile revision moved to 3 (identity),
  4 (fields), and 5 (heritage identity correction). Effective plugin versions
  fold it, so previous unit manifests invalidate and re-extract. Class identity,
  member, lifecycle, and heritage regression tests cover collisions, nesting,
  modifiers, initializers, unsupported members, partial parsing, deterministic
  repetition, exact member and enclosing-symbol queries, member/class rename
  and removal, stale-edge cleanup, file deletion, and same-name classes across
  modules.

Phase 0: TypeScript interface member coverage:

- Interface bodies now emit identifier-named method signatures as `callable`
  nodes and property signatures as `property` nodes with `contains`/`declares`
  edges, exact source locations, and `readonly`/`optional` `modifiers` from the
  written `?` and `readonly` tokens. Computed, string, numeric, and private
  member names and call/construct/index signatures are skipped rather than
  guessed; partially recovered signatures emit no facts.
- Interface declarations and their members use path-scoped symbol identities
  with interface-specific discriminators (`interface`, `interface-method`,
  `interface-property`), so unrelated same-name interfaces in separate modules
  stay distinct and a signature never converges with a same-named class member.
  Same-name interfaces in one file still converge by name, and method overloads
  remain one callable symbol with one physical declaration per signature. The
  design and remaining limitations are recorded in
  `docs/ecmascript-symbol-identity.md`.
- The shared ECMAScript extraction-profile revision moves to 2. Effective
  plugin versions fold it, so previous TypeScript and JavaScript unit manifests
  invalidate and re-extract; JavaScript emits unchanged facts. New TypeScript
  fixtures cover members, modifiers, overloads, duplicate names, module
  separation, unsupported members, partial parsing, deterministic repetition,
  incremental stale-fact removal, exact declaration/containment queries, and
  plugin-version invalidation.

Phase 0 capability correction (language feature matrix):

- The TypeScript, TSX and JavaScript descriptors now advertise the
  `Inheritance` capability, matching the structural `inherits`/`implements`
  and Derived prototype `inherits` edges they already emit. Elixir
  deliberately does not advertise `Inheritance` because it emits no such
  facts. New `TreeSitterCapabilityContractTests` bind each advertised flag to
  produced relationship coverage and preserve the Structural/Derived evidence
  distinction.
- Capability flags are live plugin metadata and changed no emitted facts, so
  no extraction-profile revision was bumped. Plugin versions continue to fold
  package, grammar, ABI and extraction-profile components, so previous index
  manifests invalidate when any component changes.

Phase 3B: Tree-sitter structural extraction for TypeScript and JavaScript
(`docs/evidence-quality-and-provider-strategy.md`):

- New `TreeSitterTypeScriptPlugin` (`penghou.hetu.tree-sitter.typescript`,
  language `typescript`, `.ts`/`.mts`/`.cts`/`.tsx`) and
  `TreeSitterJavaScriptPlugin` (`penghou.hetu.tree-sitter.javascript`,
  language `javascript`, `.js`/`.mjs`/`.cjs`/`.jsx`). Registration helpers
  `AddTreeSitterTypeScriptPlugin` and `AddTreeSitterJavaScriptPlugin` were
  added to `HetuHostBuilderExtensions`.
- `.tsx` uses the sibling `tree-sitter-tsx` grammar because JSX changes how
  type assertions parse; JavaScript uses `tree-sitter-javascript`. All three
  grammar pins (versions, commits, ABI) are recorded on the plugins'
  `Grammar` descriptors and in `native/grammar-pins.md`. TypeScript and
  JavaScript natives are supplied by the pinned `TreeSitter.DotNet` binding.
- One `EcmaScriptExtractionProfile` serves both languages: classes,
  interfaces, namespaces, type aliases, enums, functions, methods, and
  arrow/function-expression callables as declarations with containment;
  ES module `import`, re-export, and CommonJS `require` as import edges;
  `call_expression`/`new_expression` names through `invokes-name`; and
  `inherits`/`implements` from class and interface heritage (TypeScript) and
  `extends` (JavaScript). Never `calls`, `references`, or type information;
  JSX elements are not invocations. Malformed regions keep valid facts and
  report `<language>.parse-error` with partial coverage.
- Class/interface heritage is `Structural`. The common prototype-inheritance
  idioms (`X.prototype = Object.create(Y.prototype)`, `X.prototype = new Y()`,
  `util.inherits(X, Y)`, `Object.setPrototypeOf(X.prototype, Y.prototype)`)
  are recognized and emitted as `inherits` with `Derived` evidence, never
  structural or resolved. Relationship coverage is now profile-driven so
  `inherits`/`implements` report `Produced` for TypeScript and `NotProduced`
  for Elixir and (for `implements`) JavaScript.
- The shared extraction session, grammar-version scaffolding, and
  profile interface were factored out of the Elixir plugin so the second
  language added a grammar descriptor and a profile rather than new session
  logic; Elixir behavior and identities are unchanged.

Milestone 8A: dogfood query ergonomics:

- Deterministic symbol discovery (`CodeSymbolDiscoveryQuery`) scoped by
  name pattern, node kind, language, containing symbol, or project, with
  explicit truncation; Solo ranks the candidates.
- Source-location to enclosing-symbol lookup bridging file positions into
  graph identities.
- Symbols by file/project and declarations by project alongside the existing
  declarations-by-file surface. No new store contracts: all three compose
  traversal, lookup, and declaration primitives.
- Elixir symbol nodes now carry the `language` property so discovery
  filters apply uniformly; Elixir declarations cover whole definitions.
  C# and Elixir dogfood plus traversal-policy evidence in
  `tests/Penghou.Hetu.TreeSitter.Tests/QueryDogfoodTests.cs`.

Phase 3A: Tree-sitter structural extraction for Elixir
(`docs/evidence-quality-and-provider-strategy.md`):

- New `Penghou.Hetu.TreeSitter` package with a Tree-sitter Elixir plugin
  (`penghou.hetu.tree-sitter.elixir`, language `elixir`, `.ex`/`.exs`).
  Native runtime via the `TreeSitter.DotNet` binding; the official
  `tree-sitter-elixir` grammar (v0.3.5, ABI 14) ships pinned per runtime
  (`win-x64`, `linux-x64`, `osx-arm64`) with no runtime downloads. See
  `src/Penghou.Hetu.TreeSitter/native/grammar-pins.md`.
- The Elixir profile emits structural evidence only: module/function
  declarations with containment, alias/import edges, and invocation names
  through `invokes-name`. Never `calls`, `references`, or type information.
  Malformed regions keep valid facts and report `elixir.parse-error` with
  partial coverage.
- Grammar identity (source, version, commit, ABI, capabilities) is recorded
  on the plugin's `TreeSitterGrammarDescriptor`; the pinned ABI is validated
  at load (`VersionMismatch` otherwise), and unsupported runtimes report
  `ProviderUnavailable`.
- No Tree-sitter, binding, or native concept appears in the package's public
  API surfaced contracts.

Phase 2: explicit language-provider priority and fallback
(`docs/evidence-quality-and-provider-strategy.md`):

- New `CodeLanguageProviderMap` (language to preferred-first plugin order,
  no numeric priorities), configured with `WithLanguageProviders` on
  `HetuHostBuilder`/`HetuBuilder`. Without a map the strict registry
  contract is unchanged: zero matches select nothing, several throw
  `CodeGraphPluginSelectionException`.
- New `CodePluginFailureKind` taxonomy and `CodePluginFailureException` for
  classified provider failures, plus `ProviderFallbackPolicy`
  (`None`/`OnUnavailable`/`OnFailure`, default `OnUnavailable`). Fallback
  handles unavailable capability, never suspicious analysis, cancellation,
  or live-source conflicts.
- Fallback executes the next configured provider over the union of sources,
  discards the failed provider's staged and previously published units,
  rewrites plan manifests to the recovering runner, and records a
  `CodeProviderSelection` event (full attempt history, classified reason,
  lost capabilities — never reduced to an evidence-quality transition).
- Cross-run ownership hygiene: published units whose owner holds no path in
  the new state are collected at completion (e.g. fallback units after the
  preferred provider recovers).
- Fallback targets of executing plugins are deferred to a sequential phase
  so a takeover runs once; `calls`-style honesty rules from Phase 1 apply to
  every attempt. Store and snapshot schema versions are unchanged.

Phase 1 of the evidence-quality and provider strategy
(`docs/evidence-quality-and-provider-strategy.md`):

- `CodeEvidenceKind` (`Syntax/Semantic/Heuristic/AiInferred`) is replaced by
  `EvidenceQuality` (`Structural/Resolved/Derived/Inferred`). Resolved means
  resolved-by-the-named-provider in its analysis context, not universally
  exact. Confidence remains forbidden on deterministic evidence and allowed
  on inferred evidence.
- New `invokes-name` edge kind for structural invocation evidence. `calls`
  is reserved for resolved calls: the batch validator rejects a `calls`
  edge without resolved evidence
  (`edge.evidence.calls-requires-resolved`).
- The C# plugin now honestly reports references, calls, inheritance,
  imports, declarations, and diagnostics capabilities (new
  `Declarations`/`Diagnostics` capability bits). Declarations, containment,
  and package/project-structure edges are structural evidence;
  `exercised-by` is derived evidence.
- `CodeGraphQueryOptions` and `CodeGraphTraversalQuery` filter on
  `EvidenceQualities` instead of evidence kinds.
- Persistence versions bump (`LatticeCodeGraphStore` and publication
  snapshots move to schema 2): older files and snapshots are rejected
  rather than reinterpreted. Preview releases may revise public contracts.

## 0.2.0-preview.6

- Test-to-production mapping: the C# plugin marks projects that reference an
  exact test-framework package allowlist with a `test-project` property, and
  derives one bounded `exercised-by` edge from each resolved production target
  to the allowlisted test method that calls it (new
  `CodeEdgeKinds.ExercisedBy` and `CodePropertyKeys.TestProject`). External or
  ambiguous callees still never produce an edge.
- Extraction-throughput benchmark baseline recorded in `BENCHMARKS.md`
  (`ExtractionBenchmarks`); the manual benchmark workflow now runs it.

## 0.2.0-preview.5

Milestone 7.5 (useful semantic relationships) is complete:

- C# semantic relationships with honest evidence: explicit base-type
  inheritance and interface implementation, ordinary/implicit/constructor
  calls, smallest-owner references, attributes, and scoped imports with
  alias, `static`, and `global` metadata. No transitive closure, no guessed
  targets.
- Coverage contract: per-kind candidate, internal, cross-project, external,
  ambiguous, unsupported, and emitted counts, plus per-index-unit entries, so
  consumers can distinguish an empty result from an incomplete index.
- Store conformance relationship-kind checks alongside plugin tests; repeat
  and incremental determinism including coverage; stale-relationship removal
  on rebind.
- Tier-A ride-alongs: `<summary>`/`<remarks>` doc properties, modifier and
  attribute properties with test-framework and route allowlists, constant
  literals, package-reference nodes, and solution scoping with diagnostics
  for unevaluated solution constructs.
- Coverage thresholds enforced in CI; LatticeDB benchmark baseline refreshed
  for LatticeDbSharp 0.2.0.

## 0.2.0-preview.1 – 0.2.0-preview.3

Foundation: portable graph identities, vocabulary, properties, evidence, and
locations; extraction sessions, batches, and validation; deterministic
repository discovery, hashing, incremental planning, and bounded indexing;
in-memory and LatticeDB providers behind a shared conformance suite; Roslyn
C# declarations, symbols, containment, and project discovery; exact lookup,
bounded traversal, and impact queries; run-scoped staging with atomic
publication and durable restart semantics; publication receipts, freshness
checks, affected-test queries, immutable publication snapshots with
integrity hashes, and optimistic concurrent-publication ordering.
