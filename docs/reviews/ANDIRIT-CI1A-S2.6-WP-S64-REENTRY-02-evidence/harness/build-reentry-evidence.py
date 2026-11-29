"""Builds machine-readable identity/environment evidence for the re-entry package."""
import hashlib
import json
import subprocess
from pathlib import Path

INV = Path(r"D:\opencode\s64-delta-inv")
WT = INV / "occ-id-delta-inv-01"
EV = WT / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-REENTRY-02-evidence"
MR = EV / "machine-readable"


def git(repo, *args):
    return subprocess.run(["git", "-C", str(repo), *args], capture_output=True, text=True, check=True).stdout.strip()


def obj(repo, spec):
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


MAIN = "C:/Users/Laszlos/source/repos/Solo/andirit-wp-s64-entry-01"
CANDIDATE = "f8c8a289d3f8a828e87a9833e32dfa13d8044708"
EV_DIR = "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-REENTRY-02-evidence"

head = git(WT, "rev-parse", "HEAD")
git_ids = {
    "repository": git(MAIN, "config", "--get", "remote.origin.url"),
    "canonical_branch_main": obj(MAIN, "main"),
    "candidate_commit": obj(MAIN, CANDIDATE),
    "commissioned_seal_commit": obj(MAIN, "f8d03fa1c5a531e58c7552c27d6ede7a6cdd163f"),
    "r2_qualification_seal": obj(MAIN, "0afd0fc2c49a876a0d0cb2eedc4bcab71c4d4f6e"),
    "delta_investigation_seal": obj(MAIN, "60c47dfcebb8219a3efdbe0e6411847fa2cf87c1"),
    "s64_reentry_assessment": obj(MAIN, "1776ea8ca12ba54dc85e817484711663480569a2"),
    "d3_implementation_block_seal": obj(MAIN, "d79617727dcdcdbc0ed659c1c69dc0e175787806"),
    "candidate_is_ancestor_of_main": subprocess.run(
        ["git", "-C", MAIN, "merge-base", "--is-ancestor", CANDIDATE, "main"]).returncode == 0,
    "investigation_worktree": str(WT),
    "investigation_worktree_head_before_seal": obj(WT, HEAD := head) | {"head": HEAD},
    "worktree_head_is_candidate_plus_evidence_only": not git(
        WT, "diff", "--name-only", CANDIDATE, HEAD, "--", "src", "tests", ".github",
        "Directory.Build.props", "README.md").splitlines(),
    "trees": {
        "candidate_tree": git(MAIN, "rev-parse", CANDIDATE + "^{tree}"),
        "commissioned_seal_tree": git(MAIN, "rev-parse", "f8d03fa1c5a531e58c7552c27d6ede7a6cdd163f^{tree}"),
    },
}
(MR / "git-identities.json").write_text(json.dumps(git_ids, indent=2), encoding="utf-8")

nuget = Path.home() / ".nuget/packages/latticedbsharp/0.2.0"
environment = {
    "machine": "LAPTOP-KBD8D8JG",
    "os": "Windows NT 10.0.26200.0 x64",
    "dotnet_sdk": "10.0.401",
    "host_runtime": "10.0.12",
    "dependency_lattice_dbsharp": {
        "version": "0.2.0",
        "managed_dll_sha256": hashlib.sha256((nuget / "lib/net8.0/LatticeDbSharp.dll").read_bytes()).hexdigest(),
        "native_win_x64_sha256": hashlib.sha256((nuget / "runtimes/win-x64/native/lattice.dll").read_bytes()).hexdigest(),
    },
    "candidate": {"commit": CANDIDATE, "worktree": str(WT)},
    "campaign": {
        "repository_scope": "review:s64:d3-c4",
        "c2_corpus": "docs/reviews/CI1A-S2.5-WP-S25-4-QUAL-01-evidence/fixture",
        "c4_corpus": "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1-evidence/corpus/c4-contributors",
        "execution": "exact-candidate win-x64, in-process publication + fresh-process reopen",
    },
}
(MR / "environment.json").write_text(json.dumps(environment, indent=2), encoding="utf-8")

print(json.dumps({
    "candidate_ancestor_of_main": git_ids["candidate_is_ancestor_of_main"],
    "head_is_candidate_plus_evidence_only": git_ids["worktree_head_is_candidate_plus_evidence_only"],
}, indent=2))