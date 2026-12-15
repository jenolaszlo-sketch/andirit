# D-RIC24: PROPOSED PENGHOU SUCCESSOR COMMISSION

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase F)
**Status:** proposal only. Not authorised, not implemented.

## 1. Proposed commission

**`PENGHOU-REPOSITORY-GOVERNANCE-ADOPTION-01`**

Extract the repository integrity capability proven in Andirit into Penghou as a
shared, portfolio-wide governance capability, and adopt it in at least one
further portfolio repository to prove the configuration model generalises.

## 2. Scope

1. Create `penghou/governance/repo-integrity/` per the architecture in D-RIC23 §2,
   with the primitive/control/ownership/adapter/contract/policy separation.
2. Parameterise the 45-witness population by fixture path so every adopter runs
   the same qualification.
3. Define the per-repository configuration file (protected paths, forbidden
   categories, population ceilings, platform matrix) as the only thing an
   adopter must write.
4. Define the **external-enforcement contract**: which checks must be required,
   and a diagnostic that reports when they are not — because a reusable library
   cannot enforce repository settings.
5. Adopt in one further repository (candidate: Pilandok or Gagamba) and run the
   full witness population on both platforms.
6. Release as a versioned, immutable-tagged artefact with a provenance commit.

## 3. Explicit non-goals

- Not a new product or repository; it is a governance capability inside Penghou.
- Not a distributed coordination service, database or broker — the ownership
  mechanism stays local and cooperative, and its limitations travel with it.
- Not a rewrite of any portfolio repository's functional architecture.

## 4. Risks to carry forward

| Risk | Mitigation |
|---|---|
| Copied scripts diverge | the library/parameterised-configuration split in D-RIC23 §2 |
| Overstated enforcement | the external-enforcement contract and the configured-vs-mandatory distinction (D-RIC09) |
| A second adopter reveals Andirit-specific assumptions | required by scope item 5 |
| Ownership mechanism mistaken for a security boundary | documented as cooperative in the tool header, the contract, and the standard |

## 5. Sequencing

This successor depends on two owner decisions that are **not** this commission's
to make: whether the capability is wanted portfolio-wide, and whether Andirit's
`repo-integrity` checks become required. Both are recorded in D-RIC25.