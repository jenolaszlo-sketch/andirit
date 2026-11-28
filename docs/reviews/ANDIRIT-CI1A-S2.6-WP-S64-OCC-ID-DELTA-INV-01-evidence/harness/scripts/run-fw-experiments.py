"""Driver for the INV-02 framework-inventory adversarial experiments.

Builds isolated reference-pack copies under D:\\opencode\\s64-delta-inv\\packs
(the packs root derived by the production resolver when the harness runs
self-contained), mutates them per case, and records resolver/compiler outcomes.
"""
import json
import os
import random
import shutil
import subprocess
import sys
import time
import xml.etree.ElementTree as ET
from pathlib import Path

INV = Path(r"D:\opencode\s64-delta-inv")
REAL_PACKS = Path(r"C:\Program Files\dotnet\packs")
ISO_PACKS = INV / "packs"
FW_RUN = INV / "fw-run"
BASELINE_APP = INV / "fw" / "baseline" / "Andirit.CSharp.Tests.dll"
ISO_APP = INV / "fw" / "bin" / "app" / "Andirit.CSharp.Tests.dll"
ISO_APP_EXE = INV / "fw" / "bin" / "app" / "Andirit.CSharp.Tests.exe"
MASTER = INV / "fw" / "master-packs"
LOG_DIR = FW_RUN / "logs"

ENV = dict(os.environ)
ENV["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"
ENV["DOTNET_NOLOGO"] = "1"

FAMILIES = {
    "Microsoft.NETCore.App.Ref": ["8.0.31", "9.0.20", "10.0.12"],
    "NETStandard.Library.Ref": ["2.1.0"],
}
TFMS = ["net8.0", "net9.0", "net10.0", "netstandard2.1"]
TARGET = "net10.0"
NET10_PACK = MASTER / "Microsoft.NETCore.App.Ref" / "10.0.12"

results = {}


def run(app: str, *args: str, exe: bool = False) -> dict:
    command = [str(Path(app))] if exe else ["dotnet", str(Path(app))]
    proc = subprocess.run(command + list(args), capture_output=True, text=True, env=ENV, timeout=600)
    (LOG_DIR / f"{args[0]}-{int(time.time() * 1000)}.log").write_text(
        f"$ {' '.join(command + list(args))}\n\n{proc.stdout}\n{proc.stderr}", encoding="utf-8")
    try:
        return json.loads(proc.stdout)
    except json.JSONDecodeError:
        return {"raw_stdout": proc.stdout, "stderr": proc.stderr, "returncode": proc.returncode}


def record(case: str, step: str, payload: dict):
    results.setdefault(case, {})[step] = payload
    (FW_RUN / "progress.json").write_text(json.dumps(results, indent=2), encoding="utf-8")


def copy_isolated(dst: Path, src: Path = REAL_PACKS):
    """Copy only ref/ + data/ from a family/version into the isolated root."""
    if dst.exists():
        shutil.rmtree(dst)
    dst.mkdir(parents=True)
    family, version = dst.parent.name, dst.name
    shutil.copytree(src / family / version / "ref", dst / "ref")
    shutil.copytree(src / family / version / "data", dst / "data")


def build_masters():
    for family, versions in FAMILIES.items():
        for version in versions:
            copy_isolated(MASTER / family / version)
            copy_isolated(ISO_PACKS / family / version, MASTER)


def fresh_net10(tag: str) -> Path:
    dst = ISO_PACKS / "Microsoft.NETCore.App.Ref" / "10.0.12"
    copy_isolated(dst, MASTER)
    (FW_RUN / f"manifest-{tag}.txt").write_text(
        json.dumps(sorted(p.name for p in (dst / "ref" / TARGET).glob("*.dll")), indent=0),
        encoding="utf-8")
    return dst


def marker_asm(path: Path, name: str, version: str, marker: str):
    run(ISO_APP_EXE, "mkasm", str(path), name, version, marker, exe=True)


def inventory(pack_dir: Path) -> dict:
    ref_dir = pack_dir / "ref" / TARGET
    files = sorted(p.name for p in ref_dir.glob("*.dll"))
    listed = []
    try:
        tree = ET.parse(pack_dir / "data" / "FrameworkList.xml")
        for element in tree.getroot().iter("File"):
            if (element.get("Type") or "").lower() == "managed":
                listed.append(element.get("Path"))
    except Exception as exception:
        listed = [f"<parse error: {exception}>"]
    return {"files": files, "listed": sorted(listed)}


def main():
    ISO_PACKS.mkdir(parents=True, exist_ok=True)
    FW_RUN.mkdir(parents=True, exist_ok=True)
    LOG_DIR.mkdir(parents=True, exist_ok=True)
    build_masters()

    record("environment", "baseline-env", run(BASELINE_APP, "env"))
    record("environment", "isolated-env", run(ISO_APP_EXE, "env", exe=True))

    # --- Baseline against the real machine packs (framework-dependent run) ---
    for tfm in TFMS:
        record("F-01-baseline-real-packs", f"resolve-{tfm}", run(BASELINE_APP, "resolve", tfm))
        record("F-01-baseline-real-packs", f"analyze-{tfm}", run(BASELINE_APP, "analyze", tfm, "plain"))
    record("F-01-baseline-real-packs", "analyze-netstandard21-half",
           run(BASELINE_APP, "analyze", "netstandard2.1", "half"))
    record("F-01-baseline-real-packs", "analyze-unsupported-netstandard20",
           run(BASELINE_APP, "analyze", "netstandard2.0", "plain"))
    record("F-01-baseline-real-packs", "analyze-unsupported-net6",
           run(BASELINE_APP, "analyze", "net6.0", "plain"))
    record("F-01-baseline-real-packs", "analyze-unsupported-net10-windows",
           run(BASELINE_APP, "analyze", "net10.0-windows", "plain"))

    # --- F-01: unmodified isolated copy must produce identical identities ---
    fresh_net10("f01")
    for tfm in TFMS:
        record("F-01-isolated-unmodified", f"resolve-{tfm}", run(ISO_APP_EXE, "resolve", tfm, exe=True))
        record("F-01-isolated-unmodified", f"analyze-{tfm}", run(ISO_APP_EXE, "analyze", tfm, "plain", exe=True))

    base_resolve = results["F-01-baseline-real-packs"][f"resolve-{TARGET}"]
    base_digest = results["F-01-baseline-real-packs"][f"analyze-{TARGET}"].get("descriptor_digest")
    iso_digest = results["F-01-isolated-unmodified"][f"analyze-{TARGET}"].get("descriptor_digest")
    record("F-01-isolated-unmodified", "equivalence", {
        "reference_count_equal": base_resolve.get("reference_count") ==
            results["F-01-isolated-unmodified"][f"resolve-{TARGET}"].get("reference_count"),
        "reference_set_hash_equal": base_resolve.get("reference_set_hash") ==
            results["F-01-isolated-unmodified"][f"resolve-{TARGET}"].get("reference_set_hash"),
        "descriptor_digest_equal": base_digest == iso_digest,
        "baseline_digest": base_digest,
        "isolated_digest": iso_digest,
    })

    # --- F-03: removal of an unused (not required by the probe) listed assembly ---
    pack = fresh_net10("f03")
    unused = "Microsoft.Win32.Registry.dll"
    (pack / "ref" / TARGET / unused).unlink()
    record("F-03-remove-listed-unused", "fixture", inventory(pack))
    record("F-03-remove-listed-unused", "resolve", run(ISO_APP_EXE, "resolve", TARGET, exe=True))
    record("F-03-remove-listed-unused", "analyze", run(ISO_APP_EXE, "analyze", TARGET, "plain", exe=True))

    # --- F-04/F-09: unexpected unlisted reference assembly enters the context ---
    pack = fresh_net10("f04")
    marker_asm(pack / "ref" / TARGET / "Probe.Marker.dll", "Probe.Marker", "1.0.0.0", "UNEXPECTED-EXTRA-ENTRY")
    record("F-04-add-unlisted", "fixture", inventory(pack))
    record("F-04-add-unlisted", "resolve", run(ISO_APP_EXE, "resolve", TARGET, exe=True))
    record("F-04-add-unlisted", "analyze-plain", run(ISO_APP_EXE, "analyze", TARGET, "plain", exe=True))
    record("F-04-add-unlisted", "analyze-marker", run(ISO_APP_EXE, "analyze", TARGET, "marker", exe=True))

    # --- F-05: substitution with a different valid assembly (same file name) ---
    pack = fresh_net10("f05")
    marker_asm(pack / "ref" / TARGET / "Probe.Marker.dll", "Probe.Marker", "1.0.0.0", "SUBSTITUTE-IDENTITY")
    (pack / "ref" / TARGET / "System.Collections.dll").unlink()
    shutil.copy(pack / "ref" / TARGET / "Probe.Marker.dll", pack / "ref" / TARGET / "System.Collections.dll")
    record("F-05-substitute-valid", "fixture", inventory(pack))
    record("F-05-substitute-valid", "resolve", run(ISO_APP_EXE, "resolve", TARGET, exe=True))
    record("F-05-substitute-valid", "analyze-plain", run(ISO_APP_EXE, "analyze", TARGET, "plain", exe=True))

    # --- F-06: substitution with an assembly from another framework family ---
    pack = fresh_net10("f06")
    shutil.copy(MASTER / "Microsoft.NETCore.App.Ref" / "8.0.31" / "ref" / "net8.0" / "System.Runtime.dll",
                pack / "ref" / TARGET / "System.Runtime.dll")
    record("F-06-cross-family-substitute", "fixture", inventory(pack))
    record("F-06-cross-family-substitute", "resolve", run(ISO_APP_EXE, "resolve", TARGET, exe=True))
    record("F-06-cross-family-substitute", "analyze-plain", run(ISO_APP_EXE, "analyze", TARGET, "plain", exe=True))

    # --- F-07: same assembly name, materially different content/API ---
    pack = fresh_net10("f07")
    marker_asm(pack / "ref" / TARGET / "System.Collections.dll", "System.Collections", "10.0.0.0", "FAKE-SYSTEM-COLLECTIONS")
    record("F-07-same-name-different-content", "fixture", inventory(pack))
    record("F-07-same-name-different-content", "resolve", run(ISO_APP_EXE, "resolve", TARGET, exe=True))
    record("F-07-same-name-different-content", "analyze-plain", run(ISO_APP_EXE, "analyze", TARGET, "plain", exe=True))

    # --- F-08: inventory entry with no corresponding assembly ---
    pack = fresh_net10("f08")
    list_path = pack / "data" / "FrameworkList.xml"
    tree = ET.parse(list_path)
    entry = ET.Element("File", {"Type": "Managed", "Path": f"ref/{TARGET}/Ghost.Assembly.dll",
                                "AssemblyName": "Ghost.Assembly", "PublicKeyToken": "", "AssemblyVersion": "1.0.0.0"})
    tree.getroot().append(entry)
    tree.write(list_path, encoding="utf-8", xml_declaration=True)
    record("F-08-listed-but-absent", "fixture", inventory(pack))
    record("F-08-listed-but-absent", "resolve", run(ISO_APP_EXE, "resolve", TARGET, exe=True))
    record("F-08-listed-but-absent", "analyze", run(ISO_APP_EXE, "analyze", TARGET, "plain", exe=True))

    # --- F-10: malformed inventory ---
    pack = fresh_net10("f10")
    raw = (pack / "data" / "FrameworkList.xml").read_text(encoding="utf-8")
    (pack / "data" / "FrameworkList.xml").write_text(raw[: len(raw) // 2], encoding="utf-8")
    record("F-10-malformed-inventory", "fixture", {"truncated_length": len(raw) // 2})
    record("F-10-malformed-inventory", "resolve", run(ISO_APP_EXE, "resolve", TARGET, exe=True))
    record("F-10-malformed-inventory", "analyze", run(ISO_APP_EXE, "analyze", TARGET, "plain", exe=True))

    pack = fresh_net10("f10b")
    (pack / "data" / "FrameworkList.xml").unlink()
    record("F-10b-missing-inventory", "fixture", {"inventory_present": False})
    record("F-10b-missing-inventory", "resolve", run(ISO_APP_EXE, "resolve", TARGET, exe=True))

    # --- F-11: equivalent inventory with different enumeration ordering ---
    pack = fresh_net10("f11")
    list_path = pack / "data" / "FrameworkList.xml"
    tree = ET.parse(list_path)
    files = [element for element in tree.getroot() if element.tag == "File"]
    random.Random(20261128).shuffle(files)
    for element in files:
        tree.getroot().remove(element)
    for element in files:
        tree.getroot().append(element)
    tree.write(list_path, encoding="utf-8", xml_declaration=True)
    record("F-11-shuffled-inventory", "fixture", {"inventory_order": "shuffled"})
    record("F-11-shuffled-inventory", "resolve", run(ISO_APP_EXE, "resolve", TARGET, exe=True))
    record("F-11-shuffled-inventory", "analyze", run(ISO_APP_EXE, "analyze", TARGET, "plain", exe=True))
    record("F-11-shuffled-inventory", "equivalence", {
        "descriptor_digest_equal": results["F-11-shuffled-inventory"]["analyze"].get("descriptor_digest") == base_digest,
        "reference_set_hash_equal": results["F-11-shuffled-inventory"]["resolve"].get("reference_set_hash") ==
            base_resolve.get("reference_set_hash"),
    })

    # --- F-12: duplicate / conflicting assembly identities ---
    pack = fresh_net10("f12")
    marker_asm(pack / "ref" / TARGET / "Dup.A.dll", "Dup.Identity", "1.0.0.0", "DUPLICATE-A")
    marker_asm(pack / "ref" / TARGET / "Dup.B.dll", "Dup.Identity", "1.0.0.0", "DUPLICATE-B")
    record("F-12-duplicate-identity", "fixture", inventory(pack))
    record("F-12-duplicate-identity", "resolve", run(ISO_APP_EXE, "resolve", TARGET, exe=True))
    record("F-12-duplicate-identity", "analyze-plain", run(ISO_APP_EXE, "analyze", TARGET, "plain", exe=True))
    record("F-12-duplicate-identity", "analyze-marker", run(ISO_APP_EXE, "analyze", TARGET, "marker", exe=True))

    results["summary"] = {"cases": sorted(k for k in results if k != "summary")}
    (FW_RUN / "results.json").write_text(json.dumps(results, indent=2), encoding="utf-8")
    print(json.dumps(results["summary"], indent=2))


if __name__ == "__main__":
    main()