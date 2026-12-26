# SAR-D09 - Research brief: R-INT-01

**Successor commission:** `ANDIRIT-FSHARP-VBNET-AND-MANAGED-NATIVE-SEMANTIC-INTEROPERABILITY-FEASIBILITY-01`  
**Short ID:** R-INT-01  
**Prepared by:** `ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01`  
**Status:** prepared, not commenced, not authorized by this commission  
**Independence:** may run in parallel with R-COMP-01 (`SAR-D08`). Neither commission depends on the other.

## 1. Purpose

Establish evidence-based feasibility for three coupled areas of the managed .NET roadmap:

1. **F# and VB.NET language providers** (MGD-01/MGD-02): what deterministic structural and semantic facts are
   reachable within Andirit's plugin contract, identity/capability rules and evidence law, at what cost.
2. **Cross-language .NET semantic interoperability** (MGD-03, LI-CS-05, MGD-04): whether C#/VB.NET/F# symbol
   identity, attribution and compilation-context validity can be resolved across projects without silent
   name-matching, and how multi-TFM/RID/BCL context correctness (MGD-04) constrains it.
3. **Managed/native semantic interoperability** (INT-01..INT-04): declared managed-side P/Invoke/native-boundary
   facts, conservative ABI/marshalling modeling, and target binding over compile-database/build metadata.

The commission validates scope, provider technology options, identity mappings and honest limits. It does not
implement providers.

## 2. Scope

### In scope

- **F# feasibility (H-07):** provider/tooling options (e.g., F# compiler services, tree-sitter, metadata-only),
  fixture feasibility for modules/namespaces/types/attributes, identity and capability mapping, cost/limit
  assessment. Alternative: metadata-only F# public surface paired with C# semantic graph.
- **VB.NET feasibility (H-08):** Roslyn language-services reuse boundary, VB-specific syntax/identity divergences
  from C#, fixture feasibility, cost/limit assessment. Alternative: metadata-only VB public surface.
- **Cross-language .NET interop (H-09):** cross-language symbol identity contract, attribution rules,
  compilation-context validity/invalidation, signature-role semantics (LI-CS-05 inputs), negative ambiguity
  fixtures.
- **Managed-side interop precedence validation (H-10):** confirm INT-01 (declared DllImport/LibraryImport facts)
  is independently deliverable in Wave 1 without F#/VB or native providers; define the declared-fact vocabulary,
  evidence labels and the boundary where target binding must not be claimed.
- **ABI/marshalling modeling (H-11):** conservative type/layout/calling-convention/platform matrix with honest
  unknowns; no native execution.
- **Native target binding (H-12):** compile_commands.json / build-metadata binding feasibility with explicit
  platform/library evidence and unmatched states; no vendor source ingestion, no build execution, no network.
- **Multi-TFM/RID/BCL correctness (H-13):** C#-first analysis-context contract versus the documented
  `TRUSTED_PLATFORM_ASSEMBLIES` host-runtime limitation; feeds MGD-04 in Wave 2.
- **Consumer prioritization (H-14):** recorded consumer demand for F#/VB/native interop versus the approved
  Python/Java/Go/Rust/Kotlin expansion order; output is a proposed reprioritization decision, never automatic.

### Out of scope

- Implementing providers, changing public APIs, publishing packages, editing production code/tests.
- Native-language provider selection beyond what INT/NTV feasibility requires (NTV-01..05 remain owner-gated).
- Compiler-intelligence/AI corrective workflows (R-COMP-01). This commission's results must not be used to
  invalidate or defer the compiler-intelligence track, and vice versa.
- Reviving rejected candidates: autonomous fix application (AIC-05), embeddings (LTI-05), query DSL (LTI-06).

## 3. Research questions and hypotheses

| ID | Question / hypothesis | Linked features | Verdict shape |
| --- | --- | --- | --- |
| H-07 | Can an F# provider deliver useful bounded structural/semantic facts within the plugin contract at acceptable cost? | MGD-01, MGD-03 | admit / metadata-only / unsupported |
| H-08 | Can VB.NET reuse Roslyn language services sufficiently without assuming C# parity? | MGD-02, MGD-03 | admit / metadata-only / unsupported |
| H-09 | Can cross-language .NET interop preserve provenance and context validity without silent name-matching? | MGD-03, LI-CS-05 | feasible / bounded / metadata-only |
| H-10 | Is managed-side P/Invoke extraction useful and independently deliverable before full cross-language .NET support? | INT-01, INT-02 | confirm DEC-05 / re-sequence with recorded reason |
| H-11 | Can ABI/marshalling compatibility be modeled conservatively with honest unknowns? | INT-02, INT-03 | admit / declarations-only |
| H-12 | Can managed-to-native target binding use compile-database/build metadata with evidence and no vendor source? | INT-03, INT-04, NTV-01/02 | admit / keep facts separate |
| H-13 | Can multi-TFM/RID/BCL context correctness improve for existing C# without new language providers? | MGD-04, DI-1, DI-2 | proceed Wave 2 / keep documented limitation |
| H-14 | Does consumer demand justify F#/VB/native interop over the approved language expansion order? | MGD-01/02, NTV-01/03/04 | proposed reprioritization decision |

## 4. Method constraints

1. **Deterministic evidence only.** `Resolved`, `Structural`, `Derived` and `Inferred` remain classifications of
   how evidence was established; no name matching may promote a fact to resolved, and no probabilistic confidence
   is allowed (evidence-quality ADR).
2. **Fail closed.** Aliases, shadowing, re-export/dynamic forms, ambiguous assemblies, stale assets, missing
   compile databases and unsupported project formats must yield unknown/unmatched states, never guessed targets.
3. **Local-only inputs.** Read local restore assets, metadata and build metadata; never run NuGet restore, never
   download packages, never execute builds or native code as a side effect.
4. **Fixture-first.** Every feasibility claim needs pinned fixtures (positive and negative) and a recorded
   evidence boundary; macro/type-provider/generated-source cases are first-class negatives.
5. **Provenance preservation.** Cross-language facts must carry language, provider/version, compilation context
   and publication identity; a package version must never silently bind to an unrelated working-tree checkout.
6. **Cost honesty.** Report implementation and maintenance cost estimates with the evidence that produced them;
   no calendar promises.
7. **Read-only.** Research output is feasibility evidence and scope proposals; no source mutation, no public API
   changes.

## 5. Deliverables

1. Managed-language provider feasibility assessment (F#, VB.NET) with recommended bounded feature lists,
   provider technology options (if any), identity/capability mapping requirements and explicit limits.
2. Cross-language .NET interop design note: identity contract, context-validity rules, signature-role semantics
   inputs (LI-CS-05), negative-case corpus plan.
3. Managed/native interop feasibility note: declared-fact vocabulary for INT-01, ABI modeling scope for INT-02,
   target-binding contract for INT-03, end-to-end query shape for INT-04.
4. MGD-04 analysis-context contract proposal for multi-TFM/RID/BCL correctness (C#-first).
5. H-14 consumer-prioritization note with a proposed (not executed) reprioritization decision against the
   approved Python/Java/Go/Rust/Kotlin order.
6. Evidence package under the successor commission's own evidence directory with reproducibility pins.

## 6. Negative-result isolation (mandatory)

- A negative F# verdict (H-07) must not block VB.NET (H-08), managed-side interop (H-10), MGD-04 (H-13), C#
  priorities, or Wave 0 operational work.
- A negative VB.NET verdict (H-08) must not block F#, managed-side interop, or cross-language interop for the
  remaining providers.
- A negative cross-language interop verdict (H-09) limits MGD-03 to metadata-only facts; it does not invalidate
  INT-01..INT-04 or the managed C# waves.
- A negative managed-side interop verdict (H-10) would re-sequence INT-01 with a recorded reason; it does not
  affect R-COMP-01 or operational adoption.
- R-INT-01 results never gate R-COMP-01 and vice versa; the two commissions may run in parallel from this roadmap.

## 7. Relationship to other work

- **R-COMP-01:** parallel and independent. May share methodology (pinned fixtures, oracle rules) but no hard
  dependency. COMP landscape evidence may inform H-14 prioritization if available.
- **LI-ALL-01 (capability catalog):** MGD/INT candidates bind to the catalog format once it exists; this research
  should specify required capability/identity extensions rather than assume them.
- **NTV-01 (C/C++ structural + compile database):** INT-03 target binding depends on NTV-01 facts; coordinate
  compile-database fixture policy if both commissions run.
- **MGD-04:** is a Wave 2 core correctness item for existing C#; H-13 evidence should be actionable even if all
  provider hypotheses fail.

## 8. Suggested first steps (for the successor commission, when authorized)

1. Confirm scope with the owner: which of F#, VB.NET, interop and ABI work are mandatory vs optional; pin
   fixture repositories/solutions.
2. Run H-13 (MGD-04 context contract) first: cheapest, highest immediate correctness value for existing C#.
3. Run H-10 (managed-side interop vocabulary) next: validates DEC-05 and unblocks a Wave 1 slice.
4. Assess F# and VB.NET provider options against fixtures; record limits explicitly.
5. Draft the cross-language identity/context contract and negative corpus plan.
6. Write the H-14 prioritization note and the staged admission recommendation for MGD-01/02/03 and INT-01..04.
