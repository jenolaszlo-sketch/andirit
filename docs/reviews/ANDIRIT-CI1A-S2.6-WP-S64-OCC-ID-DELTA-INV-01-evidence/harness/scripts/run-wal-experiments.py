"""Driver for the WAL-aware preflight adversarial experiments (INV-01).

Runs each case in an isolated fixture directory, invokes the production
preflight / writable open, and records file-level before/after state.
"""
import json
import os
import shutil
import subprocess
import sys
import time
from pathlib import Path

RUN_ROOT = Path(r"C:\Windows\Temp\opencode\s64-delta-inv\wal-run")
HARNESS_DLL = Path(r"D:\opencode\s64-delta-inv\occ-id-delta-inv-01\inv-harness\bin\Release\net10.0\inv-harness.dll")
NATIVE_DLL = Path(os.path.expandvars(r"%USERPROFILE%\.nuget\packages\latticedbsharp\0.2.0\runtimes\win-x64\native\lattice.dll"))
LOG_DIR = RUN_ROOT / "logs"

ENV = dict(os.environ)
ENV["LATTICEDBSHARP_NATIVE_LIBRARY"] = str(NATIVE_DLL)
ENV["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"
ENV["DOTNET_NOLOGO"] = "1"

results = {}


def harness(*args: str) -> dict:
    proc = subprocess.run(
        ["dotnet", str(HARNESS_DLL), *args],
        capture_output=True, text=True, env=ENV, timeout=180,
    )
    log_name = f"{args[0]}-{int(time.time() * 1000)}.log"
    (LOG_DIR / log_name).write_text(
        f"$ dotnet inv-harness.dll {' '.join(args)}\n\n{proc.stdout}\n{proc.stderr}", encoding="utf-8")
    try:
        return json.loads(proc.stdout)
    except json.JSONDecodeError:
        return {"raw_stdout": proc.stdout, "stderr": proc.stderr, "returncode": proc.returncode}


def copy_tree(src: Path, dst: Path):
    if dst.exists():
        shutil.rmtree(dst)
    shutil.copytree(src, dst)


def kill_writer(mode: str, work: Path, tag: str) -> dict:
    """Run a child writer that leaves the database open, then kill it hard."""
    ready = work / f"ready-{tag}.txt"
    if ready.exists():
        ready.unlink()
    proc = subprocess.Popen(
        ["dotnet", str(HARNESS_DLL), "writer", str(work), mode, str(ready)],
        stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, env=ENV,
    )
    deadline = time.time() + 30
    while not ready.exists() and time.time() < deadline:
        if proc.poll() is not None:
            return {"writer_error": f"child exited early with {proc.returncode}"}
        time.sleep(0.05)
    if not ready.exists():
        proc.kill()
        return {"writer_error": "ready file never appeared"}
    time.sleep(0.3)
    proc.kill()
    proc.wait()
    ready.unlink()
    return {"writer_killed": True, "mode": mode}


def record(case: str, step: str, payload: dict):
    results.setdefault(case, {})[step] = payload
    (RUN_ROOT / "progress.json").write_text(json.dumps(results, indent=2), encoding="utf-8")


def snapshot(work: Path) -> dict:
    return harness("inventory", str(work))


def run_case(base_case: str, writer_mode: str | None, preflight: bool = True,
             openstore: bool = True, corrupt: str | None = None, delete_wal: bool = False,
             tag: str | None = None):
    case = tag or (base_case + (f"-{writer_mode}" if writer_mode else "") +
                   (f"-{corrupt}" if corrupt else "") + ("-nowal" if delete_wal else ""))
    work = RUN_ROOT / case / "work"
    built = harness("write", str(work), base_case)
    if "files" not in built:
        record(case, "fixture", built)
        return
    record(case, "fixture", built)

    if writer_mode:
        record(case, "writer", kill_writer(writer_mode, work, "w1"))
        record(case, "post-writer-files", snapshot(work))
    if corrupt:
        record(case, "corrupt", harness("walcorrupt", str(work), corrupt))
    if delete_wal:
        record(case, "deletewal", harness("deletewal", str(work)))

    state_dir = RUN_ROOT / case / "state"
    copy_tree(work, state_dir)
    record(case, "state-checkpointed", harness("dumpstate", str(state_dir), "checkpointed"))
    record(case, "state-recovered", harness("dumpstate", str(state_dir), "recovered"))
    record(case, "preflight-view", harness("readpreflightpairs", str(state_dir)))

    if preflight:
        pf = RUN_ROOT / case / "preflight"
        copy_tree(work, pf)
        record(case, "preflight", harness("preflight", str(pf)))

    if openstore:
        op = RUN_ROOT / case / "openstore"
        copy_tree(work, op)
        record(case, "openstore", harness("openstore", str(op)))


def main():
    RUN_ROOT.mkdir(parents=True, exist_ok=True)
    LOG_DIR.mkdir(parents=True, exist_ok=True)
    record("environment", "env", harness("env"))

    # --- Controls: no WAL content ---
    run_case("compat", None, tag="W-01-compat-nowal")
    run_case("incompat-gen2", None, tag="W-02-incompat-nowal")
    run_case("units-only", None, tag="W-02b-units-only-nowal")

    # --- WAL with committed content ---
    run_case("compat", "commit-incompat", tag="W-03-compat-main-wal-incompat")
    run_case("incompat-gen2", "commit-compat", tag="W-04-incompat-main-wal-compat")
    run_case("compat", "commit-compat", tag="W-05-compat-main-wal-compat")
    run_case("incompat-gen2", "commit-schema1", tag="W-06-incompat-main-wal-incompat")

    # --- Uncommitted WAL content ---
    run_case("compat", "nocommit-incompat", tag="W-07-compat-main-wal-uncommitted")

    # --- Abnormal termination with torn tail ---
    run_case("compat", "commit-incompat", corrupt="appendtorn", tag="W-08-compat-main-wal-incompat-torn")

    # --- Invalid / missing WAL ---
    run_case("compat", "commit-compat", delete_wal=True, tag="W-10a-missing-wal")
    run_case("compat", "commit-incompat", corrupt="garbage", tag="W-10b-garbage-wal")
    run_case("compat", "commit-incompat", corrupt="uuid", tag="W-10c-uuid-mismatch-wal")
    run_case("compat", "commit-incompat", corrupt="directory", tag="W-10d-wal-is-directory")

    results["summary"] = {
        "cases": sorted(k for k in results if k not in ("environment", "summary")),
    }
    (RUN_ROOT / "results.json").write_text(json.dumps(results, indent=2), encoding="utf-8")
    print(json.dumps(results["summary"], indent=2))


if __name__ == "__main__":
    main()