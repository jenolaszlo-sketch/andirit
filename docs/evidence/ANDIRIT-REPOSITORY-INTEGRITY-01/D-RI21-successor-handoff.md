# D-RI21: SUCCESSOR COMMISSION HANDOFF

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01

---

## 1. PENGHOU-MUTATION-WORKFLOW-SERVICING-01

**Address:** RC-03 — the released reusable workflow
(`mutation-qualification-reusable.yml` @ `884b5ec1869970ce4a0941a4b9be3962f1b697e9`)
hardcodes `dotnet build tests/NativeQual.Tests/NativeQual.Tests.csproj` in its
Stryker.NET pre-build step, with no controlling input, so a downstream repository
cannot invoke it from its own layout.

**Carried over unchanged from the predecessor commission.** Nothing in this
commission alters that analysis or its evidence.

**Retain RC-02 as an architectural clarification**, not an automatic product
defect: no upstream component-tier policy exists, so downstream repositories must
classify components themselves. Whether that is a defect or intended separation
of concerns is an upstream design decision.

**Scope reminder for the servicing commission:** Penghou is frozen for this
commission; the servicing commission is the authorised mechanism to change it.
Release at a new version with a new immutable tag. Do not modify
`0.1.0-preview.6`.

**New input from this commission:** the servicing commission should use the same
admission discipline when it changes Penghou — declare a scope, admit the staged
tree, admit the outgoing range, verify the published ref. The controls are
portable (D-RI17) and need no new dependency.

## 2. ANDIRIT-MUTATION-QUALITY-REMEDIATION-01

**Address, in this order:**

1. **Make `Andirit.Mcp.Server`'s test suite survive the engine's initial run.**
   The predecessor commission measured a campaign whose baseline is NOT MEASURED:
   engine exit 2 means the initial test run failed, and `break-on-initial-test-failure`
   defaults to true. A 0/80 kill ratio with 73 excluded mutants is the signature of
   an aborted run, not of a test suite that kills nothing. No honest number exists
   until this is fixed.
2. **Do not adopt the historical figures.** `Andirit.Mcp.Tools: 31.8%` and
   `Andirit.Mcp.Abstractions: 7.85%` are unsupported by any surviving record
   (D-RI18). Measure from scratch, and record engine, version, configuration
   identity, raw population, denominator definition and the raw report digest so
   the measurement is reconstructable.
3. **Investigate the 7 CompileError mutants** from the predecessor's campaign
   before treating any number as meaningful.
4. `Andirit.Mcp.Tools` has a corrected `stryker-config.json`; establish the first
   genuine baseline there. `Andirit.Mcp.Abstractions` has no mutation
   configuration at all — decide whether it warrants one before writing it.

**Constraint carried forward:** assign component tiers by criticality, never by
current score; Stage 1 sets no numeric threshold.

## 3. ANDIRIT incident remediation (owner decision, D-RI19)

Nothing was executed. Options C (precautionary rotation) then A (accept and
monitor) are recommended over B (history rewrite) unless the owner has evidence
that external retention is nil.

## 4. Operational notes for any successor working in this checkout

- **A concurrent commission may be active.** `scratch-pub/` appeared mid-commission
  and `main` advanced from `76ec7b6` to `0b69a84`. Always re-read the baseline
  before committing, and never assume the working tree is yours alone.
- **The active admission manifest is workstation-local** (excluded by
  `.git/info/exclude`). Create a new one per commission from
  `tools/repo-integrity/admission-manifest.example.txt`.
- **`core.hooksPath` points outside this repository.** If you enable the hooks
  with `git config core.hooksPath .githooks`, the identity hooks are chained, not
  replaced — do not "simplify" that away.
- **Do not stage, move, delete or tidy `fixtures/`, `scratch-cc/` or
  `scratch-pub/`.** The controls reject it, and it is not yours.