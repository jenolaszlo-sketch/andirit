# D-CI23 — Consolidated development roadmap (single ordered; NO commission initiated)

**Commission:** ANDIRIT-MCP-CANONICAL-INTEGRATION-01 — **Date:** 2026-12-13
**Status:** roadmap only. Implementation of any item below is **not authorized** by this
commission (charter §14).

## Ordered roadmap

### 1. ANDIRIT-MCP-CONTRACT-ASSURANCE-01 (next candidate — owner's preferred direction)

The owner's Option C decision (charter §4.2) makes this the preferred successor. Scope:

- Orthogonal **temporal freshness** vs **semantic completeness** (so an incomplete-but-current
  analysis is distinguishable from a complete-and-current one without conflating either with
  source staleness) — the present baseline deliberately keeps P-CC01 Option A (D-CI08 §P-CC01);
  this commission implements the owner's future architecture.
- **Structured ambiguity contract** for repository selection: replace silent
  first-repository selection with an explicit ambiguity error/choice (charter §4.3 records the
  requirement; the current discipline — supply `repositoryId` explicitly — remains in force
  until then).
- Query-specific assurance/advisability metadata.
- Advertised-schema vs implementation parity checks.
- Transport-level contract witnesses (stdio JSON-RPC).
- Authoritative repository-scoped telemetry (`indexedFiles` etc.) where feasible — replacing
  the ratified `null` (charter §4.4) rather than fabricating counts.
- Agent-visible distinction between empty, incomplete and unavailable results.
- Historical residual input: protocol completeness (`shutdown`) decision (D-CI06 decision 4).

### 2. ANDIRIT-MCP-PUBLICATION-01

- Frozen canonical package candidate; package identity/version decision — including the
  recorded note that public library packages already exist at `0.2.0-preview.9` while
  `Andirit.Mcp.*` is absent (D-CI16): decide same-version coexistence vs a coordinated bump.
- Supply-chain and package provenance verification.
- Explicit owner publication authorization (the withheld decision).
- Public registry publication; independent public retrieval; Windows + Linux public-consumer
  verification (incl. native/hosted Linux beyond WSL2 — boundary recorded in D-CI18);
  publication reconciliation and recovery guidance.

### 3. ANDIRIT-AGENT-EFFECTIVENESS-01

- Controlled comparative evaluation of coding agents with and without Andirit: token
  counts, tool calls, exploration depth, task completion time and accuracy, unsupported
  conclusions, indexing/refresh overhead, storage/memory, amortization across repeated tasks.
- Include workloads where Andirit is expected to help and where it may provide little benefit.
- No success claims from this commission: Phase H requalification recorded genuine
  interactions (D-CI20), **not** a controlled effectiveness experiment.

### Historical/administrative items (no new commission required unless owner directs)

- Worktree retirement decisions (D-CI03 register).
- Unrecovered operational-adoption verbatim requirements (D-CI05) — remains a historical
  governance qualification unless the owner supplies the original brief.
- Cross-repository adoption proposal (D-CI06 decision 8) — proposal only.

## Ordering rationale

Contract assurance precedes publication because the owner identified Option C as the
preferred architectural direction and because honest repository-selection and freshness
semantics are prerequisite to a public contract; agent effectiveness follows publication so
the evaluation measures the shipped consumer experience.