"""Independent post-seal verification of the DELTA-INV-01 evidence package."""
import hashlib
import json
import subprocess
import sys
from pathlib import Path

WT = Path(r"D:\opencode\s64-delta-inv\occ-id-delta-inv-01")
SEAL = sys.argv[1] if len(sys.argv) > 1 else "a8e4bc4016993d26d3b3b1e202d74c9f15ed7ba8"  # default: this packages seal
CANDIDATE = "f8c8a289d3f8a828e87a9833e32dfa13d8044708"
EV_REL = "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01-evidence"
MANIFEST_REL = f"{EV_REL}/evidence-manifest.sha256"


def git(*args: str) -> str:
    return subprocess.run(["git", "-C", str(WT), *args], capture_output=True, text=True, check=True).stdout.strip()


def blob(spec: str) -> bytes:
    return subprocess.run(["git", "-C", str(WT), "cat-file", "blob", spec],
                          capture_output=True, check=True).stdout


failures = []
seal = git("cat-file", "-p", SEAL)
seal_tree = next(l.split()[1] for l in seal.splitlines() if l.startswith("tree "))
seal_parents = [l.split()[1] for l in seal.splitlines() if l.startswith("parent ")]
manifest_raw = blob(f"{SEAL}:{MANIFEST_REL}")
manifest = json.loads(manifest_raw)
seal_sha256 = hashlib.sha256(manifest_raw).hexdigest()

# Structure
if seal_parents != [manifest["payload"]["commit"]]:
    failures.append("seal parent != payload commit")
if git("rev-parse", f"{SEAL}^{{tree}}") != seal_tree:
    failures.append("seal tree mismatch")
if git("diff", "--name-status", manifest["payload"]["commit"], SEAL).strip() != f"A\t{MANIFEST_REL}":
    failures.append("seal delta not manifest-only")

# Entries against the sealed tree
paths = [e["path"] for e in manifest["entries"]]
if paths != sorted(paths):
    failures.append("entries not sorted")
if len(paths) != len(set(paths)):
    failures.append("duplicate entries")
if any(p.endswith("evidence-manifest.sha256") for p in paths):
    failures.append("manifest lists itself")
tree_files = {}
for line in git("ls-tree", "-r", seal_tree).splitlines():
    meta, path = line.split("\t", 1)
    tree_files[path] = meta.split()[2]
for e in manifest["entries"]:
    if tree_files.get(e["path"]) != e["git_blob"]:
        failures.append("tree blob: " + e["path"])
    raw = blob(e["git_blob"])
    if len(raw) != e["bytes"] or hashlib.sha256(raw).hexdigest() != e["sha256"]:
        failures.append("content: " + e["path"])

# Production integrity: seal tree differs from candidate tree only under the evidence dir
diff = git("diff", "--name-only", CANDIDATE, SEAL)
outside = [p for p in diff.splitlines() if not p.startswith(EV_REL)]
if outside:
    failures.append("production files differ: " + str(outside))

print(json.dumps({
    "seal_commit": SEAL,
    "seal_tree": seal_tree,
    "payload_commit": manifest["payload"]["commit"],
    "payload_tree": manifest["payload"]["tree"],
    "seal_sha256_of_manifest_blob": seal_sha256,
    "entries": len(manifest["entries"]),
    "seal_delta": f"A {MANIFEST_REL}",
    "production_files_changed_vs_candidate": outside,
    "failures": failures,
    "result": "PASS" if not failures else "FAIL",
}, indent=2))
sys.exit(0 if not failures else 1)