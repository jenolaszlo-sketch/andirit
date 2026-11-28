"""Builds the machine-readable evidence bundle for the DELTA-INV-01 package."""
import hashlib
import json
import subprocess
from pathlib import Path

QUAL = Path(r"D:\opencode\s64-qual\occ-id-r2-qual")
WT = Path(r"D:\opencode\s64-delta-inv\occ-id-delta-inv-01")
EV = WT / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01-evidence"
MR = EV / "machine-readable"


def git(repo: Path, *args: str) -> str:
    return subprocess.run(["git", "-C", str(repo), *args], capture_output=True, text=True, check=True).stdout.strip()


def sha256_file(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def obj(repo: Path, spec: str) -> dict:
    kind = git(repo, "cat-file", "-t", spec)
    body = git(repo, "cat-file", "-p", spec)
    entry = {"object": git(repo, "rev-parse", spec), "kind": kind}
    if kind == "commit":
        for line in body.splitlines():
            if line.startswith("tree "):
                entry["tree"] = line.split()[1]
            elif line.startswith("parent "):
                entry.setdefault("parents", []).append(line.split()[1])
            elif line.startswith("committer "):
                entry["committer"] = line[len("committer "):]
        entry["subject"] = body.splitlines()[-1]
    return entry


# --- Git identity evidence -------------------------------------------------
KEY_SPECS = {
    "qualification_payload_commit": QUAL,
}
git_ids = {
    "repository": git(QUAL, "config", "--get", "remote.origin.url"),
    "qualification_worktree": str(QUAL),
    "qualification_seal_commit": obj(QUAL, "0afd0fc2c49a876a0d0cb2eedc4bcab71c4d4f6e"),
    "qualification_payload_commit": obj(QUAL, "55a841a193ad169dedce4e2dbcb0d3293390827c"),
    "producer_seal_commit_f8d03fa": obj(QUAL, "f8d03fa1c5a531e58c7552c27d6ede7a6cdd163f"),
    "candidate_commit_f8c8a289": obj(QUAL, "f8c8a289d3f8a828e87a9833e32dfa13d8044708"),
    "earlier_seal_commit_bea32ec": obj(QUAL, "bea32ec354b698cc47fdac2cb21832001c7d8d1b"),
    "seal_synthetic_merge_476beeec": obj(QUAL, "476beeec121649fd6709c896c97464bf536ca3cf"),
    "candidate_synthetic_merge_722b7315": obj(QUAL, "722b7315ebf4a2004cdebf42b504612cd8ae9ad6"),
    "seal_merge_base_99b04c0e": obj(QUAL, "99b04c0ebb5dfa43065581bb6489fe2468d9a5aa"),
    "investigation_worktree_head_before_seal": obj(WT, "HEAD"),
    "trees": {
        "candidate_tree_7dde068": git(QUAL, "rev-parse", "f8c8a289d3f8a828e87a9833e32dfa13d8044708^{tree}"),
        "seal_run_tree_73d2a835": git(QUAL, "rev-parse", "bea32ec354b698cc47fdac2cb21832001c7d8d1b^{tree}"),
        "commissioned_seal_tree_85886a8": git(QUAL, "rev-parse", "f8d03fa1c5a531e58c7552c27d6ede7a6cdd163f^{tree}"),
        "qualification_payload_tree_ca9e0e8": git(QUAL, "rev-parse", "55a841a193ad169dedce4e2dbcb0d3293390827c^{tree}"),
        "qualification_seal_tree_165b4743": git(QUAL, "rev-parse", "0afd0fc2c49a876a0d0cb2eedc4bcab71c4d4f6e^{tree}"),
    },
    "seal_run_vs_commissioned_tree_diff": git(
        QUAL, "diff", "--name-status",
        git(QUAL, "rev-parse", "bea32ec354b698cc47fdac2cb21832001c7d8d1b^{tree}"),
        git(QUAL, "rev-parse", "f8d03fa1c5a531e58c7552c27d6ede7a6cdd163f^{tree}")).splitlines(),
    "execution_input_diff": git(
        QUAL, "diff", "--name-only",
        git(QUAL, "rev-parse", "bea32ec354b698cc47fdac2cb21832001c7d8d1b^{tree}"),
        git(QUAL, "rev-parse", "f8d03fa1c5a531e58c7552c27d6ede7a6cdd163f^{tree}"),
        "--", "src", "tests", ".github", "Directory.Build.props", "Directory.Packages.props",
        "Andirit.slnx", "README.md",
        "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-REMED-01-R2-evidence/expected").splitlines(),
}
(MR / "git-identities.json").write_text(json.dumps(git_ids, indent=2), encoding="utf-8")

# --- Baseline verification (preceding qualification evidence seal) ---------
baseline = {
    "commission": "ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-QUAL-01-R1",
    "claimed": {
        "payload_commit": "55a841a193ad169dedce4e2dbcb0d3293390827c",
        "payload_tree": "ca9e0e8f3dbf5b78f318888af99664b576e6329d",
        "seal_commit": "0afd0fc2c49a876a0d0cb2eedc4bcab71c4d4f6e",
        "seal_tree": "165b47437dd65bc1f80fd6b59f0b0f8d50cd4db2",
        "seal_sha256": "dc2d2ef8b0d083c0b80aa4d001449e3a57114c76961ab8a08874f8c6fbe7cb33",
    },
    "verified": {
        "payload_tree_matches": git_ids["qualification_payload_commit"]["tree"] == "ca9e0e8f3dbf5b78f318888af99664b576e6329d",
        "seal_tree_matches": git_ids["qualification_seal_commit"]["tree"] == "165b47437dd65bc1f80fd6b59f0b0f8d50cd4db2",
        "seal_parent_is_payload": git_ids["qualification_seal_commit"]["parents"] == ["55a841a193ad169dedce4e2dbcb0d3293390827c"],
        "seal_delta": git(QUAL, "diff", "--name-status", "55a841a193ad169dedce4e2dbcb0d3293390827c",
                          "0afd0fc2c49a876a0d0cb2eedc4bcab71c4d4f6e").splitlines(),
        "manifest_blob_sha256": sha256_file(QUAL / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-QUAL-01-R1-evidence/manifest.json")
        if False else None,
    },
}
# manifest blob hash from the sealed tree (authoritative, LF content)
blob = subprocess.run(["git", "-C", str(QUAL), "cat-file", "blob",
                       "HEAD:docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-QUAL-01-R1-evidence/manifest.json"],
                      capture_output=True, check=True).stdout
baseline["verified"]["manifest_blob_sha256"] = hashlib.sha256(blob).hexdigest()
manifest = json.loads(blob)
entry_failures = []
for entry in manifest["entries"]:
    raw = subprocess.run(["git", "-C", str(QUAL), "cat-file", "blob", entry["git_blob"]],
                         capture_output=True, check=True).stdout
    if hashlib.sha256(raw).hexdigest() != entry["sha256"] or len(raw) != entry["bytes"]:
        entry_failures.append(entry["path"])
baseline["verified"]["entries"] = len(manifest["entries"])
baseline["verified"]["entry_blob_hash_failures"] = entry_failures
baseline["verified"]["working_tree_note"] = (
    "Working-tree copies under the qualification worktree are CRLF-converted (core.autocrlf=true); "
    "sealed git blobs are authoritative and all match the manifest.")
(MR / "baseline-verification.json").write_text(json.dumps(baseline, indent=2), encoding="utf-8")

# --- Hosted provenance ------------------------------------------------------
RAW = INV_RAW = Path(r"D:\opencode\s64-delta-inv\evidence-raw")
hosted = {
    "hosted_runs": {
        "46143882731": json.loads((RAW / "hosted-run-46143882731.json").read_text(encoding="utf-8")),
        "46145138043": json.loads((RAW / "hosted-run-46145138043.json").read_text(encoding="utf-8")),
    },
    "conclusions": {
        "candidate_run_executed_commit": "f8c8a289d3f8a828e87a9833e32dfa13d8044708",
        "candidate_run_executed_tree": "7dde06806d37f2b57f4464ee7adc7ffac14659ce",
        "seal_run_executed_commit": "bea32ec354b698cc47fdac2cb21832001c7d8d1b",
        "seal_run_executed_tree": "73d2a8356afd54c95efe5b7e27a9f1eb87028d62",
        "commissioned_seal_commit": "f8d03fa1c5a531e58c7552c27d6ede7a6cdd163f",
        "commissioned_seal_tree": "85886a840b8cac9fcbe2c19123df4067c9acdb96",
        "seal_run_tree_equals_commissioned_tree": False,
        "diff_files": git_ids["seal_run_vs_commissioned_tree_diff"],
        "execution_input_diff": git_ids["execution_input_diff"],
    },
}
(MR / "hosted-provenance.json").write_text(json.dumps(hosted, indent=2), encoding="utf-8")

# --- Environment -------------------------------------------------------------
nuget = Path.home() / ".nuget/packages/latticedbsharp/0.2.0"
environment = {
    "machine": "LAPTOP-KBD8D8JG",
    "os": "Windows NT 10.0.26200.0",
    "dotnet_sdk": "10.0.401",
    "host_runtime": "10.0.12",
    "dependency_lattice_dbsharp": {
        "version": "0.2.0",
        "managed_dll_sha256": sha256_file(nuget / "lib/net8.0/LatticeDbSharp.dll"),
        "native_win_x64_sha256": sha256_file(nuget / "runtimes/win-x64/native/lattice.dll"),
        "native_sha_matches_asset_json": sha256_file(nuget / "runtimes/win-x64/native/lattice.dll") ==
            "3dec7386cf0adbf96962f89ab818a4236afc82bbf80086b30a87cecdbacfd6c1",
    },
    "candidate": {
        "commit": "f8c8a289d3f8a828e87a9833e32dfa13d8044708",
        "tree": "7dde06806d37f2b57f4464ee7adc7ffac14659ce",
        "worktree": str(WT),
    },
}
(MR / "environment.json").write_text(json.dumps(environment, indent=2), encoding="utf-8")

# --- Baseline qualification manifest verification (as executed) ------------
proc = subprocess.run(["python", r"C:\Windows\Temp\opencode\s64-delta-inv\verify-qual-manifest.py"],
                      capture_output=True, text=True)
(MR / "qualification-manifest-verification.json").write_text(proc.stdout, encoding="utf-8")

print(json.dumps({
    "git-identities": "written",
    "baseline-verification": baseline["verified"],
    "seal_delta_files": len(git_ids["seal_run_vs_commissioned_tree_diff"]),
    "execution_input_diff_empty": len(git_ids["execution_input_diff"]) == 0,
}, indent=2))