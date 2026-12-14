# D-AA07: Downstream integration architecture

**Date:** 2026-12-14

## 1. Responsibility boundary

| Responsibility | Owner | Rationale |
|---|---|---|
| Mutation-result normalization | **Penghou** | generic; contract-bound |
| Independent result reconciliation | **Penghou** | must not be duplicated downstream (D-AA12) |
| Evidence-contract validation | **Penghou** | generic |
| Policy evaluation | **Penghou** | generic mathematics; Andirit supplies the inputs |
| Execution-outcome classification | **Penghou** | the RL-02 correction; engine-specific and qualified |
| Evidence sealing / verification | **Penghou** | generic |
| Reusable workflow orchestration | **Penghou** | published, immutable |
| Component inventory | **Andirit** | repository knowledge |
| Native engine configuration | **Andirit** | stryker-config per component |
| Test-project selection | **Andirit** | repository knowledge |
| Component-tier assignment | **Andirit** | governance ownership (see §3) |
| Repository-specific policy | **Andirit** | thresholds; Stage 1 carries none |
| Platform applicability | **Andirit** | per the engine limitation matrix |
| Test-quality remediation | **Andirit** | successor commission |
| Survivor interpretation | **Andirit** | domain knowledge |

No generic Penghou functionality is duplicated inside Andirit. No Andirit
assumption enters Penghou.

## 2. Dependency direction

```
Andirit production components
  -> Andirit test suites + stryker-config.json (Andirit-owned)
  -> native mutation engine (Stryker.NET 4.2.0, pinned by Andirit)
  -> raw mutation evidence
  -> Penghou.MutationHarness.Tool 0.1.0-preview.6 (nuget.org, immutable version)
  -> normalize -> independent reconcile -> policy -> seal -> verify
  -> Andirit quality baseline + governance decision
```

Dependency direction is strictly one-way. Andirit consumes a published artifact;
Penghou does not reference Andirit.

## 3. Component-tier policy (Andirit-supplied, addressing DISC-02)

The predecessor handoff carried no component-tier thresholds because none exist
upstream (D-AA02, DISC-02). Andirit therefore supplies its own tier policy, and
the governance rule is applied as written: **a component's tier is assigned by
criticality, never by its current mutation score.**

| Tier | Assignment basis | Andirit components |
|---|---|---|
| Tier 1 — contract | public API surface other packages compile against | `Andirit.Abstractions`, `Andirit.Mcp.Abstractions` |
| Tier 2 — core | graph model, providers, persistence | `Andirit`, `Andirit.CSharp`, `Andirit.LatticeDb`, `Andirit.TreeSitter`, `Andirit.Verse`, `Andirit.Refresh` |
| Tier 3 — surface | MCP tools and host behaviour | `Andirit.Mcp.Tools`, `Andirit.Mcp.Server` |
| Tier 4 — support | test-support libraries | `Andirit.Testing` |

**Stage 1 sets no numeric threshold.** Tier assignment records criticality so
that the successor remediation commission can introduce thresholds from measured
baselines rather than by fiat.

## 4. Evidence lifecycle and failure semantics

Every campaign produces, in order: a raw native report → a normalized record →
an independent reconciliation → a policy outcome → a sealed, verifiable evidence
manifest. Failure semantics follow the published contract: execution failure is
never a policy rejection; missing, malformed, tampered or stale evidence never
qualifies.

## 5. Maintenance responsibilities

Andirit owns: the tool version pin, the two stryker-config.json files, the
qualification workflow invocation, and the evidence directory.
Penghou owns: the package, the reusable workflow, and the measurement contract.