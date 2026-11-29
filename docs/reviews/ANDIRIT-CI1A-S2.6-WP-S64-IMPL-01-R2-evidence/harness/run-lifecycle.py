"""Re-runs the D3-05/06 lifecycle lanes with the obsolete-unit deletion wiring."""
import json
import os
import subprocess
from pathlib import Path

INV = Path(r"D:\opencode\s64-delta-inv")
WT = INV / "occ-id-delta-inv-01"
RUN = INV / "impl-r2/run"
HARNESS = INV / "reentry/campaign/bin/Release/net10.0/Andirit.CSharp.Tests.dll"
C1 = WT / "docs/planning/adr-ci1-01-ci1a-s2-0/corpus/repo"
C1_VARIANT_SITES = WT / "docs/planning/adr-ci1-01-ci1a-s2-0/corpus/variants/source-changed/App/Sites.cs"
LEDGERS = WT / "docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1-evidence/expected"

ENV = dict(os.environ)
ENV["DOTNET_NOLOGO"] = "1"


def sha256(path):
    import hashlib
    return "sha256:" + hashlib.sha256(Path(path).read_bytes()).hexdigest()


def harness(*args, log):
    proc = subprocess.run(["dotnet", str(HARNESS), *[str(a) for a in args]],
                          capture_output=True, text=True, env=ENV, timeout=1800)
    (RUN / log).write_text(f"$ d3-campaign {' '.join(str(a) for a in args)}\n\n{proc.stdout}{proc.stderr}", encoding="utf-8")
    return proc.returncode


store = RUN / "lifecycle.lattice"
for sidecar in (store, Path(str(store) + "-wal")):
    if sidecar.exists():
        sidecar.unlink()

harness("census", C1, store, RUN / "lifecycle-1-census.json", log="lifecycle-1-census.log")

baseline_sites = sha256(C1 / "App/Sites.cs")
variant_sites = sha256(C1_VARIANT_SITES)
solo_csproj = sha256(C1 / "Solo/Solo.csproj")
solo_cs = sha256(C1 / "Solo/Declarations.cs")

changes2 = RUN / "changes-2.json"
changes2.write_text(json.dumps({
    "deleted": [],
    "changed": [{"path": "App/Sites.cs", "previousHash": baseline_sites, "currentHash": variant_sites}],
    "previousUnits": [],
}), encoding="utf-8")
harness("publish-next", store, RUN / "trees/c1-source-changed", "run:d3-lc-2", changes2,
        RUN / "lifecycle-2-census.json", log="lifecycle-2-publish.log")

changes3 = RUN / "changes-3.json"
changes3.write_text(json.dumps({
    "deleted": [{"path": "Solo/Solo.csproj", "previousHash": solo_csproj},
                {"path": "Solo/Declarations.cs", "previousHash": solo_cs}],
    "changed": [{"path": "App/Sites.cs", "previousHash": variant_sites, "currentHash": baseline_sites}],
    "previousUnits": [],
}), encoding="utf-8")
harness("publish-next", store, RUN / "trees/c1-no-solo", "run:d3-lc-3", changes3,
        RUN / "lifecycle-3-census.json", log="lifecycle-3-publish.log")

changes4 = RUN / "changes-4.json"
changes4.write_text(json.dumps({"deleted": [], "changed": [], "previousUnits": []}), encoding="utf-8")
harness("publish-next", store, RUN / "trees/c1-no-solo", "run:d3-lc-4", changes4,
        RUN / "lifecycle-4-census.json", log="lifecycle-4-publish.log")

harness("physical", store, RUN / "lifecycle-physical.json", log="lifecycle-physical.log")

for name, ledger in (("lifecycle-1", "c1-graph.json"),
                     ("lifecycle-2", "c1-source-changed-graph.json"),
                     ("lifecycle-3", "c1-no-solo-graph.json")):
    harness("compare", LEDGERS / ledger, RUN / f"{name}-census.json", RUN / f"{name}-report.json",
            log=f"compare-{name}.log")

harness("compare", RUN / "lifecycle-3-census.json", RUN / "lifecycle-4-census.json",
        RUN / "lifecycle-4-report.json", log="lifecycle-4-compare.log")

print("lifecycle lanes complete")