"""Runs the re-entry D3 campaign slice with full logging and builds evidence."""
import json
import os
import subprocess
import time
from pathlib import Path

INV = Path(r"D:\opencode\s64-delta-inv")
WT = INV / "occ-id-delta-inv-01"
EV = WT / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-REENTRY-02-evidence"
RUN = INV / "reentry/run"
MR = EV / "machine-readable"
LOGS = EV / "logs"
HARNESS = INV / "reentry/campaign/bin/Release/net10.0/Andirit.CSharp.Tests.dll"
C2_ROOT = WT / "docs/reviews/CI1A-S2.5-WP-S25-4-QUAL-01-evidence/fixture"
C4_ROOT = WT / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1-evidence/corpus/c4-contributors"
R2_LEDGER = WT / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-REMED-01-R2-evidence/expected/c4-occurrences-target-framework.json"
TARGET = "asmctx4:sha256:23ffa6444fb108132fb54e760cac76f5ffd8a3580b0aed1b9aa6709f78eeab68"

ENV = dict(os.environ)
ENV["DOTNET_NOLOGO"] = "1"
ENV["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"


def run(args, log_name):
    proc = subprocess.run(["dotnet", str(HARNESS), *[str(a) for a in args]],
                          capture_output=True, text=True, env=ENV, timeout=900)
    (LOGS / log_name).write_text(
        f"$ dotnet d3-campaign {' '.join(str(a) for a in args)}\n\n{proc.stdout}{proc.stderr}", encoding="utf-8")
    return proc.returncode


def main():
    MR.mkdir(parents=True, exist_ok=True)
    LOGS.mkdir(parents=True, exist_ok=True)

    # C2 lane
    run(["census", C2_ROOT, RUN / "c2.lattice", RUN / "c2-census.json"], "campaign-c2-census.log")
    run(["reopen", RUN / "c2.lattice", RUN / "c2-reopen.json"], "campaign-c2-reopen.log")
    run(["compare", WT / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1-evidence/expected/c2-graph.json",
         RUN / "c2-census.json", RUN / "c2-report.json"], "campaign-c2-compare.log")
    run(["compare", RUN / "c2-census.json", RUN / "c2-reopen.json", RUN / "c2-reopen-report.json"],
        "campaign-c2-reopen-compare.log")
    run(["occurrences", RUN / "c2.lattice", C2_ROOT, TARGET, RUN / "c2-occurrences.json"], "campaign-c2-occurrences.log")

    # C4 lane
    run(["census", C4_ROOT, RUN / "c4.lattice", RUN / "c4-census.json"], "campaign-c4-census.log")
    run(["reopen", RUN / "c4.lattice", RUN / "c4-reopen.json"], "campaign-c4-reopen.log")
    run(["compare", WT / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1-evidence/expected/c4-graph.json",
         RUN / "c4-census.json", RUN / "c4-report.json"], "campaign-c4-compare.log")
    run(["compare", RUN / "c4-census.json", RUN / "c4-reopen.json", RUN / "c4-reopen-report.json"],
        "campaign-c4-reopen-compare.log")
    run(["occurrences", RUN / "c4.lattice", C4_ROOT, TARGET, RUN / "c4-occurrences.json"], "campaign-c4-occurrences.log")
    run(["inspect-units", RUN / "c4.lattice", RUN / "c4-units.json"], "campaign-c4-units.log")

    # Targeted production regression (affected contracts only).
    tests = subprocess.run(
        ["dotnet", "test", str(WT / "tests/Andirit.CSharp.Tests/Andirit.CSharp.Tests.csproj"),
         "-c", "Release", "--nologo",
         "--filter", "FullyQualifiedName~OccurrenceIdentityTransitionTests|FullyQualifiedName~FrameworkReferenceResolutionTests|FullyQualifiedName~IncompatibleGenerationStore_IsRefusedWithoutPersistentMutation"],
        capture_output=True, text=True, env=ENV, timeout=1800)
    (LOGS / "test-targeted.log").write_text(
        f"$ dotnet test ... --filter <affected contracts>\n\n{tests.stdout}{tests.stderr}", encoding="utf-8")

    s64c4 = subprocess.run(
        ["dotnet", "test", str(WT / "tests/Andirit.CSharp.Tests/Andirit.CSharp.Tests.csproj"),
         "-c", "Release", "--nologo", "--filter", "FullyQualifiedName~S64D3C4SuccessorTests"],
        capture_output=True, text=True, env=ENV, timeout=1800)
    (LOGS / "test-s64c4.log").write_text(
        f"$ dotnet test ... --filter FullyQualifiedName~S64D3C4SuccessorTests\n\n{s64c4.stdout}{s64c4.stderr}", encoding="utf-8")

    # Machine-readable results.
    for name in ("c2-report", "c4-report", "c2-reopen-report", "c4-reopen-report",
                 "c2-census", "c4-census", "c2-reopen", "c4-reopen",
                 "c2-occurrences", "c4-occurrences", "c4-units"):
        src = RUN / f"{name}.json"
        if src.exists():
            (MR / f"{name}.json").write_text(src.read_text(encoding="utf-8"), encoding="utf-8")

    # C4 occurrence-vs-frozen-ledger comparison, machine-readable.
    ledger = json.loads(R2_LEDGER.read_text(encoding="utf-8"))
    occ = json.loads((RUN / "c4-occurrences.json").read_text(encoding="utf-8"))
    ledger_ids = sorted(fact["Id"] for fact in ledger["facts"])
    campaign_ids = sorted(occ["occurrence_ids"])
    ledger_units = sorted({fact["Unit"] for fact in ledger["facts"]})
    (MR / "c4-occurrence-ledger-comparison.json").write_text(json.dumps({
        "frozen_ledger": str(R2_LEDGER),
        "target": TARGET,
        "ledger_cardinality": len(ledger_ids),
        "campaign_cardinality": len(campaign_ids),
        "fact_id_sets_equal": ledger_ids == campaign_ids,
        "ledger_contributor_units": ledger_units,
        "campaign_contributor_units": sorted(occ["contributor_units"]),
        "contributor_units_equal": ledger_units == sorted(occ["contributor_units"]),
        "ledger_distribution": {
            "caller": sum(1 for f in ledger["facts"] if f["Unit"] == ledger_units[1]),
            "caller2": sum(1 for f in ledger["facts"] if f["Unit"] == ledger_units[0]),
        },
        "campaign_distribution": {
            "caller": occ["contributor_units"] and sum(
                1 for _ in campaign_ids),
        },
    }, indent=2), encoding="utf-8")

    print("campaign evidence rebuilt")


if __name__ == "__main__":
    main()