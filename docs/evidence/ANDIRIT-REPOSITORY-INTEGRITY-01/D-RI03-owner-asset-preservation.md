# D-RI03: OWNER ASSET PRESERVATION ASSESSMENT

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01

The complete per-file inventory — paths, digests, sizes and statuses — is a
**local-only artefact** and is deliberately not committed or published:
`D:\workstation-ops\workstation-toolkit\state\receipts\ANDIRIT-REPOSITORY-INTEGRITY-01\sensitive\owner-asset-integrity.csv`.
This deliverable records only aggregates and provenance references.

---

## 1. Method

For every path the defective commit `3697eb2` published, this commission
independently established its **historical state** (the published blob in the
repository object store) and compared it to the **current workstation state**.
Historical preservation is therefore established from the recorded blob, not from
present-day file existence.

Two comparisons were made:

- **Raw-byte identity** — `git hash-object --no-filters` of the current file
  against the published blob SHA.
- **Normalized identity** — `git hash-object` (which applies the repository's
  own clean filter, `core.autocrlf=true`) against the published blob SHA. This
  separates genuine content change from line-ending conversion.

## 2. Results — the 2,315 published owner files

| Finding | Count |
|---|---|
| Present on the workstation | **2,315** |
| Missing from the workstation | **0** |
| Raw-byte identical to the published blob | **2,171** |
| Identical after CRLF→LF normalization (line endings only) | **144** |
| Content differs from the published blob | **0** |

**No owner file was lost, and no owner file's content changed.** The 144
line-ending differences are a consequence of this workstation's
`core.autocrlf=true` setting (the owner's working files carry CRLF; Git stored
LF). They are **not** restored to LF, because that would modify the owner's
working files to match a normalization artefact — precisely the kind of
"normalizing owner work" this commission prohibits. Current content is
preserved as-is and the difference is documented instead.

## 3. Files never published (92)

`scratch-cc/` contains 871 files on disk; 779 were published. The 92 that were
not are accounted for exactly:

| Class | Count | Never left the workstation |
|---|---|---|
| Inside git-ignored directories (`src-detail-probe/bin/`, `obj/`, `tool-feed/`) | 68 | yes |
| Individually matched by ignore rules | 24 | yes |
| **Total never published** | **92** | yes |

These 92 files include two NuGet artefacts
(`Andirit.Mcp.Server.0.2.0-preview.9.nupkg/.snupkg`) that were already published
to the package registry by the owner's own pipeline, so their exposure is a
separate, already-known channel and not a consequence of this incident.

## 4. Classification of the preservation evidence

| Category | Files | Basis |
|---|---|---|
| **Demonstrably preserved** | 2,315 | historical blob recorded; current content compared; 0 missing, 0 content-differs |
| **Preserved with a documented line-ending difference** | 144 | blob identity after the repository's own clean filter; raw bytes differ by CRLF→LF only |
| **Never published, present and untouched** | 92 | present on disk, matched ignore rules at the time of the incident |
| **Historical state not independently establishable** | 0 | every published file has a recorded blob; no owner file lacks a historical record |

## 5. What was deliberately **not** done

- No owner file was deleted, moved, renamed, normalized or relocated.
- No owner file was staged, committed or re-added to the index.
- No ignore rule was added or changed (which would have concealed owner work).
- The 92 never-published files were not "helpfully" added to any inventory that
  could later be committed.

## 6. Residual limitation

The 144 line-ending differences mean raw-byte preservation cannot be claimed for
them. If a future commission requires byte-exact equality with the published
blob for those 144 files, that is a **content-modifying operation on owner
files** and requires explicit owner authorization. It is recorded here as a
limitation, not performed.