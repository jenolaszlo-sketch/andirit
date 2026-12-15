# D-RI18: HISTORICAL MUTATION CLAIM RECONCILIATION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01 (Phase H)
**Prepared for:** `ANDIRIT-MUTATION-QUALITY-REMEDIATION-01`

Scope: reconstruct the provenance of two figures attributed to earlier Andirit
commissions — `Andirit.Mcp.Tools`: 31.8%, `Andirit.Mcp.Abstractions`: 7.85%.
**No new mutation campaign was executed** and no threshold, tier or production
code was modified.

---

## 1. What was searched

| Search | Method | Result |
|---|---|---|
| The literal figures | `git grep` for `31.8` and `7.85` across **every tracked file at HEAD** | both appear, but only in unrelated contexts |
| `31.8` occurrences | inspected the matching files | manifest hashes, an ADR identifier, an evidence manifest checksum — never a mutation score |
| `7.85` occurrences | inspected the matching files | the digits of `87.85` (a **line-coverage** figure in CI qualification records) and similar — never a mutation score |
| A mutation-score record | `git grep` for mutation-score patterns across tracked docs | **none found** |
| Native engine output | search for `StrykerOutput`, `mutation-report` in tracked files and on disk | **none** — no native engine output has ever been produced on this workstation |
| A mutation-test project | `tests/Andirit.Mcp.ToolsMutation.Tests` | exists; see §3 |

## 2. Why no native measurement on these components is possible from the recorded configuration

Both `src/Andirit.Mcp.Tools/stryker-config.json` and
`src/Andirit.Mcp.Server/stryker-config.json` were written with **StrykerJS**
configuration keys. Stryker.NET 4.2.0 rejects the entire file
(`"test-runner" was found in the config file`), so the engine exits before
producing any report. The predecessor commission demonstrated this in a hosted
run: exit status 1, no report at all. Any native campaign against
`Andirit.Mcp.Tools` using the committed configuration therefore could not have
completed — before the configuration was corrected by that commission.

## 3. What `Andirit.Mcp.ToolsMutation.Tests` actually is

It is **not** a Stryker.NET campaign. Its own comment describes it as
"H03 in-process assurance suites: the strongest Tools mutation test population",
and it is an ordinary xUnit project that:

- compiles the `.cs` sources of **three other test suites** into one assembly
  (`Andirit.Mcp.SemanticAssurance.Tests`, `Andirit.Mcp.FreshnessAdversarial.Tests`,
  `Andirit.Mcp.IsolationAdversarial.Tests`), and
- references the production projects under test.

The compiled population is **5 source files** in total. There is no engine, no
mutant population, no kill/survive classification and therefore no denominator
from which 31.8% or 7.85% could be computed by an engine.

## 4. Classification of the two figures

| Claim | Classification | Basis |
|---|---|---|
| `Andirit.Mcp.Tools` 31.8% | **unsupported by any surviving record** | no score record, no engine output, no denominator definition |
| `Andirit.Mcp.Abstractions` 7.85% | **unsupported by any surviving record** | same; the component does exist (`src/Andirit.Mcp.Abstractions`) but has no `stryker-config.json` and no recorded campaign |

The available evidence is insufficient to classify either figure as a genuine
native mutation measurement, and equally insufficient to prove that no such
measurement ever existed. Two possibilities remain open and cannot be
distinguished from surviving records:

1. The figures came from a **different mechanism** — a manual count, an
   earlier engine version whose artifacts were never committed, or an
   in-process suite run described loosely as "mutation testing".
2. The figures are **unsupported historical assertions** that were repeated
   without an archived measurement.

Either way they are **not valid baselines**: a number without a recorded
engine, configuration, population and denominator cannot be compared with a
future measurement, and comparing against it would be comparing against noise.

## 5. Handoff to `ANDIRIT-MUTATION-QUALITY-REMEDIATION-01`

1. **Do not adopt 31.8% or 7.85% as baselines.** Measure from scratch.
2. `Andirit.Mcp.Tools` has a corrected `stryker-config.json`; a genuine baseline
   can now be established there first.
3. `Andirit.Mcp.Abstractions` has **no** mutation configuration at all. Decide
   whether it warrants a campaign before writing one.
4. The first measurement must record engine, version, configuration identity,
   raw population, denominator definition and the raw report digest, so that a
   future commission can reconstruct it — which is exactly what the historical
   figures fail to do.
5. The predecessor commission's finding stands and is the blocker to fix first:
   the measured component's *initial test run* fails under the engine, so no
   honest number exists until that is resolved.