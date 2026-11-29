# STORAGE-DEPENDENCY-BOUNDARY — ANDIRIT-CI1A-S2.6-WP-S64-IMPL-01-R2

## 1. Status of the external storage dependency

**F-S64W-01 remains OPEN.** The native storage architecture investigation
(`LATTICEDB-STORAGE-ARCH-INV-01`) runs separately and is not awaited by this
commission. Nothing in this package closes, weakens, or reinterprets it.

## 2. Prohibited work — not performed

| Prohibited activity | Performed |
|---|---|
| WAL parsing / interpretation | ❌ none |
| WAL replay, checkpointing, retirement, truncation, repair | ❌ none |
| Native database-file recovery or direct persistence-internals inspection for workarounds | ❌ none (physical mirror census inspects ordinary, supported store state through the public binding) |
| LatticeDbSharp or native LatticeDB changes | ❌ none |
| Speculative dependency upgrade or second storage engine | ❌ none (LatticeDbSharp `0.2.0` retained) |
| Future storage API adapters against unapproved designs | ❌ none |
| Andirit-specific WAL workaround; modification of the R2 preflight for storage reasons | ❌ none |
| Competing storage architecture investigation | ❌ none |

## 3. Storage-dependent exclusions carried by this package

| D3 target | Why excluded | Where recorded |
|---|---|---|
| D3-07 known-failure under adverse storage conditions (commit-unknown/recovery claims beyond the accepted S6.2 scope) | Requires the unresolved authoritative-WAL contract (F-S64W-01) | `D3-05-06-REPLACEMENT-DELETION.md` §5 |
| D3-08 H1 historical copies (R1-04) | Historical stores' WAL state is not controlled by the current writer; non-mutating refusal for them is exactly F-S64W-01 | `D3-08-REOPEN-RESULTS.md` §1 |
| Adverse recovery / uncheckpointed incompatible-state inspection | F-S64W-01 | `D3-08-REOPEN-RESULTS.md` §1 |
| Any non-mutation claim for refused opens of WAL-bearing stores | F-S64W-01 (DELTA-INV-01 W-03/W-08/W-09) | `D3-08-REOPEN-RESULTS.md` §1 |

## 4. Storage capabilities the successor must provide (unchanged, restated)

Authoritative committed-state inspection including applicable WAL content (or
explicit refusal); non-mutating inspection; consumer-defined compatibility
validation before writable recovery; correctness-preserving validation→writable
transition; explicit failure on ambiguous integrity/recovery authority;
independently qualified recovery/checkpoint guarantees for Andirit's supported
scope. Recorded in full in `STORAGE-DEPENDENCY-RECORD.md` of the re-entry
package (seal `2e9e20d`).