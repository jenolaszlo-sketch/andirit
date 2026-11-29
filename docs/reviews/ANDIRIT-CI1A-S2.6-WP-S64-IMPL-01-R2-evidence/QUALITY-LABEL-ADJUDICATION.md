# QUALITY-LABEL-ADJUDICATION — WP-01

## 1. The discrepancy

| Side | `depends-on` (project→project) | `imports` |
|---|---|---|
| Frozen D3 oracle ledger (`expected/*-graph.json`) | `structural` | `resolved` |
| Production output (candidate `f8c8a289`) | `resolved` | `resolved` |
| `docs/language-feature-matrix.md` (`relationship.depends-on`) | "S declared packages; **current C# project links use R** in its constructed context" | "`imports` remains **Structural**" |
| Historical accepted production evidence (S2.2, `0.2.0-preview.6`) | `Quality = Resolved` | `Quality = Resolved` |

## 2. Investigation

### 2.1 Intended semantics of the quality labels

From `CodeEvidence` (Abstractions, authoritative enum documentation):

- `Structural` — "The fact follows directly from source structure but has not
  been semantically resolved (declarations, containment, syntactic imports,
  structural invocations)."
- `Resolved` — "A language-aware provider resolved the identity or relationship
  with its semantic model, **relative to the analysis context it constructed**."

Quality therefore reflects **relationship provenance relative to the constructed
analysis context** — not symbol resolution in general, and not confidence.

### 2.2 Is `depends-on` project→project quality explicitly defined?

Yes, in the feature matrix: project links use **R** because the edge is only
created when the referenced project is in `availableCompilations`
(`GraphBuilder.AddProject`, `.Where(availableCompilations.ContainsKey)`) — i.e.
the relationship target was resolved within the run's constructed context.
Package `depends-on` is explicitly `Structural` (`AddEdge(..., evidenceQuality:
Structural)`), matching the matrix's "S declared packages".

### 2.3 Is the frozen ledger's expectation derived from the correct contract?

The D3 oracle (`d3-oracle/Program.cs`) labels every `depends-on` edge
`structural` by its own bucket rule ("It emits structural (`contains`,
`declares`, `depends-on`), semantic (`calls`, `references`, …)" — `corpus.md`).
That bucket grouping is the oracle's internal convention; it is **not** the
relationship-quality contract, and it is internally inconsistent: the same oracle
labels `imports` as `resolved`, contradicting the matrix's "`imports` remains
Structural" (and production, and historical accepted evidence).

### 2.4 Is the production default appropriate?

The `AddEdge` default is `EvidenceQuality.Resolved` (`GraphBuilder.AddEdge`
line 501). Call-site audit (all 9 relationship-emitting sites):

| Relationship | Quality | Source of value |
|---|---|---|
| `contains` (project→file, symbol→nested) | Structural | explicit |
| `declares` (file→symbol) | Structural | explicit |
| `depends-on` (project→package) | Structural | explicit |
| `depends-on` (project→project) | **Resolved** | default (matches the matrix) |
| `exercised-by` | Derived | explicit |
| `calls` (×3 sites), `references`, `inherits`, `implements` | Resolved | default (matrix: R-only for calls/references) |
| `imports` | **Resolved** | default (matrix says Structural — see finding F-S64I-01) |

The project→project default is therefore consistent with the documented matrix
and with historical accepted production evidence. No other relationship family
is affected by an *incorrect* default; the `imports` label is the single
documentation-vs-implementation inconsistency and is registered as a separate
finding (F-S64I-01) for owner adjudication — not corrected speculatively here.

## 3. Adjudication: **QL-C**

Both labelings are defensible only under their own documents, and the
comparison contract does not carry quality:

- `d3-case-matrix.md` D3-02 requires "Evidence `(kind, source, target, location)`
  compared, not counts alone" — the required evidence tuple **excludes quality**.
- The campaign comparator therefore treats quality as a **non-blocking advisory
  delta** (recorded per case with counts), exactly as the D3 known-delta rule
  provides.

**Consequences (no production correction authorized or needed):**

1. No production change. Production conforms to the feature matrix and to
   historical accepted evidence for `depends-on`.
2. No oracle-ledger mutation. The original frozen ledgers are preserved
   byte-identical; the quality column is advisory.
3. New finding **F-S64I-01** registered (quality-label governance across
   documents; owner adjudication; includes the `imports` matrix inconsistency).
4. The independent qualification commission must adjudicate the advisory quality
   deltas when it re-derives expectations (`INDEPENDENT-QUALIFICATION-HANDOFF.md`).

Observed advisory delta counts: C2 1, C4 2, C1 4, C1 variants 3–4, C3 1 — all the
`depends-on` project→project edges, all `structural`(ledger) vs `resolved`(census).