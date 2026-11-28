# QUALIFICATION-CLASSIFICATION — INV-04

Classification of the remaining qualification boundaries and preservation of
open findings. No finding is closed, waived, downgraded or redefined by this
commission.

## 1. Single installed patch per `Microsoft.NETCore.App.Ref` family

**Classification: legitimate supported-scope boundary, with the selection rule
now independently exercised.**

- Machine state: exactly one patch per family (`8.0.31`, `9.0.20`, `10.0.12`) —
  confirmed by directory enumeration (`machine-readable/installed-packs.txt`).
- The selection algorithm (highest installed `major.minor` patch with a
  non-empty `ref/<tfm>`, tie-broken by directory ordinal) was targeted-tested in
  isolation: with `10.0.12` and a synthetic higher `10.0.20` present, the
  resolver selected `10.0.20` and produced the identical ReferenceSetHash
  (deterministic, content-equal).
- Residual unexercised matrix: highest-patch selection among packs whose
  *contents differ*, and multi-patch families on the qualifying machine. This is
  a scope boundary for the empirical campaign, not a correctness defect; the
  rule is proven and identity is content-bound, so a different patch yields a
  different, honest identity rather than a silent substitution.

## 2. Reference-pack root derived from the consumer runtime installation

**Classification: documented but unenforced assumption (supported scope), with
a portability/deferred-hardening aspect.**

- Implemented behavior (verified): `PacksRoot()` derives
  `<runtimeDirectory>/../../../packs` from the consumer runtime
  (`C:\Program Files\dotnet\packs` on this host); `DOTNET_ROOT/packs` is used
  only when the derived path does not exist. There is no validation that the
  root corresponds to a supported SDK layout, and no enforcement of a particular
  installation topology.
- Empirically, discovery path does not affect identity: the same pack content
  discovered through a different root produced identical reference-set hashes
  and descriptor digests (F-01).
- Consequence: the selected reference *content* is pack-bound and content-identi-
  fied; the discovery path is consumer-runtime-dependent. Supported scope:
  consumer-runtime-derived discovery on a machine with the support packs
  installed. SDK-derived roots, relocated roots, or pack-less hosts are outside
  the supported scope — a portability/hardening item, deferred (no campaign
  authorized).

## 3. Open findings — preserved, not closed

The following remain open with their established release-gate implications,
unchanged by this commission:

| ID | Item | Status after this commission |
|---|---|---|
| DF-1 | Broader durability/defect set | **Open** (not in this commission's scope; untouched) |
| F-S64E-03 | Open predecessor finding | **Open** (preserved) |
| F-S64E-04 | Open predecessor finding | **Open** (preserved) |
| F-S64E-05 | Open predecessor finding | **Open** (preserved) |
| R1-04 | Broader historical-store boundary | **Open** (preserved; INV-01 Q-WAL-1..4 delineate its WAL aspect but do not resolve it) |
| R1-05 | Broader historical-store boundary | **Open** (preserved) |

No S6.4 closure, D3 continuation, or owner acceptance is granted by this
commission.

## 4. Overall qualification classification

All investigated correctness invariants are established **within the explicit
operational contract** composed of the qualifications recorded in
`WAL-PREFLIGHT-INVESTIGATION.md` (Q-WAL-1..5), `FRAMEWORK-INVENTORY-INVESTIGATION.md`
(Q-FW-1..3) and `HOSTED-PROVENANCE-RECONCILIATION.md` (Q-PROV-1). The remaining
qualifications above are consistent with the R2 disposition B and do not, alone
or together, establish a mandatory correctness or provenance defect (disposition
C), nor do they leave a mandatory invariant unresolved (disposition D).