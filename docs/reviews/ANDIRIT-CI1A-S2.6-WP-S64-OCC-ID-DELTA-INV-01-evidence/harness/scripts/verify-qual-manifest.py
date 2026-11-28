"""Independent verification of the preceding qualification evidence manifest.

Reads the manifest from the sealed qualification worktree, recomputes SHA-256
and byte counts from the working tree, resolves git blobs from the seal tree,
and recomputes the seal digest claim.
"""
import hashlib
import json
import subprocess
import sys
from pathlib import Path

QUAL = Path(r"D:\opencode\s64-qual\occ-id-r2-qual")
EV_DIR = QUAL / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-QUAL-01-R1-evidence"
PAYLOAD_COMMIT = "55a841a193ad169dedce4e2dbcb0d3293390827c"
SEAL_COMMIT = "0afd0fc2c49a876a0d0cb2eedc4bcab71c4d4f6e"
PAYLOAD_TREE = "ca9e0e8f3dbf5b78f318888af99664b576e6329d"
SEAL_TREE = "165b47437dd65bc1f80fd6b59f0b0f8d50cd4db2"
CLAIMED_SEAL_SHA256 = "dc2d2ef8b0d083c0b80aa4d001449e3a57114c76961ab8a08874f8c6fbe7cb33"
CLAIMED_HOSTED_SEAL_RUN = "46145138043"


def git(*args: str) -> str:
    return subprocess.run(
        ["git", "-C", str(QUAL), *args], capture_output=True, text=True, check=True
    ).stdout


def sha256_bytes(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def main() -> int:
    failures: list[str] = []
    manifest_path = EV_DIR / "manifest.json"
    manifest_bytes = manifest_path.read_bytes()
    manifest = json.loads(manifest_bytes)

    # 1. Seal commit structure
    seal = git("cat-file", "-p", SEAL_COMMIT).strip().splitlines()
    seal_tree = next(l.split()[1] for l in seal if l.startswith("tree "))
    seal_parents = [l.split()[1] for l in seal if l.startswith("parent ")]
    payload_tree = git("rev-parse", PAYLOAD_COMMIT + "^{tree}").strip()
    if seal_tree != SEAL_TREE:
        failures.append(f"seal tree mismatch: {seal_tree}")
    if seal_parents != [PAYLOAD_COMMIT]:
        failures.append(f"seal parents mismatch: {seal_parents}")
    if payload_tree != PAYLOAD_TREE:
        failures.append(f"payload tree mismatch: {payload_tree}")

    # 2. Seal delta is exactly manifest.json addition
    diff = git("diff", "--name-status", PAYLOAD_COMMIT, SEAL_COMMIT).strip().splitlines()
    if diff != [f"A\tdocs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-QUAL-01-R1-evidence/manifest.json"]:
        failures.append(f"seal delta not manifest-only: {diff}")

    # 3. Manifest payload block
    if manifest["payload"]["commit"] != PAYLOAD_COMMIT:
        failures.append("manifest payload commit mismatch")
    if manifest["payload"]["tree"] != PAYLOAD_TREE:
        failures.append("manifest payload tree mismatch")

    # 4. Entry ordering, uniqueness, self-exclusion
    entries = manifest["entries"]
    paths = [e["path"] for e in entries]
    if paths != sorted(paths):
        failures.append("entries not sorted")
    if len(paths) != len(set(paths)):
        failures.append("duplicate entries")
    if any(p.endswith("manifest.json") for p in paths):
        failures.append("manifest lists itself")

    # 5. Per-entry verification: working-tree bytes + git blob at seal tree
    tree_files = {}
    for line in git("ls-tree", "-r", SEAL_TREE).strip().splitlines():
        meta, path = line.split("\t", 1)
        mode, otype, blob = meta.split()
        tree_files[path] = (mode, otype, blob)

    for e in entries:
        p = e["path"]
        disk = QUAL / p
        if not disk.exists():
            failures.append(f"missing on disk: {p}")
            continue
        data = disk.read_bytes()
        if len(data) != e["bytes"]:
            failures.append(f"{p}: bytes {len(data)} != {e['bytes']}")
        actual = sha256_bytes(data)
        if actual != e["sha256"]:
            failures.append(f"{p}: sha256 {actual} != {e['sha256']}")
        if p not in tree_files:
            failures.append(f"{p}: absent from seal tree")
            continue
        mode, otype, blob = tree_files[p]
        if otype != "blob":
            failures.append(f"{p}: not a blob in seal tree")
        if blob != e["git_blob"]:
            failures.append(f"{p}: git blob {blob} != {e['git_blob']}")
        # blob content must hash to the same sha256 (git blob = header + content)
        raw = subprocess.run(
            ["git", "-C", str(QUAL), "cat-file", "blob", blob],
            capture_output=True, check=True,
        ).stdout
        if sha256_bytes(raw) != e["sha256"]:
            failures.append(f"{p}: seal blob content sha256 mismatch")

    # 6. No extra files in the evidence directory that are untracked or unlisted
    listed = {e["path"] for e in entries}
    on_disk = set()
    for f in EV_DIR.rglob("*"):
        if f.is_file():
            rel = f.relative_to(QUAL).as_posix()
            on_disk.add(rel)
    unlisted = on_disk - listed
    if unlisted:
        failures.append(f"unlisted evidence files: {sorted(unlisted)}")

    # 7. Seal digest claim: sha256 of manifest.json bytes as committed at seal
    sealed_manifest_blob = tree_files[
        "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-QUAL-01-R1-evidence/manifest.json"
    ][2]
    raw = subprocess.run(
        ["git", "-C", str(QUAL), "cat-file", "blob", sealed_manifest_blob],
        capture_output=True, check=True,
    ).stdout
    computed_seal_sha = sha256_bytes(raw)
    if computed_seal_sha != CLAIMED_SEAL_SHA256:
        failures.append(
            f"seal sha256 {computed_seal_sha} != claimed {CLAIMED_SEAL_SHA256}"
        )

    print(json.dumps({
        "payload_commit": PAYLOAD_COMMIT,
        "payload_tree": payload_tree,
        "seal_commit": SEAL_COMMIT,
        "seal_tree": seal_tree,
        "seal_sha256_of_manifest_blob": computed_seal_sha,
        "claimed_seal_sha256": CLAIMED_SEAL_SHA256,
        "seal_sha256_match": computed_seal_sha == CLAIMED_SEAL_SHA256,
        "entries": len(entries),
        "entry_count_match": len(entries) == 28,
        "working_tree_clean_for_evidence_dir": not subprocess.run(
            ["git", "-C", str(QUAL), "status", "--porcelain",
             "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-QUAL-01-R1-evidence"],
            capture_output=True, text=True, check=True,
        ).stdout.strip(),
        "unlisted_files": sorted(unlisted),
        "failures": failures,
        "result": "PASS" if not failures else "FAIL",
    }, indent=2))
    return 0 if not failures else 1


if __name__ == "__main__":
    sys.exit(main())