# D-LR031 — ANDIRIT-LANGUAGE-COMPETITIVE-01 execution package

**Status:** execution-ready successor charter, prepared 2026-12-11 · **Not
authorized for execution by ANDIRIT-LANGUAGE-REGISTRY-01.**

## 1. Objective

Produce a reproducible, evidence-bounded comparison of Andirit's language
intelligence capabilities against comparable systems, covering overlapping use
cases with explicit capability definitions. No superiority claim may be
published without independently established evidence, and absence of
documentation is never proof that a competing product lacks a capability.

## 2. Comparator categories to distinguish

1. Compiler-backed language intelligence (language services built on
   compilers).
2. Language server implementations (per-language protocol servers).
3. Structural indexing systems (syntax-only indexing/search).
4. Code graph and repository intelligence systems.
5. Agent-oriented repository exploration tools.
6. MCP-based repository intelligence tools.

Within each category, select comparators only against the use cases in §4.

## 3. Methodology requirements

1. **Pinned comparator versions and configurations** recorded before probing.
2. **Reproducible source corpora** with pinned revisions; multi-project
   examples where the capability under test is cross-file.
3. **Supported language configurations** recorded per comparator (languages,
   dialects, versions).
4. **Documented public capabilities** collected first, then
   **independently executed capability probes** where practical.
5. **Result correctness** judged against independently reviewable expected
   answers, not against either implementation's output.
6. **Symbol identity and resolution quality**, **graph and relationship
   fidelity**, **query expressiveness**, **incremental update behavior**,
   **evidence traceability**, and **agent usability/context efficiency** where
   applicable, each with explicit measurement definitions.
7. **Known environmental constraints** recorded (platform, network, licensing,
   scale limits).

## 4. Initial assessment matrix (from the registry `competitiveAssessments`)

| Registry id | Question | Method constraint | Status |
| --- | --- | --- | --- |
| `comp-01` | C# resolved-answer precision/recall and honest-omission reporting vs an independent oracle | Independently reviewable expected answers | not-started |
| `comp-02` | EC-6D interface-impact answer shape vs type-server find-implementations on the pinned website corpus | Pinned commit; answer classes; no speed claims | not-started |
| `comp-03` | Measured indexing/query cost on representative corpora | Baselines before thresholds | not-started |
| `comp-04` | Whether the evidence-quality contract maps to concepts users of comparable tools rely on | Study; no marketing conclusions | not-started |
| `comp-05` | Verse structural coverage vs available local `.verse` tooling | Public, locally runnable facts only; non-affiliation statement | not-started |
| `comp-06` | Minimal MCP surface an agent host would need | Design-only; MCP stays behind its roadmap gate | not-started |

## 5. Result classification rules

- **Confirmed differentiation** — supported by independently executed probes on
  both sides.
- **Comparable capability** — both sides demonstrably provide it for the use
  case.
- **Documented competitor capability** — claimed by comparator documentation
  only, not probed.
- **Independently demonstrated competitor capability** — probed.
- **Unknown competitor capability** — cannot be established; recorded as
  unknown, never as absent.
- **Inapplicable comparison** — the use case does not apply to the comparator.

## 6. Boundaries

- No publication of superiority claims under any intermediate state.
- No network-dependent probing without an explicit authorization for that
  commission.
- Cost measurements are noisy by construction; record environments and repeat
  counts rather than single numbers.
- Results must reference registry capability identifiers so claims map to the
  canonical claim set.