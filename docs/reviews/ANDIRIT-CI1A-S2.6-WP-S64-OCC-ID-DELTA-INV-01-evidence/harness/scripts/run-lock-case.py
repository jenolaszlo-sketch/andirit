"""Re-run the W-09b lock-contention case with a sharing-violation-tolerant snapshot."""
import json
import os
import subprocess
import time
from pathlib import Path

RUN_ROOT = Path(r"C:\Windows\Temp\opencode\s64-delta-inv\wal-run")
HARNESS_DLL = Path(r"D:\opencode\s64-delta-inv\occ-id-delta-inv-01\inv-harness\bin\Release\net10.0\inv-harness.dll")
NATIVE_DLL = Path(os.path.expandvars(r"%USERPROFILE%\.nuget\packages\latticedbsharp\0.2.0\runtimes\win-x64\native\lattice.dll"))
LOG_DIR = RUN_ROOT / "logs"
ENV = dict(os.environ)
ENV["LATTICEDBSHARP_NATIVE_LIBRARY"] = str(NATIVE_DLL)
ENV["DOTNET_NOLOGO"] = "1"

results = json.loads((RUN_ROOT / "results.json").read_text(encoding="utf-8"))


def harness(*args: str) -> dict:
    proc = subprocess.run(["dotnet", str(HARNESS_DLL), *args],
                          capture_output=True, text=True, env=ENV, timeout=180)
    (LOG_DIR / f"{args[0]}-lock2-{int(time.time() * 1000)}.log").write_text(
        f"$ dotnet inv-harness.dll {' '.join(args)}\n\n{proc.stdout}\n{proc.stderr}", encoding="utf-8")
    try:
        return json.loads(proc.stdout)
    except json.JSONDecodeError:
        return {"raw_stdout": proc.stdout, "returncode": proc.returncode}


work = RUN_ROOT / "W-09b-lock-contention" / "work"
results["W-09b-lock-contention"] = {}
results["W-09b-lock-contention"]["fixture"] = harness("write", str(work), "compat")

ready = work / "ready-hold.txt"
if ready.exists():
    ready.unlink()
proc = subprocess.Popen(["dotnet", str(HARNESS_DLL), "holdlock", str(work), str(ready)],
                        stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, env=ENV)
deadline = time.time() + 30
while not ready.exists() and time.time() < deadline and proc.poll() is None:
    time.sleep(0.05)
time.sleep(0.5)
results["W-09b-lock-contention"]["writer-holds-lock"] = {"ready": ready.exists()}
results["W-09b-lock-contention"]["preflight-while-locked"] = harness("preflight", str(work))
results["W-09b-lock-contention"]["openstore-while-locked"] = harness("openstore", str(work))
proc.kill()
proc.wait()
ready.unlink()
results["W-09b-lock-contention"]["preflight-after-unlock"] = harness("preflight", str(work))

(RUN_ROOT / "results.json").write_text(json.dumps(results, indent=2), encoding="utf-8")
pf = results["W-09b-lock-contention"]["preflight-while-locked"]
print(json.dumps({
    "preflight_while_locked": {k: pf.get(k) for k in ("outcome", "detail", "files_unchanged")},
    "openstore_while_locked": {k: results["W-09b-lock-contention"]["openstore-while-locked"].get(k)
                               for k in ("outcome", "detail", "files_unchanged")},
    "preflight_after_unlock": results["W-09b-lock-contention"]["preflight-after-unlock"]["outcome"],
}, indent=2))