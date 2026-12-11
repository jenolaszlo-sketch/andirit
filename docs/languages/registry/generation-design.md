# D-LR015 / D-LR017 / D-LR018 — Generation design, tooling and determinism

**Status:** accepted, 2026-12-11 · **Commission:** ANDIRIT-LANGUAGE-REGISTRY-01.

## 1. Scope of generation (D-LR015)

Generated from the registry:

| Target | Region key | Source |
| --- | --- | --- |
| README §B common capability matrix | `common-matrix` | `commonCapabilities` cells, language order |
| `docs/languages/csharp.md` §5 table | `feature-matrix` | common cells + feature cells + language capabilities for the language |
| Same for `typescript.md`, `javascript.md`, `elixir.md`, `verse.md` | `feature-matrix` | idem |

Not generated (by design): README prose, profile narrative sections, the
backlog, the competitive inventory, the catalogue, qualification artifacts.
Rationale: these carry explanation, history and judgement; generating them would
require moving rich prose into structured fields, which the commission
discourages, and would reduce the documentation's usefulness.

Profile table structure: three sub-tables (common capabilities, catalogue
features, language-specific capabilities) plus a generated "Not applicable to
<language>" footer enumerating `notApplicableLanguages`. This preserves
completeness (every feature is accounted for) without 47-row tables of `NA`
cells.

## 2. Mechanism (D-LR017)

Tool: `tools/Andirit.LanguageRegistry` (net10.0 console, zero dependencies).

```
<!-- registry:begin <region> -->
<generated content>
<!-- registry:hash sha256:<64 hex> -->
<!-- registry:end <region> -->
```

- The hash covers the generated content between `begin` and `hash` markers
  (line endings normalized to LF for hashing).
- `generate` rewrites regions in place; content outside markers is copied
  verbatim.
- `generate --check` performs drift detection without writing.
- File line-ending style is detected and preserved (the repository uses CRLF).
- Fail-safe behaviour: missing, duplicate, reversed or unknown markers produce
  errors (never ambiguous partial rewrites); a document without its expected
  region fails validation rather than being silently created.

## 3. Determinism evidence (D-LR018)

| Check | Result |
| --- | --- |
| `generate` run twice on the same tree | Second run: `0 region(s) updated`; byte-identical files (SHA-256 compared per file) |
| `generate --check` after generation | `0 drifting regions` |
| Ordering | Rows follow registry array order; languages follow registry `languages` order; no sorting that depends on environment or locale |
| Hash stability | Content hashes are LF-normalized before SHA-256, so CRLF/LF history cannot change hashes |
| Idempotence under mutation | Control NC-19: a mutation outside the region is preserved verbatim and the region is regenerated with a fresh hash |

## 4. Maintenance procedure

1. Edit `docs/languages/capability-registry.json`.
2. Run `dotnet run --project tools/Andirit.LanguageRegistry -- generate`.
3. Run `validate` (must be clean) and `generate --check` (zero drift).
4. Run `controls` when validator behaviour is in question.
CI activation is a future recommendation (D-LR028); this commission did not
activate a workflow.