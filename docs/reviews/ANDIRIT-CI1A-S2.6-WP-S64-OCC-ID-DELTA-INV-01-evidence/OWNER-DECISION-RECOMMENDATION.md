# OWNER-DECISION-RECOMMENDATION — ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01

## Recommendation

**Accept disposition B — SUPPORTED WITH ADDITIONAL EXPLICIT QUALIFICATIONS**
(the disposition identified in this commission as the overall terminal
disposition), and record the six new qualifications (D-INV-01..06 /
Q-WAL-1..5, Q-FW-1..3, Q-PROV-1) as explicit, bounded operational constraints
on the R2 remediation.

## Why not the other dispositions

- **A (all established, unconditional) is not available**: correctness of the
  preflight's decision basis depends on an unenforced prerequisite (clean
  checkpoint / absence of WAL content authored by predecessor or non-Andirit
  writers), and refused writable opens of WAL-bearing stores physically mutate
  state before refusal. The commission's own rule forbids converting unenforced
  prerequisites into unrestricted acceptance.
- **C (mandatory defect) is not warranted**: in every experiment, including all
  heterogeneous WAL states, no incompatible store was granted writable access;
  the writable open re-derives the authoritative state and refuses before any
  Andirit-level write; no logical corruption, reinterpretation, or identity
  collision occurred; refused non-WAL stores are byte-identical before/after.
  The observed mutations are the engine's own recovery of already-committed
  durable intent, identical on successful opens.
- **D (inconclusive) is not warranted**: each mandatory invariant was either
  established or refuted with preserved, reproducible evidence; no targeted
  question remains open.

## Decision points for the owner (each optional, none blocking B)

1. **Q-WAL-1..3**: accept the operational contract "stores handed to Andirit must
   have no committed-uncheckpointed WAL content authored by a predecessor- or
   non-Andirit writer; a clean checkpoint or WAL absence at open time is the
   supported state" — or commission the bounded hardening: checkpoint-on-preflight
   is impossible (read-only non-mutation), so the realistic options are
   (a) preflight *detecting* a non-empty WAL and refusing/failing closed, or
   (b) accepting recovery-mutation-before-refusal as the qualified boundary.
   Both are small, targeted changes; neither is implemented here (no speculative
   remediation was authorized).
2. **Q-PROV-1**: decide whether an exact-object hosted rerun of `f8d03fa`
   (tree `85886a8`) is desired for the record. Existing hosted evidence
   establishes execution-relevant equivalence independently; a rerun would add
   exact-object assurance. Not required for closure under B.
3. **Q-FW-1**: accept pack-content integrity as a filesystem-trust assumption
   (Microsoft-signed SDK installations) or commission manifest-completeness
   enforcement for extra/unlisted files.
4. Preserve DF-1, F-S64E-03/04/05, R1-04/05 with their current release-gate
   implications; any continuation (historical-store campaign, D3, S6.4) requires
   its own commission.

## Minimum next commission (if the owner wants closure beyond B)

A single bounded commission: "WAL-ownership enforcement for the compatibility
preflight" — implement one of the Q-WAL-1 options, add regression coverage for
committed-uncheckpointed-WAL heterogeneous fixtures, and re-run the affected
subset (not the 1,059-test campaign). If the owner prefers no remediation, the
alternative next commission is archival: record this qualification package and
close R2 with the B qualifications attached.