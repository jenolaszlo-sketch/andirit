# Phase G — Independent validator qualification

**Commission:** ANDIRIT-LANGUAGE-REGISTRY-01 · **Recorded:** 2026-12-11.
Deliverables: **D-LR022** (fixture specification), **D-LR023** (positive-control
evidence), **D-LR024** (negative-control evidence). Limitations are part of
[D-LR025](../../languages/registry/validator-contract.md).

## D-LR022 — Fixture specification

Controls execute via `dotnet run --project tools/Andirit.LanguageRegistry -- controls`.

- **Registry mutations** are applied to an in-memory JSON DOM (`JsonNode`) and
  materialized only inside an isolated temporary documentation tree; the canonical
  registry is restored after each mutation. The canonical repository is never
  mutated to demonstrate a defect.
- **Documentation controls** mutate a private copy of the documentation tree and
  restore the affected file.
- **Expected outcomes are the independent oracle:** each fixture's expected
  diagnostic code was authored from the validator contract
  ([D-LR020](../../languages/registry/validator-contract.md)), not derived from
  the validator implementation. The runner asserts that the expected code is
  present with `error` severity.
- **Isolation:** all controls run under
  `%TEMP%/andirit-registry-controls/<timestamp>/`, deleted after the run.

## D-LR023 — Positive-control results

| ID | Control | Result |
| --- | --- | --- |
| PC-01 | Canonical registry and documentation validate clean (`0 errors, 0 warnings`) | PASS |
| PC-02 | Benign capability-text edit remains valid (registry invariants clean; generated-doc drift is the expected regeneration signal, exercised by NC-13/PC-06) | PASS |
| PC-03 | Structural-only full support (`S` with `St` only) is accepted — no partial/upgrade classification is synthesized | PASS |
| PC-04 | Planned capability represented as `N` with an improvement reference stays valid | PASS |
| PC-05 | Unpublished capability with an explicit `repository-current` marker and note is valid | PASS |
| PC-06 | Generated documentation content is deterministic (two generation runs produce identical region bytes) | PASS |
| PC-07 | Language-specific exception (declaring a language not applicable) yields no false failure | PASS |
| PC-08 | Historical evidence with an older revision and `accepted-with-qualifications` status is admissible | PASS |

Result: **8/8 PASS**.

## D-LR024 — Negative-control results

All 20 commission-mandated negative controls were executed and rejected with the
expected diagnostic:

| # | Control | Expected code | Result |
| --- | --- | --- | --- |
| 1 | Duplicate feature identifiers | `REG-DUPLICATE-ID` | PASS |
| 2 | Missing language references | `REF-LANGUAGE` | PASS |
| 3 | Missing provider references | `REF-PROVIDER` | PASS |
| 4 | Unknown capability status | `CLS-INVALID` | PASS |
| 5 | Unknown evidence classification | `CLS-INVALID` | PASS |
| 6 | Broken capability relationships | `REF-CAPABILITY` | PASS |
| 7 | Missing evidence files | `EVID-FILE` | PASS |
| 8 | Unsupported capability upgrade (support without implementation) | `CLS-UPGRADE` | PASS |
| 9 | Unpublished capability presented as published | `LIFE-RELEASE` | PASS |
| 10 | Planned capability presented as implemented | `REL-CELL-COVERAGE` | PASS |
| 11 | Contradictory qualification status | `EVID-QUALIFICATION` | PASS |
| 12 | Missing required public matrix rows | `DOC-MISSING-ROW` | PASS |
| 13 | Stale generated documentation | `DOC-STALE-REGION` | PASS |
| 14 | Broken documentation links | `DOC-BROKEN-LINK` | PASS |
| 15 | Obsolete identifier reuse without migration | `REL-BINDING-CATALOGUE` | PASS |
| 16 | Malformed registry structure | `REG-STRUCTURE` | PASS |
| 17 | Missing generated-section markers | `DOC-MISSING-MARKER` | PASS |
| 18 | Duplicate generated-section markers | `DOC-DUP-MARKER` | PASS |
| 19 | Modification outside the authorized generated region | generation preserves outside content verbatim; region regenerated with a new hash; generation exits 0 | PASS |
| 20 | Claim labelled more strongly than admitted evidence permits | `EVID-CLAIM-EXCEEDS` | PASS |

Result: **20/20 PASS**. Total suite: **28/28 PASS**.

Two control-harness defects were found and fixed during qualification (cell
targeting in mutation selection; documentation-tree isolation), both
harness-side; no canonical data or documentation was altered to make a control
pass.

**Gate G-LR09 (Positive-Control Effectiveness): PASS.**
**Gate G-LR10 (Negative-Control Effectiveness): PASS.**
**Gate G-LR11 (Claim Integrity): PASS** — the validator's claims are bounded:
consistency and structure only; semantic correctness remains with independent
qualification (documented in D-LR025).