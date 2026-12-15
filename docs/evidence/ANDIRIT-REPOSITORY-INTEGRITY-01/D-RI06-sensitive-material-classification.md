# D-RI06: SANITIZED SENSITIVE-MATERIAL CLASSIFICATION REPORT

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01

This report is sanitized: it records **classifications, counts and digests
only**. No file content, no credential material, no personal data and no
proprietary source text appears here or in the local manifests. The per-file
classification is a local-only artefact:
`…/receipts/ANDIRIT-REPOSITORY-INTEGRITY-01/sensitive/sensitive-classification.csv`
(local path, never committed, never published).

**Redaction applied after independent review.** The first version of this
commission's evidence committed absolute paths of worktrees and an external
hooks directory, which exposed the owner's private filesystem topology in a
**public** repository. Those paths were replaced with placeholders
(`<disposable-worktree>/…`, `<secondary-checkout>/…`,
`<external git-identity hooks directory>`). The full paths remain only in the
local-only receipt set, which is never published. This is recorded because the
finding was made by the independent reviewer (D-RI16 challenge 3), not by this
commission's own scan — a second example of why a separate reviewer is worth
having.

---

## 1. Scope and method

Population: all 2,343 owner files on the workstation — 2,315 published by the
defective commit and 92 never published.

Two independent passes, both non-disclosing:

**Pass 1 — name- and extension-based classification.** Each path was assigned to
exactly one class by extension and filename pattern (credential-store, key or
certificate, credential-or-secret, internal configuration, local environment,
proprietary source, generated/disposable artifact, documentation, other).

**Pass 2 — credential-shaped content scan.** Text-natured files below 2 MiB were
scanned for these marker classes: private-key blocks, AWS access key IDs,
provider token formats (`gh[pousr]_…`, `sk-…`, `xox…`), Google API keys, JWTs,
bearer credentials, password/secret assignment literals, and connection strings.
**Only the count of matches per file was recorded.** No matched substring was
written to any file, log, commit or report.

## 2. Results — name classification

| Class | Published | Never published |
|---|---|---|
| Proprietary source code | 1,534 | 0 |
| Other development artifact | 345 | 8 |
| Generated/disposable artifact | 330 | 20 |
| Local environment / automation scripts | 54 | 0 |
| Documentation / evidence | 40 | 0 |
| Internal configuration | 12 | 0 |
| Key, certificate or credential store | **0** | **0** |

## 3. Results — content scan

| Metric | Value |
|---|---|
| Files scanned | all text-natured files under 2 MiB |
| Files with at least one credential-shaped match | **0** |
| Total credential-shaped matches | **0** |

No private keys, certificates, credential stores or token material were
identified by name or by content.

## 4. Owner-only incident finding (actionable)

The scan found no live credential material. The exposure that **does** warrant an
owner decision is local-environment and internal-configuration disclosure:

- **54 automation scripts** (`.ps1`, `.cmd`, `.sh`, `.bat`) — these commonly
  embed local absolute paths, hostnames, drive letters, usernames, service
  endpoints and tool locations.
- **12 internal configuration files** (`.config`, `.ini`, `.yml`, `.yaml`) —
  these commonly embed internal hostnames, ports and environment names.
- **1,534 proprietary source files** — unpublished internal source code is now
  publicly readable and may carry licence, export or confidentiality
  restrictions depending on the owner's intent.
- **2 `.nupkg`/`.snupkg` artefacts** inside the never-published set were already
  on the public package registry through the owner's own pipeline; their
  exposure is not caused by this incident.

These are **owner-controlled remediation decisions** (D-RI19). This commission
did not revoke, rotate, rewrite, delete or change visibility.

## 5. Detection limitations (stated so the result is not over-read)

1. The content scan is pattern-based. Secrets in unusual formats, split across
   lines, base64-encoded, or embedded in binary payloads would not be detected.
2. Files at or above 2 MiB, and binary files, were not content-scanned.
3. Personal information (names, e-mail addresses, identifiers) was **not**
   enumerated; doing so would itself require reproducing it. The classes above
   are structural, not personal-data findings.
4. A clean scan is evidence about this scan, not a guarantee about the
   population. Rotation of any credential that has ever appeared in
   `scratch-cc/` or `fixtures/` remains a reasonable owner precaution.