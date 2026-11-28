"""Supplementary INV-01 experiments: W-09 intervening change, lock contention,
and ReadOnly-vs-EnableWal isolation. Appends to the main results file."""
import json
import os
import shutil
import subprocess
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

results = json.loads((RUN_ROOT / "results.json").read_text(encoding="utf-8"))


def harness(*args: str) -> dict:
    proc = subprocess.run(["dotnet", str(HARNESS_DLL), *args],
                          capture_output=True, text=True, env=ENV, timeout=180)
    name = f"{args[0]}-supp-{int(time.time() * 1000)}.log"
    (LOG_DIR / name).write_text(
        f"$ dotnet inv-harness.dll {' '.join(args)}\n\n{proc.stdout}\n{proc.stderr}", encoding="utf-8")
    try:
        return json.loads(proc.stdout)
    except json.JSONDecodeError:
        return {"raw_stdout": proc.stdout, "stderr": proc.stderr, "returncode": proc.returncode}


def copy_tree(src: Path, dst: Path):
    if dst.exists():
        shutil.rmtree(dst)
    shutil.copytree(src, dst)


def kill_child(mode: str, work: Path, tag: str) -> dict:
    ready = work / f"ready-{tag}.txt"
    if ready.exists():
        ready.unlink()
    proc = subprocess.Popen(["dotnet", str(HARNESS_DLL), mode, str(work)] + (
        [] if mode == "holdlock" else ["commit-incompat", str(ready)]),
        stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, env=ENV)
    deadline = time.time() + 30
    while not ready.exists() and time.time() < deadline:
        if proc.poll() is not None:
            return {"child_error": f"exited early with {proc.returncode}"}
        time.sleep(0.05)
    if not ready.exists():
        proc.kill()
        return {"child_error": "ready file never appeared"}
    time.sleep(0.3)
    proc.kill()
    proc.wait()
    ready.unlink()
    return {"child_killed": True, "mode": mode}


def record(case: str, step: str, payload: dict):
    results.setdefault(case, {})[step] = payload
    (RUN_ROOT / "progress.json").write_text(json.dumps(results, indent=2), encoding="utf-8")


def snapshot(work: Path) -> dict:
    return harness("inventory", str(work))


# --- W-09: successful preflight invalidated by an intervening state change ---
work = RUN_ROOT / "W-09-intervening-change" / "work"
record("W-09-intervening-change", "fixture", harness("write", str(work), "compat"))
record("W-09-intervening-change", "preflight-before-change",
       harness("preflight", str(work)))
record("W-09-intervening-change", "intervening-writer",
       kill_child("writer", work, "w9"))
record("W-09-intervening-change", "files-after-intervening-writer", snapshot(work))
state = RUN_ROOT / "W-09-intervening-change" / "state"
copy_tree(work, state)
record("W-09-intervening-change", "state-checkpointed", harness("dumpstate", str(state), "checkpointed"))
record("W-09-intervening-change", "state-recovered", harness("dumpstate", str(state), "recovered"))
record("W-09-intervening-change", "openstore-after-change", harness("openstore", str(work)))

# --- Lock contention: intervening writer holds the store during preflight ---
work2 = RUN_ROOT / "W-09b-lock-contention" / "work"
record("W-09b-lock-contention", "fixture", harness("write", str(work2), "compat"))
ready = work2 / "ready-hold.txt"
if ready.exists():
    ready.unlink()
proc = subprocess.Popen(["dotnet", str(HARNESS_DLL), "holdlock", str(work2), str(ready)],
                        stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, env=ENV)
deadline = time.time() + 30
while not ready.exists() and time.time() < deadline and proc.poll() is None:
    time.sleep(0.05)
time.sleep(0.3)
record("W-09b-lock-contention", "writer-holds-lock", {"ready": ready.exists()})
record("W-09b-lock-contention", "preflight-while-locked", harness("preflight", str(work2)))
record("W-09b-lock-contention", "openstore-while-locked", harness("openstore", str(work2)))
proc.kill()
proc.wait()
ready.unlink()
record("W-09b-lock-contention", "preflight-after-unlock", harness("preflight", str(work2)))

# --- ReadOnly vs EnableWal isolation on the W-03 fixture ---
w3 = RUN_ROOT / "W-03-compat-main-wal-incompat"
if (w3 / "work").exists():
    for mode in ("checkpointed", "readonly-waltrue", "recovered"):
        copy_tree(w3 / "work", w3 / f"view-{mode}")
        record("W-03-readonly-vs-enablewal", f"view-{mode}",
               harness("dumpstate", str(w3 / f"view-{mode}"), mode))
else:
    record("W-03-readonly-vs-enablewal", "error", {"error": "W-03 fixture missing"})

results["summary"] = {"cases": sorted(k for k in results if k not in ("environment", "summary"))}
(RUN_ROOT / "results.json").write_text(json.dumps(results, indent=2), encoding="utf-8")
print("done:", json.dumps(results["summary"]))