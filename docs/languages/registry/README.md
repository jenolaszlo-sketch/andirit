# Language capability registry — package index

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-01 · **Baseline:** commit at commission
candidate · **Release:** `0.2.0-preview.9`.

This directory holds the canonical machine-readable representation of Andirit's
language intelligence capabilities and the governance rules around it.

| File | Role |
| --- | --- |
| [`capability-registry.json`](../capability-registry.json) | Canonical registry: languages, providers, common capabilities, catalogue features, language-specific capabilities, evidence, improvements, competitive assessments |
| [`capability-registry.schema.json`](capability-registry.schema.json) | JSON Schema (draft 2020-12) contract for the registry; schema version `1.0.0` |
| [`architecture-adr.md`](architecture-adr.md) | D-LR008: registry architecture decision record |
| [`semantic-contract.md`](semantic-contract.md) | D-LR009: capability and evidence semantic contract |
| [`identity-policy.md`](identity-policy.md) | D-LR011: identity, migration and compatibility policy |
| [`ownership-matrix.md`](ownership-matrix.md) | D-LR014: canonical ownership and documentation responsibility matrix |
| [`generation-design.md`](generation-design.md) | D-LR015/017/018: generation design, tooling, determinism evidence |
| [`validator-contract.md`](validator-contract.md) | D-LR020/021/025: validator contract, diagnostic catalog, invocation guide, limitations |
| [`lifecycle-standard.md`](lifecycle-standard.md) | D-LR026/027/028: capability lifecycle standard, Penghou alignment, future automation |
| [`successor-elixir-modernization.md`](successor-elixir-modernization.md) | D-LR030: ANDIRIT-ELIXIR-MODERNIZATION-01 execution package |
| [`successor-competitive-assessment.md`](successor-competitive-assessment.md) | D-LR031: ANDIRIT-LANGUAGE-COMPETITIVE-01 execution package |

Tooling: [`tools/Andirit.LanguageRegistry`](../../../tools/Andirit/LanguageRegistry)
(`validate`, `generate`, `controls` commands). The registry is engineering and
documentation infrastructure: no Andirit runtime project, package, store schema
or public API depends on it.

## Operating rules (summary)

1. **The registry is authoritative** for capability status, evidence
   relationships, release availability and improvement dispositions.
2. **Human documentation is authoritative** for explanation, examples,
   architecture and history.
3. **Generated sections are generated**: never hand-edit a region between
   `registry:begin`/`registry:end` markers; edit the registry and regenerate.
4. **Validation gate:** `validate` must be clean and `generate --check` must
   report zero drift before a capability-affecting documentation commit.
5. **Controls:** the 28 positive/negative controls must pass; they qualify the
   validator, not the product.

Full rules: [lifecycle-standard.md](lifecycle-standard.md).