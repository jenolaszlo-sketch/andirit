# D-RI05: REMOTE PUBLICATION AND REACHABILITY ASSESSMENT

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-01

---

## 1. Exposure ladder — where each population stands

The six states the commission requires to be distinguished, applied to this
incident:

| # | State | Population | Status |
|---|---|---|---|
| 1 | Staged locally only | 2,315 | **exceeded** — they were committed |
| 2 | Committed locally only | 2,315 | **exceeded** — they were pushed |
| 3 | Pushed to a remote | **2,315** | **CONFIRMED** — `origin/main` reachability below |
| 4 | Reachable from current remote branches/tags | **2,315** | **CONFIRMED** — via `origin/main` history |
| 5 | Removed from current tree, retained in reachable history | **2,315** | **CONFIRMED** — `5d0c767` removed them from the tree only |
| 6 | Retained by external systems, caches or prior downloads | unknown | **UNKNOWN** — see §4 |

## 2. Confirmed publication

```
git merge-base --is-ancestor 3697eb2865ae3f245f951cc87909b9d92d76ebd1 origin/main
  -> exit 0  (the defective commit IS an ancestor of the remote main)

git for-each-ref --contains 3697eb2…  (local refs only, no network)
  -> refs/heads/main, refs/remotes/origin/main, refs/remotes/origin/HEAD,
     refs/heads/correction
```

Removal from the current tree does **not** remove the object. The commit is an
ancestor of `origin/main`, so it is reachable by SHA from the remote.

## 3. Confirmed public accessibility — verified empirically

The repository is public. An **unauthenticated** request for a file that exists
only in the defective commit succeeds:

| Request | Result |
|---|---|
| `GET https://raw.githubusercontent.com/jenolaszlo-sketch/andirit/3697eb2…/fixtures/…/Fixture.App.csproj` | **HTTP 200**, 192 bytes |
| `GET https://api.github.com/repos/jenolaszlo-sketch/andirit/contents/fixtures/…/Fixture.App.csproj?ref=3697eb2…` | **HTTP 200**, 1,841 bytes |

No credential, token or session was used for either request. The content served
is the LF form of the published blob (the workstation's CRLF is a local
normalization artefact; see D-RI03). **The exposure is confirmed public, not
potential.**

## 4. Unknown exposure — explicitly not claimed

The following cannot be established from authorized repository access and are
therefore recorded as **unknown**, not as eliminated:

- Forks, clones or mirrors of the repository made by third parties.
- GitHub Actions logs, caches or artifacts from the window in which the defective
  commit was the default branch (2026-12-14 20:41 → 21:25 UTC).
- Search-engine or CDN caches, GitHub's event stream, or any external backup.
- Local copies outside this workstation.

**No claim is made that external copies have been removed or can be removed.**
The repository-scoped and object-scoped facts in §2 and §3 are confirmed; the
external retention facts are unknown.

## 5. What the removal actually achieved

`5d0c767` achieved a *tree-level* correction only:

| Aspect | Effect of the forward correction |
|---|---|
| Current default-branch tree | clean — no owner files |
| Repository history | unchanged — defective commit retained |
| Remote availability | unchanged — still publicly fetchable by SHA |
| Local working files | untouched and preserved (D-RI03) |
| Local ref `correction` | still points at the pre-correction tree |

**Do not conflate local remediation with elimination of historical exposure.**
The repository is in a correct *operating* state; the *exposure* remains.

## 6. Exposure classification of the published population

Aggregate classification only; the per-file record is local-only
(`…/sensitive/sensitive-classification.csv`).

| Classification | Count | Exposure |
|---|---|---|
| Proprietary source code (`.cs`, `.csproj`, `.sln`) | 1,534 | **confirmed public** |
| Other development artifacts | 345 | confirmed public |
| Generated/disposable development artifacts | 330 | confirmed public |
| Local environment details (`.ps1`, `.cmd`, `.sh`, `.bat`) | 54 | confirmed public |
| Documentation / evidence (`.md`, `.txt`, `.json`, `.xml`) | 40 | confirmed public |
| Internal configuration (`.config`, `.ini`, `.yml`, `.yaml`) | 12 | confirmed public |

A credential-shaped content scan across all 2,343 owner files (published and
never-published) produced **zero** matches for private-key blocks, cloud access
key IDs, provider token formats, JWTs, bearer credentials, password assignments
or connection strings. No matched material was recorded, echoed or written.

**Finding:** no evidence of live credential material was published. This does
not certify the absence of secrets; it certifies that this commission's scan
found none. The 54 local-environment scripts and 12 internal configuration files
should still be treated as owner-sensitive, since their disclosure may reveal
local paths, hostnames and tooling.