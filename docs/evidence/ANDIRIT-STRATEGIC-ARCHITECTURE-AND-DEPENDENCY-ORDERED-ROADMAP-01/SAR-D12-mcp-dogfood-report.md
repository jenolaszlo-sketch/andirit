# SAR-D12 - Andirit MCP dogfooding report

**Commission:** `ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01`  
**Recorded:** 2026-12-26  
**Method:** the configured MCP server over stdio, exercised by this commission's agent session against this
repository's own `src` and `tests` trees. Findings are observations, not fabricated feedback; nothing was
"fixed" by this commission (documentation-only scope). Predecessor ledger:
`docs/evidence/ANDIRIT-MCP-OPERATIONAL-ADOPTION-01/dogfooding-ledger.md` (limitations L-01..L-07, remediation
DEF-OA04).

## 1. Environment and versions

| Item | Observed |
| --- | --- |
| Configured server (repository `opencode.json`) | `dotnet <repo>/src/Andirit.Mcp.Server/bin/Release/net10.0/Andirit.Mcp.Server.dll`, stdio, legacy protocol |
| Registered repositories | `andirit-src` → `<repo>/src`; `andirit-tests` → `<repo>/tests` |
| Local Release DLL product version | `0.2.0-preview.12+bac2ab8a8f9f83a4281069339551dc6fe6fcca02` (built at commit `bac2ab8`; HEAD `1cc2948` is a later test-only reconciliation) |
| Global .NET tool | `andirit.mcp.server 0.2.0-preview.12-wpnr01` (`andirit-mcp`); packaged `appsettings.json`: empty repositories, `DefaultRefreshMode: Manual`, `Transport: Stdio`, `Storage.Mode: InMemory` |
| Version metadata drift | `Andirit.Mcp.Abstractions` pinned `0.2.0-preview.11`; server/tools/Directory.Build.props `0.2.0-preview.12`; README advertises `0.2.0-preview.10` |
| Storage | InMemory (server restart re-indexes; no durable store configured in this setup) |
| Repository status at investigation | Both `andirit-src` and `andirit-tests`: **`Stale`**, reason `published analysis is incomplete; the graph must not be certified as current`; `indexedFiles: null`, `indexSizeBytes: null`; distinct publication identities/generations reported (`gen:2` / `gen:1`) |

## 2. Tools invoked and what they were used for

| Tool | Invoked | Real task | Outcome |
| --- | --- | --- | --- |
| `status` | yes (repeated across the investigation) | Freshness gate before relying on any answer; re-check after refresh attempts | Honest `Stale` with reason; `indexedFiles`/`indexSizeBytes` null; no remediation guidance |
| `search` | yes (default and `allow_stale`; several kinds) | Locate `Andirit.CodeGraphQueryService`, `FindSymbolAsync` callables; probe kind vocabulary | Default `require_current` returned 0 results with `truncationReason: "freshness_not_met"`; `allow_stale kind:"type"` found the service; `kind:"method"` returned 0; `kind:"symbol"` returned 5 `FindSymbolAsync` results reported as `kind:"callable"` |
| `explore` | yes | Neighborhood of `Andirit.CodeGraphQueryService` | declarationCount=1, referenceCount=18, callerCount=1; `truncation: true` (`node_limit`) |
| `navigate` | yes (containment; member seed attempt) | Containment of a type; qualified-member navigation | Containment returned a large node set (namespace, contained callables/fields) with `node_limit` truncation; member-seed navigation returned `symbol_not_found` |
| `impact` | yes | Change radius of a core query type | 5 `directlyAffected` with `PotentiallyBreaking`, `riskScore: 25`, empty `testImpact`, `node_limit` truncation |
| `inspect` | yes | Public surface of namespace `Andirit` | `no_public_surface`, empty `publicApi` |
| `refresh` | yes (earlier in the investigation) | Incremental refresh after source state settled | `success: true`, `outcome: "no-changes"`, yet `status` remained `Stale` with the incomplete-analysis reason; the final verification pass re-ran `status` but not `refresh` |

## 3. Tasks the graph materially assisted

- **Qualified-name discovery:** `search` with `allow_stale` located `Andirit.CodeGraphQueryService` and the five
  `FindSymbolAsync` callables in one call each; useful for orientation before source reading.
- **Change-radius sketch:** `impact` on a core type produced a bounded, severity-bearing candidate list
  (`PotentiallyBreaking`, riskScore) in a single call — consistent with the predecessor's highest-value finding.
- **Freshness honesty:** `status` refused to certify an incomplete analysis as current; this is the correct
  fail-closed behavior and prevented stale answers from being trusted.
- **Containment orientation:** `navigate` containment showed the shape of a type's members, useful for deciding
  where to read source next.

## 4. Fallbacks required (source inspection)

- Implementation bodies and exact semantics of query/publication code (graph gives identities/counts, not code).
- Interface-implementation and type-edge relationships (predecessor L-02: `navigate` from a type returns no
  edges; resolved edges join callables/members).
- Public API surface (`inspect` returned `no_public_surface`; predecessor L-01).
- Configuration files (`appsettings.json`, `opencode.json`) — not indexed (predecessor L-05 extension).
- Anything requiring positional record-parameter identity (predecessor L-05).
- Test coupling by file read (`impact.testImpact` empty where witnesses read shipped config; predecessor L-06).

## 5. Incorrect, incomplete or misleading results observed

| # | Observation | Assessment |
| --- | --- | --- |
| D-01 | Both repositories `Stale` with "published analysis is incomplete"; default `require_current` search refuses with `freshness_not_met`; incremental `refresh` reported `no-changes` without reaching `Current` and without explaining why | Operational gap (OPS-01). The refusal itself is correct behavior; the missing part is a truthful, actionable path to `Current` and diagnostics that distinguish incompleteness from staleness |
| D-02 | `search kind:"method"` returned 0 while the same target resolved as `kind:"callable"`; advertised kind vocabulary does not match returned kinds | Contract/ergonomics defect or undocumented vocabulary (OPS-02); a zero result is indistinguishable from "does not exist" for an agent that does not cross-check |
| D-03 | `search allow_stale` reported `truncated: true`, `truncationReason: "node_limit"`, `totalCount: 1`, `hasMore: true` for a single result | Truncation metadata internally inconsistent; agents cannot tell whether more results exist (OPS-02) |
| D-04 | `navigate` from a fully qualified member name returned `symbol_not_found` with no hint that a type seed is required | Confirms predecessor L-04; error message gives no remedy (OPS-02) |
| D-05 | `inspect` on a namespace returned `no_public_surface` with empty `publicApi` | Confirms predecessor L-01; honest but valueless for C# project files (OPS-02) |
| D-06 | `impact` returned empty `testImpact` for a type whose regression witnesses read files rather than call methods | Confirms predecessor L-06; graph cannot see file-read coupling (OPS-02/OPS-05 documentation) |
| D-07 | `status` `indexedFiles`/`indexSizeBytes` null | Deliberate and honest (predecessor L-03); kept as a limitation, not a defect; OPS-05 must not fabricate counts |
| D-08 | `explore`/`navigate`/`impact` responses carried `node_limit` truncation even for small result sets | Truncation semantics need clearer reporting so agents do not over- or under-trust coverage (OPS-02) |
| D-09 | Version metadata drift (preview.10 README / preview.11 Abstractions / preview.12 server+tools / preview.12-wpnr01 global tool) | Not an MCP protocol defect but an adoption/trust hazard (OPS-03) |

Predecessor limitations L-01..L-07 were re-confirmed or remain relevant; DEF-OA04 (`repositoryId` discoverability)
was remediated before this commission, and explicit `repositoryId` was used where multi-repository scope mattered.

## 6. Friction

- **Freshness dead end:** the most common friction. An agent cannot obtain default (current) answers for the
  repository's own source, and refresh does not explain or resolve the state. Every useful query required
  `allow_stale`, which changes the trust model of the answer.
- **Vocabulary guesswork:** kind values (`method` vs `callable`), seed rules (type vs member) and truncation flags
  require source knowledge or predecessor-ledger knowledge to use correctly.
- **Zero-result ambiguity:** several zero results (kind mismatch, unscoped search historically, config files) are
  indistinguishable from absence without cross-checks.
- **Version ambiguity:** four different version strings across artifacts make "which server am I talking to?"
  harder to answer than it should be.

## 7. Genuine star ratings (1-5, this commission's observed experience)

Ratings reflect usefulness **as observed in this session**, including the stale-state constraint; they are not
product-quality verdicts and not comparative claims.

| Tool | Stars | Explanation |
| --- | --- | --- |
| `status` | ★★☆☆☆ (2/5) | Honest fail-closed reporting and truthful null fields are valuable; but it reports an unactionable `Stale` reason, gives no remediation path, and refresh no-changes did not converge — an operator cannot tell what to do next |
| `search` | ★★★☆☆ (3/5) | Genuinely useful qualified-name discovery with explicit `repositoryId` scoping and `allow_stale`; docked for the freshness dead end by default, kind-vocabulary mismatch, and inconsistent truncation metadata |
| `explore` | ★★★☆☆ (3/5) | One-call neighborhood counts (declaration/reference/caller) were materially useful for orientation; docked for node_limit truncation opacity and type-centric shape |
| `impact` | ★★★☆☆ (3/5) | Single-call bounded change radius with severity and risk score matched predecessor's highest-value finding; docked for empty `testImpact` on file-coupled tests, type-seed limits and truncation opacity |
| `navigate` | ★★☆☆☆ (2/5) | Containment works, but type seeds return no edges, member seeds fail with `symbol_not_found`, and large outputs truncate; using it correctly requires knowing undocumented rules |
| `inspect` | ★☆☆☆☆ (1/5) | Returned `no_public_surface` with an empty surface for a C# namespace; honest but provided no usable value in this session |
| `refresh` | ★★☆☆☆ (2/5) | Reported success and a truthful `no-changes` outcome, but left the repository `Stale` with no explanation; an operator cannot distinguish "nothing to do" from "analysis incomplete" |

Aggregate observation (not a score): the tool set is honest and bounded, and two tools (`search`, `impact`) were
materially useful even under the stale constraint; the adoption blocker is operational (freshness path, contract
clarity), which is exactly why Wave 0 prioritizes OPS-01/02/05.

## 8. Improvement suggestions (for OPS-01/02/03/05 and COMP-06; not implemented here)

1. **OPS-01:** diagnose why published analysis stays "incomplete" for this repository's own trees; make refresh
   converge to `Current` or make the refusal diagnostics explain the exact incompleteness and the action required;
   never weaken fail-closed freshness semantics.
2. **OPS-02:** align the advertised kind vocabulary with returned kinds (or document aliases and accept
   `method`/`class` as inputs); make qualified-member seeds work or return an actionable error; fix truncation
   metadata consistency (`truncated`/`totalCount`/`hasMore`); translate `inspect` namespace targets into the
   project-scoped public surface or document the boundary precisely.
3. **OPS-05:** structured status reasons (incomplete vs stale vs scope vs coverage), refresh-outcome semantics,
   and content-safe diagnostics; keep `indexedFiles` null honesty.
4. **OPS-03:** reconcile package versions/README/shipped defaults; document the version-skew policy for
   `Andirit.Mcp.Abstractions` or align it.
5. **Documentation:** update tool descriptions and `docs/mcp-operational-guide.md` with the seed/kind/truncation
   rules discovered here; correct the stale "no MCP surface exists today" claim (SAR-D11 S-01).
6. **COMP-06:** re-run the minimal-MCP-surface evaluation against the real server and these observations rather
   than the pre-server premise.

## 9. What this report does not claim

- No productivity or speed claim; the formal controlled study remains OPS-04/COMP-03.
- No claim that any observation is a production defect until reproduced and scoped by an authorized commission.
- No corrective implementation, configuration change or package publication was performed.
- Ratings are this session's observed experience under a `Stale` baseline; they may change once OPS-01 lands.
