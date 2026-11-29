"""Re-runs all ledger comparisons from the existing censuses (comparator update)."""
import json
import os
import subprocess
from pathlib import Path

INV = Path(r"D:\opencode\s64-delta-inv")
WT = INV / "occ-id-delta-inv-01"
RUN = INV / "impl-r2/run"
HARNESS = INV / "reentry/campaign/bin/Release/net10.0/Andirit.CSharp.Tests.dll"
LEDGERS = WT / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1-evidence/expected"

ENV = dict(os.environ)
ENV["DOTNET_NOLOGO"] = "1"

PAIRS = [
    ("c1", "c1-graph.json"),
    ("c1-source-changed", "c1-source-changed-graph.json"),
    ("c1-no-solo", "c1-no-solo-graph.json"),
    ("c1-reference-missing", "c1-reference-missing-graph.json"),
    ("c3", "c3-graph.json"),
    ("c3-no-alib", "c3-no-alib-graph.json"),
    ("lifecycle-1", "c1-graph.json"),
    ("lifecycle-2", "c1-source-changed-graph.json"),
    ("lifecycle-3", "c1-no-solo-graph.json"),
]

results = {}
for name, ledger in PAIRS:
    census = RUN / f"{name}-census.json"
    report = RUN / f"{name}-report.json"
    code = subprocess.run(
        ["dotnet", str(HARNESS), "compare", str(LEDGERS / ledger), str(census), str(report)],
        capture_output=True, text=True, env=ENV, timeout=1800)
    data = json.loads(report.read_text(encoding="utf-8"))
    results[name] = {
        "ledger": ledger,
        "exact_pass": data["ledger_comparison_pass"],
        "ledger_subset_match": data["ledger_subset_match"],
        "node_ids_equal": data["node_ids_equal"],
        "edge_ids_equal": data["edge_ids_equal"],
        "counts": data["census_counts"],
        "extra_nodes": data["extra_node_count"],
        "extra_edges": data["extra_edge_count"],
        "node_blocking_issues": len(data["node_field_issues"]),
        "edge_blocking_issues": len(data["edge_field_issues"]),
        "node_name_deltas": data.get("node_name_delta_count"),
        "quality_deltas": data.get("quality_delta_count"),
        "analysis_refused": data["analysis_refused"],
        "descriptor_digests": data.get("descriptor_digests"),
    }

# Reopen self-comparisons.
for name in ("c1", "c1-source-changed", "c1-no-solo", "c1-reference-missing", "c3", "c3-no-alib"):
    report = RUN / f"{name}-reopen-report.json"
    subprocess.run(
        ["dotnet", str(HARNESS), "compare", str(RUN / f"{name}-census.json"),
         str(RUN / f"{name}-reopen.json"), str(report)],
        capture_output=True, text=True, env=ENV, timeout=1800)
    data = json.loads(report.read_text(encoding="utf-8"))
    results[name + "-reopen"] = {
        "exact_pass": data["ledger_comparison_pass"],
        "node_ids_equal": data["node_ids_equal"],
        "edge_ids_equal": data["edge_ids_equal"],
        "extra_nodes": data["extra_node_count"],
        "extra_edges": data["extra_edge_count"],
    }

(RUN / "comparisons.json").write_text(json.dumps(results, indent=2), encoding="utf-8")
print(json.dumps(results, indent=1))