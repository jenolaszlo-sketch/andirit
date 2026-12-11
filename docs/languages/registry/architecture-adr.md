# D-LR008 — Registry architecture decision record

**Status:** accepted, 2026-12-11 · **Commission:** ANDIRIT-LANGUAGE-REGISTRY-01.

## Context

The predecessor commission (ANDIRIT-LANGUAGE-INTELLIGENCE-01, disposition A)
established comprehensive documentation but left capability claims maintained by
hand across several documents: the README matrix, five language profiles, the
canonical feature catalogue, the improvement backlog and the competitive
inventory. Every capability statement therefore existed in two to five places,
with no mechanism to detect divergence — and its own verification report
recorded a changelog gap (V-01) exactly because no cross-document invariant
existed.

The successor task is to establish a single authoritative representation without
inventing a runtime subsystem.

## Decision

1. **One canonical JSON registry** at
   [`docs/languages/capability-registry.json`](../capability-registry.json),
   schema `1.0.0` (JSON Schema draft 2020-12), validated by a small console
   tool.
2. **Six logical populations in one document**: languages, providers, common
   capabilities, catalogue features, language-specific capabilities, evidence,
   improvements, competitive assessments. Separation was evaluated and rejected
   as unnecessary fragmentation at current volume.
3. **Human documentation keeps its job.** Profiles own explanation, examples,
   architecture and limitations; the registry owns status, evidence
   relationships, availability and dispositions.
4. **Deterministic generation** of structured matrices only: the README common
   matrix and each profile's capability table are generated from the registry
   into marked, hash-stamped regions. Everything else stays hand-written.
5. **A validator, not a framework.** A single net10.0 console project with zero
   third-party dependencies enforces the schema contract, relationship
   integrity, evidence file existence, release/lifecycle invariants and
   documentation consistency, with read-only, generate and controls modes.
6. **Controls qualify the validator.** 8 positive and 20 negative synthetic
   fixtures, executed in isolated temporary roots, with expected outcomes
   authored as an independent oracle.

## Alternatives considered

| Alternative | Why rejected |
| --- | --- |
| YAML instead of JSON | JSON has a formal schema story and in-box .NET support; no repository YAML toolchain convention exists. |
| Machine-readable registry as an Andirit runtime dependency | The commission forbids new runtime dependencies and runtime changes; the registry is documentation/engineering infrastructure. |
| Documentation generation framework / templating engine | Not justified by measured maintenance need at this volume; the commission requires existing tooling and measured justification. |
| Generating all documentation | Would strip the explanatory value the predecessor commission established; the commission requires generated sections to be narrowly scoped. |
| Multiple registry files by population | Rejected as premature fragmentation; a single file keeps identity checks trivially global. Splitting is a future decision recorded in [lifecycle-standard.md](lifecycle-standard.md). |

## Consequences

- Capability status has exactly one authoritative representation; generated
  sections cannot drift silently (hash-stamped regions + `generate --check`).
- A capability change requires a registry edit plus generation, which is more
  explicit than before — an intentional friction that prevents accidental claim
  inflation.
- The validator enforces *consistency*, not semantics; it cannot prove that a
  capability works. That boundary is documented and control-tested.

## Compatibility and preservation

- Predecessor commit `a22dbbd` was admitted and integrated into canonical
  `main` by fast-forward (documentation-only, 14 files).
- All predecessor identifiers (`LI-*`, `COMP-*`, catalogue feature IDs,
  `typescript.interface-binding`) are preserved; see
  [identity-policy.md](identity-policy.md).
- The pre-existing owner modification
  `tests/Andirit.TreeSitter.Tests/TreeSitterEcmaExportShapeTests.cs` was
  preserved uncommitted and excluded from the commission commit.