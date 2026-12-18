# D-RIC06: RESTRICTED LOCAL INCIDENT RECEIPT MANIFEST

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase A)

**These artefacts are local-only. They are never committed to the repository,
never pushed, and never published. The public deliverables carry only
classifications, counts and conclusions.**

Location:
`D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01\sensitive\`

| Artefact | Contents |
|---|---|
| `exposed-path-population.csv` | every distinct owner path ever present in a public revision, with the revisions it appeared in |
| `history-sensitive-scan.txt` | aggregate per-pattern scan summary |
| `paths-<pattern>.txt` (9 files) | the distinct paths matching each private-topology and credential-shaped pattern |
| `revs-<pattern>.txt` (9 files) | the distinct revisions matching each pattern |

**Why they stay local:** the path and revision lists encode the owner's
filesystem layout, the commission structure of the repository's history, and
which files contained credential-shaped text. Publishing them would add to the
exposure they document.

**Handling rules:** do not copy into the repository; do not attach to issues,
CI artifacts or reports; digest-only references are acceptable in public
deliverables.