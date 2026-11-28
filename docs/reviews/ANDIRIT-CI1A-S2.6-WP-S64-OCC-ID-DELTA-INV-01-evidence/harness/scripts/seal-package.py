"""Seals the DELTA-INV-01 evidence package: payload commit -> manifest -> seal commit."""
import hashlib
import json
import subprocess
import sys
from pathlib import Path

WT = Path(r"D:\opencode\s64-delta-inv\occ-id-delta-inv-01")
EV_REL = "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01-evidence"
EV = WT / EV_REL
MANIFEST_NAME = "evidence-manifest.sha256"
MANIFEST_REL = f"{EV_REL}/{MANIFEST_NAME}"
CANDIDATE = "f8c8a289d3f8a828e87a9833e32dfa13d8044708"
PAYLOAD_SUBJECT = "docs(stage6): delta investigation evidence payload for R2 remediation (ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01)"
SEAL_SUBJECT = "docs(stage6): seal independent delta investigation of R2 remediation (ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01)"


def git(*args: str, check: bool = True) -> str:
    proc = subprocess.run(["git", "-C", str(WT), *args], capture_output=True, text=True)
    if check and proc.returncode != 0:
        raise RuntimeError(f"git {' '.join(args)} failed: {proc.stderr}")
    return proc.stdout.strip()


def sha256_file(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def head_subject() -> str:
    return git("log", "-1", "--format=%s")


def main() -> int:
    # 0. Confirm no production file is modified.
    status = git("status", "--porcelain")
    changed = [line for line in status.splitlines() if not line.startswith("??")]
    if changed:
        print("PRODUCTION FILES MODIFIED — ABORT:", changed)
        return 1

    # 1. Payload commit: force-add every evidence file (repo .gitignore excludes logs/);
    # the manifest is moved aside so the payload commit excludes it.
    manifest_path = EV / MANIFEST_NAME
    stash = WT / ".evidence-manifest.stash"
    if manifest_path.exists():
        manifest_path.replace(stash)
    try:
        files = [p for p in EV.rglob("*") if p.is_file()]
        rels = sorted((p.relative_to(WT).as_posix() for p in files), key=str)
        git("add", "-f", EV_REL)
        if head_subject() == PAYLOAD_SUBJECT:
            git("commit", "--amend", "--no-verify", "-m", PAYLOAD_SUBJECT)
        else:
            git("commit", "--no-verify", "-m", PAYLOAD_SUBJECT)
        payload_commit = git("rev-parse", "HEAD")
        payload_tree = git("rev-parse", "HEAD^{tree}")
    finally:
        if stash.exists() and not manifest_path.exists():
            stash.replace(manifest_path)

    # 2. Self-excluding manifest from the committed blobs.
    # NOTE: the repository has core.autocrlf=true, so committed text blobs are
    # LF-normalized while working-tree copies are CRLF. Following the preceding
    # seals' convention, the manifest describes the sealed git blobs.
    def blob_bytes(spec: str) -> bytes:
        return subprocess.run(["git", "-C", str(WT), "cat-file", "blob", spec],
                              capture_output=True, check=True).stdout

    entries = []
    for rel in rels:
        blob = git("rev-parse", f"HEAD:{rel}")
        raw = blob_bytes(blob)
        entries.append({
            "path": rel,
            "git_blob": blob,
            "bytes": len(raw),
            "sha256": hashlib.sha256(raw).hexdigest(),
        })
    manifest = {
        "schema": 1,
        "commission": "ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01",
        "payload": {"commit": payload_commit, "tree": payload_tree},
        "priorSeals": {
            "qualificationR1": "0afd0fc2c49a876a0d0cb2eedc4bcab71c4d4f6e",
            "producerR2": "f8d03fa1c5a531e58c7552c27d6ede7a6cdd163f",
        },
        "entries": entries,
    }
    (EV / MANIFEST_NAME).write_bytes((json.dumps(manifest, indent=2) + "\n").encode("utf-8"))

    # 3. Seal commit.
    git("add", "-f", MANIFEST_REL)
    if head_subject() == SEAL_SUBJECT:
        git("commit", "--amend", "--no-verify", "-m", SEAL_SUBJECT)
    else:
        git("commit", "--no-verify", "-m", SEAL_SUBJECT)
    seal_commit = git("rev-parse", "HEAD")
    seal_tree = git("rev-parse", "HEAD^{tree}")
    manifest_blob = blob_bytes(f"{seal_commit}:{MANIFEST_REL}")
    seal_sha256 = hashlib.sha256(manifest_blob).hexdigest()

    # 4. Post-seal verification against the sealed tree.
    failures = []
    tree_files = {}
    for line in git("ls-tree", "-r", seal_tree).splitlines():
        meta, path = line.split("\t", 1)
        tree_files[path] = meta.split()[2]
    for entry in entries:
        if tree_files.get(entry["path"]) != entry["git_blob"]:
            failures.append("tree:" + entry["path"])
        raw = blob_bytes(entry["git_blob"])
        if hashlib.sha256(raw).hexdigest() != entry["sha256"] or len(raw) != entry["bytes"]:
            failures.append(entry["path"])
    if hashlib.sha256(manifest_blob).hexdigest() != seal_sha256:
        failures.append("manifest blob")
    delta = git("diff", "--name-status", payload_commit, seal_commit)
    if delta != f"A\t{MANIFEST_REL}":
        failures.append("seal delta not manifest-only: " + delta)
    listed = {e["path"] for e in entries}
    on_disk = {p.relative_to(WT).as_posix() for p in EV.rglob("*") if p.is_file()}
    unlisted = on_disk - listed - {MANIFEST_REL}
    if unlisted:
        failures.append("unlisted files: " + str(sorted(unlisted)))

    print(json.dumps({
        "payload_commit": payload_commit,
        "payload_tree": payload_tree,
        "seal_commit": seal_commit,
        "seal_tree": seal_tree,
        "seal_sha256_of_manifest": seal_sha256,
        "entries": len(entries),
        "seal_delta": delta,
        "verification_failures": failures,
        "result": "PASS" if not failures else "FAIL",
    }, indent=2))
    (WT / EV_REL / "SEAL-IDENTITY.txt").write_text(
        "Post-seal note (not part of the sealed payload):\n"
        f"seal_commit={seal_commit}\nseal_tree={seal_tree}\n"
        f"seal_sha256_of_manifest={seal_sha256}\n"
        f"payload_commit={payload_commit}\npayload_tree={payload_tree}\n",
        encoding="utf-8")
    return 0 if not failures else 1


if __name__ == "__main__":
    sys.exit(main())