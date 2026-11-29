"""S64-IMPL-01-R2 campaign driver: C1/C3/variant ledgers, mirror census,
lifecycle (replacement/deletion), staged invisibility, reopen, targeted tests."""
import json
import os
import shutil
import subprocess
import time
from pathlib import Path

INV = Path(r"D:\opencode\s64-delta-inv")
WT = INV / "occ-id-delta-inv-01"
EV = WT / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-REENTRY-02-evidence"
RUN = INV / "impl-r2/run"
HARNESS = INV / "reentry/campaign/bin/Release/net10.0/Andirit.CSharp.Tests.dll"
C1 = WT / "docs/planning/adr-ci1-01-ci1a-s2-0/corpus/repo"
C1_VARIANT_SITES = WT / "docs/planning/adr-ci1-01-ci1a-s2-0/corpus/variants/source-changed/App/Sites.cs"
C3 = WT / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1-evidence/corpus/c3-linked"
LEDGERS = WT / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1-evidence/expected"

ENV = dict(os.environ)
ENV["DOTNET_NOLOGO"] = "1"
ENV["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"

results = {}


def harness(*args, log_name):
    proc = subprocess.run(["dotnet", str(HARNESS), *[str(a) for a in args]],
                          capture_output=True, text=True, env=ENV, timeout=1800)
    (RUN / log_name).write_text(
        f"$ d3-campaign {' '.join(str(a) for a in args)}\n\n{proc.stdout}{proc.stderr}", encoding="utf-8")
    return proc.returncode


def sha256(path: Path) -> str:
    import hashlib
    return "sha256:" + hashlib.sha256(path.read_bytes()).hexdigest()


def build_tree(dst: Path, src: Path, remove=(), edit=None):
    if dst.exists():
        shutil.rmtree(dst)
    shutil.copytree(src, dst)
    for rel in remove:
        target = dst / rel
        if target.is_dir():
            shutil.rmtree(target)
        elif target.exists():
            target.unlink()
    if edit:
        edit(dst)


def record(case, step, payload):
    results.setdefault(case, {})[step] = payload
    (RUN / "progress.json").write_text(json.dumps(results, indent=2), encoding="utf-8")


def compare(ledger: Path, census: Path, report: Path, name):
    code = harness("compare", ledger, census, report, log_name=f"compare-{name}.log")
    report_data = json.loads(report.read_text(encoding="utf-8"))
    record(name, "comparison", {
        "returncode": code,
        "ledger": str(ledger.name),
        **{k: report_data[k] for k in ("node_ids_equal", "edge_ids_equal", "counts_equal",
                                        "by_kind_equal", "analysis_refused",
                                        "quality_delta_count", "ledger_comparison_pass")},
        "node_field_issues": report_data["node_field_issues"][:5],
        "edge_field_issues": report_data["edge_field_issues"][:5],
        "node_name_delta_count": report_data.get("node_name_delta_count"),
        "quality_deltas": [(d["Id"], d.get("ledger"), d.get("census")) for d in report_data["edge_quality_deltas"]],
        "census_counts": report_data["census_counts"],
    })
    return report_data


def census_lane(name, root, db, ledger_name):
    harness("census", root, db, RUN / f"{name}-census.json", log_name=f"{name}-census.log")
    code = harness("reopen", db, RUN / f"{name}-reopen.json", log_name=f"{name}-reopen.log")
    compare(LEDGERS / ledger_name, RUN / f"{name}-census.json", RUN / f"{name}-report.json", name)
    code2 = harness("compare", RUN / f"{name}-census.json", RUN / f"{name}-reopen.json",
                    RUN / f"{name}-reopen-report.json", log_name=f"{name}-reopen-compare.log")
    reopen_report = json.loads((RUN / f"{name}-reopen-report.json").read_text(encoding="utf-8"))
    record(name, "reopen_identical", reopen_report["ledger_comparison_pass"])
    record(name, "reopen_returncode", code2)


def main():
    RUN.mkdir(parents=True, exist_ok=True)

    # ---- C1 baseline ----
    census_lane("c1", C1, RUN / "c1.lattice", "c1-graph.json")

    # ---- C1 source-changed (frozen variant file replaces App/Sites.cs) ----
    sc = RUN / "trees/c1-source-changed"
    build_tree(sc, C1, edit=lambda dst: shutil.copy(C1_VARIANT_SITES, dst / "App/Sites.cs"))
    census_lane("c1-source-changed", sc, RUN / "c1sc.lattice", "c1-source-changed-graph.json")

    # ---- C1 no-solo (documented removal: Solo project) ----
    ns = RUN / "trees/c1-no-solo"
    build_tree(ns, C1, remove=["Solo"])
    census_lane("c1-no-solo", ns, RUN / "c1ns.lattice", "c1-no-solo-graph.json")

    # ---- C1 reference-missing (documented removal: App -> Core project reference) ----
    def drop_core_reference(dst: Path):
        text = (dst / "App/App.csproj").read_text(encoding="utf-8")
        text = text.replace('<ProjectReference Include="../Core/Core.csproj" />', '')
        (dst / "App/App.csproj").write_text(text, encoding="utf-8")

    rm = RUN / "trees/c1-reference-missing"
    build_tree(rm, C1, edit=drop_core_reference)
    census_lane("c1-reference-missing", rm, RUN / "c1rm.lattice", "c1-reference-missing-graph.json")

    # ---- C3 baseline and no-ALib ----
    census_lane("c3", C3, RUN / "c3.lattice", "c3-graph.json")
    na = RUN / "trees/c3-no-alib"
    build_tree(na, C3, remove=["src/ALib"])
    census_lane("c3-no-alib", na, RUN / "c3na.lattice", "c3-no-alib-graph.json")

    # ---- D3-03 mirror census (C2, C4, C1) ----
    for name, root in (("c2", WT / "docs/reviews/CI1A-S2.5-WP-S25-4-QUAL-01-evidence/fixture"),
                       ("c4", WT / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1-evidence/corpus/c4-contributors"),
                       ("c1", C1)):
        harness("census-mirror", root, RUN / f"{name}m.lattice", RUN / f"{name}-mirror.json",
                log_name=f"{name}-mirror.log")
        data = json.loads((RUN / f"{name}-mirror.json").read_text(encoding="utf-8"))
        physical = data["physical_after_publish"]
        reopen = data["physical_after_reopen"]
        logical = data["logical"]
        record(f"{name}-mirror", "physical", {
            "physical_node_count": physical["physical_node_count"],
            "physical_edge_count": physical["physical_edge_count"],
            "manifest_node_count": physical["manifest_node_count"],
            "manifest_edge_count": physical["manifest_edge_count"],
            "duplicates": physical["duplicate_logical_ids"],
            "orphan_nodes": len(physical["orphan_physical_nodes"]),
            "orphan_edges": len(physical["orphan_physical_edges"]),
            "manifest_without_physical": physical["manifest_entries_without_physical_row"],
            "invalid_endpoints": physical["edges_with_invalid_endpoints"],
            "physical_ids_equal_logical": sorted(physical["physical_node_ids"]) == sorted(n["Id"] for n in logical["nodes"]) and
                sorted(physical["physical_edge_ids"]) == sorted(e["Id"] for e in logical["edges"]),
            "reopen_physical_equal": sorted(reopen["physical_node_ids"]) == sorted(physical["physical_node_ids"]) and
                sorted(reopen["physical_edge_ids"]) == sorted(physical["physical_edge_ids"]),
            "reopen_duplicates": reopen["duplicate_logical_ids"],
            "reopen_orphans": len(reopen["orphan_physical_nodes"]) + len(reopen["orphan_physical_edges"]),
        })

    # ---- D3-05/06 lifecycle (replacement then deletion in one store) ----
    store = RUN / "lifecycle.lattice"
    baseline_sites = sha256(C1 / "App/Sites.cs")
    variant_sites = sha256(C1_VARIANT_SITES)
    solo_csproj = sha256(C1 / "Solo/Solo.csproj")
    solo_cs = sha256(C1 / "Solo/Declarations.cs")

    harness("census", C1, store, RUN / "lifecycle-1-census.json", log_name="lifecycle-1-census.log")
    compare(LEDGERS / "c1-graph.json", RUN / "lifecycle-1-census.json", RUN / "lifecycle-1-report.json", "lifecycle-1")

    changes2 = RUN / "changes-2.json"
    changes2.write_text(json.dumps({
        "deleted": [],
        "changed": [{"path": "App/Sites.cs", "previousHash": baseline_sites, "currentHash": variant_sites}],
        "previousUnits": [],
    }), encoding="utf-8")
    harness("publish-next", store, RUN / "trees/c1-source-changed", "run:d3-lc-2", changes2,
            RUN / "lifecycle-2-census.json", log_name="lifecycle-2-publish.log")
    compare(LEDGERS / "c1-source-changed-graph.json", RUN / "lifecycle-2-census.json",
            RUN / "lifecycle-2-report.json", "lifecycle-2")

    changes3 = RUN / "changes-3.json"
    changes3.write_text(json.dumps({
        "deleted": [{"path": "Solo/Solo.csproj", "previousHash": solo_csproj},
                    {"path": "Solo/Declarations.cs", "previousHash": solo_cs}],
        "changed": [{"path": "App/Sites.cs", "previousHash": variant_sites, "currentHash": baseline_sites}],
        "previousUnits": [],
    }), encoding="utf-8")
    harness("publish-next", store, RUN / "trees/c1-no-solo", "run:d3-lc-3", changes3,
            RUN / "lifecycle-3-census.json", log_name="lifecycle-3-publish.log")
    compare(LEDGERS / "c1-no-solo-graph.json", RUN / "lifecycle-3-census.json",
            RUN / "lifecycle-3-report.json", "lifecycle-3")

    # Repeated equivalent operation: identical sources and no changes.
    changes4 = RUN / "changes-4.json"
    changes4.write_text(json.dumps({"deleted": [], "changed": [], "previousUnits": []}), encoding="utf-8")
    harness("publish-next", store, RUN / "trees/c1-no-solo", "run:d3-lc-4", changes4,
            RUN / "lifecycle-4-census.json", log_name="lifecycle-4-publish.log")
    harness("compare", RUN / "lifecycle-3-census.json", RUN / "lifecycle-4-census.json",
            RUN / "lifecycle-4-report.json", log_name="lifecycle-4-compare.log")
    repeat = json.loads((RUN / "lifecycle-4-report.json").read_text(encoding="utf-8"))
    record("lifecycle-4-repeat", "repeat", {
        "identity_stable": repeat["ledger_comparison_pass"],
        "node_ids_equal": repeat["node_ids_equal"],
        "edge_ids_equal": repeat["edge_ids_equal"],
        "counts": repeat["census_counts"],
    })

    # Physical mirror census after the lifecycle sequence.
    harness("census-mirror", C1, store, RUN / "lifecycle-mirror.json", log_name="lifecycle-mirror.log")
    data = json.loads((RUN / "lifecycle-mirror.json").read_text(encoding="utf-8"))
    physical = data["physical_after_publish"]
    record("lifecycle-mirror", "physical", {
        "physical_node_count": physical["physical_node_count"],
        "physical_edge_count": physical["physical_edge_count"],
        "manifest_node_count": physical["manifest_node_count"],
        "duplicates": physical["duplicate_logical_ids"],
        "orphans": len(physical["orphan_physical_nodes"]) + len(physical["orphan_physical_edges"]),
        "manifest_without_physical": physical["manifest_entries_without_physical_row"],
        "invalid_endpoints": physical["edges_with_invalid_endpoints"],
        "physical_ids_equal_logical": sorted(physical["physical_node_ids"]) == sorted(n["Id"] for n in data["logical"]["nodes"]),
    })

    # ---- D3-04 staged invisibility (C4) ----
    harness("visibility", RUN / "visibility.lattice",
            WT / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1-evidence/corpus/c4-contributors",
            RUN / "visibility.json", log_name="visibility.log")
    visibility = json.loads((RUN / "visibility.json").read_text(encoding="utf-8"))
    record("d3-04-visibility", "probe", visibility)

    # ---- Targeted production regression (affected contracts) ----
    tests = subprocess.run(
        ["dotnet", "test", str(WT / "tests/Andirit.CSharp.Tests/Andirit.CSharp.Tests.csproj"),
         "-c", "Release", "--nologo",
         "--filter", "FullyQualifiedName~OccurrenceIdentityTransitionTests|FullyQualifiedName~FrameworkReferenceResolutionTests|FullyQualifiedName~IncompatibleGenerationStore_IsRefusedWithoutPersistentMutation"],
        capture_output=True, text=True, env=ENV, timeout=1800)
    (RUN / "test-targeted.log").write_text(tests.stdout + tests.stderr, encoding="utf-8")
    record("regression", "targeted", tests.stdout.strip().splitlines()[-1] if tests.stdout else "")

    s64c4 = subprocess.run(
        ["dotnet", "test", str(WT / "tests/Andirit.CSharp.Tests/Andirit.CSharp.Tests.csproj"),
         "-c", "Release", "--nologo", "--filter", "FullyQualifiedName~S64D3C4SuccessorTests"],
        capture_output=True, text=True, env=ENV, timeout=1800)
    (RUN / "test-s64c4.log").write_text(s64c4.stdout + s64c4.stderr, encoding="utf-8")
    record("regression", "s64c4", s64c4.stdout.strip().splitlines()[-1] if s64c4.stdout else "")

    (RUN / "results.json").write_text(json.dumps(results, indent=2), encoding="utf-8")
    print(json.dumps({k: list(v.keys()) for k, v in results.items()}, indent=1))


if __name__ == "__main__":
    main()