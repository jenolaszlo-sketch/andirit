# D-RIC05: SANITIZED EXPOSURE CLASSIFICATION REPORT

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase A)

Public-safe: classifications, counts and non-sensitive conclusions only. Per-file
detail lives in the restricted local receipt set (D-RIC06).

## 1. Classification model applied to all 2,343 owner files on the workstation (2,315 published by the incident + 28 never published)

| Class | Published | Never published | Exposure status |
|---|---|---|---|
| 1. Ordinary source code and publicly intended documentation | 1,534 + 330 | 20 | confirmed public |
| 2. Internal engineering artefacts (including internal configuration files) | 345 + 12 | 8 | confirmed public |
| 3. Commission evidence and internal operational records | 40 | 0 | confirmed public |
| 4. Workstation paths and filesystem topology | 54 | 0 | confirmed public — and see §2 |
| 5. Personal or organisational information | 0 detected | 0 | none detected |
| 6. Proprietary or third-party confidential information | 0 detected | 0 | none detected; 1,534 source files are owner-authored and their confidentiality is an owner judgement, not a scan result |
| 7. Potential credentials, authentication material or secrets | **0** | **0** | **none found** (D-RIC04 §4) |
| 8. Unclassified material requiring owner review | 0 | 0 | five paths classified as false positives with reasoning recorded |

## 2. A classification the predecessor did not make

The 2,315-file incident population is **not** the repository's largest
topology exposure. Approximately **1,049 currently tracked files** contain the
owner's Windows user profile and **983** contain a secondary checkout path. This
material is public, live, and was committed by the owner's own earlier
commissions rather than by an incident.

This is recorded as class 4 material in its own right, and it materially changes
the remediation calculus: history rewriting aimed only at `3697eb2` would leave
the larger disclosure untouched.

## 3. Confirmed, suspected, false positive

| Category | Count | Basis |
|---|---|---|
| Confirmed | 2,315 incident files + ~2,200 tracked evidence files with topology | full-history scan |
| Suspected | 0 | — |
| False positives (explained) | 5 credential-shaped candidates | per-file shape classification without reproducing values |

## 4. What this classification does not claim

- It does not certify the absence of secrets. A pattern scan is evidence about
  the scan, not a guarantee about the population.
- It does not classify the *confidentiality* of the 1,534 source files; that is
  the owner's judgement.
- It does not eliminate external retention: forks, caches, CI logs and prior
  downloads are outside repository access and remain **unknown**.