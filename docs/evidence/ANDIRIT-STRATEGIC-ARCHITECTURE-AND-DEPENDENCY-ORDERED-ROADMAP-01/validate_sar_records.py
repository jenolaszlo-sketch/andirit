#!/usr/bin/env python3
"""Validate the SAR-01 machine-readable records and documentation consistency.

Documentation/strategy commission ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-
ORDERED-ROADMAP-01. Read-only: writes only validation-report.json and
validation-report.txt beside this script. Exit 0 when all checks pass, 1
otherwise.
"""
from __future__ import annotations

import json
import os
import sys
from collections import defaultdict, deque

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
COMMISSION = "ANDIRIT-STRATEGIC-ARCHITECTURE-AND-DEPENDENCY-ORDERED-ROADMAP-01"
BASELINE = "1cc294898add89b2019442945b2280a7f6ed265d"
R_COMP = "ANDIRIT-COMPETITIVE-LANDSCAPE-AND-GRAPH-DRIVEN-COMPILER-INTELLIGENCE-FEASIBILITY-01"
R_INT = "ANDIRIT-FSHARP-VBNET-AND-MANAGED-NATIVE-SEMANTIC-INTEROPERABILITY-FEASIBILITY-01"

DIMENSIONS = ("usefulness", "adoption", "differentiation", "leverage", "complexity", "cost", "risk")
BASELINE_STATUSES = {"verified", "partial", "proposed", "deferred", "unsupported"}
DISPOSITIONS = {"near_term", "conditional", "research_track", "deferred", "abandoned"}
TRACKS = {"core", "conditional-compiler-intelligence", "research", "deferred", "abandoned"}
CONFIDENCES = {"high", "medium", "low"}
FORBIDDEN_SCORE_KEYS = ("priority", "aggregate", "composite", "overall", "weighted", "total", "rank")

EXISTING_STABLE_IDS = sorted(
    ["CI-1", "CI-2", "DI-1", "DI-2", "DI-3", "DI-4", "RF-1", "TI-1", "DF-1"]
    + [f"COMP-0{i}" for i in range(1, 7)]
    + [f"LI-ELX-0{i}" for i in range(1, 9)]
    + [f"LI-ECM-0{i}" for i in range(1, 10)] + ["LI-ECM-10"]
    + [f"LI-CS-0{i}" for i in range(1, 7)]
    + [f"LI-VRS-0{i}" for i in range(1, 4)]
    + ["LI-ALL-01", "LI-ALL-02"]
)

SAR_DOCS = [
    "SAR-D00-scope-and-assumptions.md",
    "SAR-D01-baseline-evidence.md",
    "SAR-D02-scoring-model.md",
    "SAR-D03-feature-register.md",
    "SAR-D04-dependency-dag.md",
    "SAR-D05-family-evaluation.md",
    "SAR-D06-waves-and-tracks.md",
    "SAR-D07-slices-critical-paths-defer-abandon.md",
    "SAR-D08-research-brief-competitive-compiler-intelligence.md",
    "SAR-D09-research-brief-fsharp-vbnet-managed-native-interop.md",
    "SAR-D10-managed-interop-precedence.md",
    "SAR-D11-roadmap-reconciliation.md",
    "SAR-D12-mcp-dogfood-report.md",
    "SAR-D13-research-hypotheses.md",
    "SAR-D14-decisions-and-gates.md",
    "SAR-D15-terminal-report.md",
]

checks = []
errors = []
warnings = []


def check(name, condition, detail=""):
    status = "pass" if condition else "fail"
    checks.append({"name": name, "status": status, "detail": detail})
    if not condition:
        errors.append(f"{name}: {detail}")
    return condition


def load_json(name):
    path = os.path.join(HERE, name)
    if not check(f"{name} exists", os.path.isfile(path), name):
        return None
    try:
        with open(path, encoding="utf-8") as fh:
            return json.load(fh)
    except Exception as exc:  # noqa: BLE001
        check(f"{name} parses", False, str(exc))
        return None


def read_text(path):
    if not os.path.isfile(path):
        return None
    with open(path, encoding="utf-8") as fh:
        return fh.read()


# ---------------------------------------------------------------- load records
register = load_json("feature-register.json")
dependencies = load_json("feature-dependencies.json")
waves = load_json("roadmap-waves.json")
research = load_json("research-hypotheses.json")
decisions = load_json("decision-register.json")
gates = load_json("gate-results.json")
terminal = load_json("terminal-disposition.json")

if not all([register, dependencies, waves, research, decisions, gates, terminal]):
    print("FATAL: one or more JSON records missing/unparseable", file=sys.stderr)
    sys.exit(1)

# ---------------------------------------------------------------- identity
for label, obj in [
    ("feature-register", register), ("feature-dependencies", dependencies),
    ("roadmap-waves", waves), ("research-hypotheses", research),
    ("decision-register", decisions), ("gate-results", gates),
    ("terminal-disposition", terminal),
]:
    check(f"{label}.commission", obj.get("commission") == COMMISSION, str(obj.get("commission")))
    check(f"{label}.baseline", obj.get("baseline") == BASELINE, str(obj.get("baseline")))

check("register.schema", register.get("schema") == "andirit.sar.feature-register.v1")
check("dependencies.schema", dependencies.get("schema") == "andirit.sar.feature-dependencies.v1")
check("waves.schema", waves.get("schema") == "andirit.sar.roadmap-waves.v1")
check("research.schema", research.get("schema") == "andirit.sar.research-hypotheses.v1")
check("decisions.schema", decisions.get("schema") == "andirit.sar.decision-register.v1")
check("gates.schema", gates.get("schema") == "andirit.sar.gate-results.v1")
check("terminal.schema", terminal.get("schema") == "andirit.sar.terminal-disposition.v1")

# ---------------------------------------------------------------- feature register
features = register.get("features", [])
check("register.features non-empty", len(features) > 0, str(len(features)))
ids = [f.get("id") for f in features]
check("feature IDs unique", len(ids) == len(set(ids)), f"{len(ids)} ids, {len(set(ids))} unique")
by_id = {f["id"]: f for f in features}

missing_existing = [i for i in EXISTING_STABLE_IDS if i not in by_id]
check("all 44 existing stable IDs present", not missing_existing, ",".join(missing_existing))
check("existing ID count == 44", len(EXISTING_STABLE_IDS) == 44, str(len(EXISTING_STABLE_IDS)))

required_feature_fields = [
    "id", "title", "family", "candidate_type", "baseline_status", "disposition", "track",
    "wave", "summary", "source_refs", "scores", "confidence", "hard_dependencies",
    "soft_dependencies", "sequencing", "research_prerequisites", "alternatives", "parallelism",
]
field_problems = []
score_problems = []
forbidden_hits = []
for f in features:
    for field in required_feature_fields:
        if field not in f:
            field_problems.append(f"{f.get('id')}: missing {field}")
    if f.get("baseline_status") not in BASELINE_STATUSES:
        score_problems.append(f"{f.get('id')}: bad baseline_status {f.get('baseline_status')!r}")
    if f.get("disposition") not in DISPOSITIONS:
        score_problems.append(f"{f.get('id')}: bad disposition {f.get('disposition')!r}")
    if f.get("track") not in TRACKS:
        score_problems.append(f"{f.get('id')}: bad track {f.get('track')!r}")
    if f.get("confidence") not in CONFIDENCES:
        score_problems.append(f"{f.get('id')}: bad confidence {f.get('confidence')!r}")
    if not f.get("summary", "").strip():
        score_problems.append(f"{f.get('id')}: empty summary")
    if not f.get("source_refs"):
        score_problems.append(f"{f.get('id')}: empty source_refs")
    if not f.get("family"):
        score_problems.append(f"{f.get('id')}: empty family")
    scores = f.get("scores", {})
    if set(scores.keys()) != set(DIMENSIONS):
        score_problems.append(f"{f.get('id')}: dimensions {sorted(scores.keys())}")
    for dim, entry in scores.items():
        if not isinstance(entry, dict) or "score" not in entry or "rationale" not in entry:
            score_problems.append(f"{f.get('id')}.{dim}: malformed score entry")
            continue
        s = entry["score"]
        if not isinstance(s, int) or isinstance(s, bool) or not 1 <= s <= 5:
            score_problems.append(f"{f.get('id')}.{dim}: score {s!r} not int 1..5")
        if not str(entry["rationale"]).strip():
            score_problems.append(f"{f.get('id')}.{dim}: empty rationale")
    for key in f.keys():
        if any(bad in key.lower() for bad in FORBIDDEN_SCORE_KEYS):
            forbidden_hits.append(f"{f.get('id')}: key {key}")
check("feature required fields", not field_problems, "; ".join(field_problems[:10]))
check("feature enums/summaries/scores", not score_problems, "; ".join(score_problems[:10]))
check("no aggregate/priority/composite score keys", not forbidden_hits, "; ".join(forbidden_hits[:10]))

# ---------------------------------------------------------------- aliases
alias_map = register.get("alias_map", {})
alias_problems = []
for f in features:
    aof = f.get("alias_of")
    if not aof:
        continue
    if aof not in by_id:
        alias_problems.append(f"{f['id']}: alias_of {aof} unknown")
        continue
    canon = by_id[aof]
    if f["wave"] != canon["wave"] or f["track"] != canon["track"]:
        alias_problems.append(f"{f['id']}: wave/track differs from canonical")
    if f["hard_dependencies"]:
        alias_problems.append(f"{f['id']}: alias has hard dependencies")
    if canon.get("alias_of"):
        alias_problems.append(f"{f['id']}: alias chains")
check("alias integrity", not alias_problems, "; ".join(alias_problems))
check("alias_map matches entries",
      alias_map == {f["id"]: f["alias_of"] for f in features if f.get("alias_of")})

# ---------------------------------------------------------------- dependencies
dep_problems = []
for f in features:
    for dep in f["hard_dependencies"]:
        if dep not in by_id:
            dep_problems.append(f"{f['id']}: unknown hard dep {dep}")
        elif dep == f["id"]:
            dep_problems.append(f"{f['id']}: self dependency")
        elif by_id[dep].get("alias_of"):
            dep_problems.append(f"{f['id']}: hard dep on alias {dep}")
    for dep in f["soft_dependencies"]:
        if dep not in by_id:
            dep_problems.append(f"{f['id']}: unknown soft dep {dep}")
check("dependency references resolve; no self/alias hard deps", not dep_problems, "; ".join(dep_problems))

# DAG acyclicity (Kahn) over all hard edges
indeg = {f["id"]: 0 for f in features}
children = defaultdict(list)
for f in features:
    for dep in f["hard_dependencies"]:
        if dep in by_id:
            indeg[f["id"]] += 1
            children[dep].append(f["id"])
queue = deque(sorted(n for n, d in indeg.items() if d == 0))
topo = []
while queue:
    n = queue.popleft()
    topo.append(n)
    for c in sorted(children[n]):
        indeg[c] -= 1
        if indeg[c] == 0:
            queue.append(c)
check("hard-dependency DAG acyclic", len(topo) == len(features),
      f"topological {len(topo)} of {len(features)}")

# wave rules
wave_problems = []
for f in features:
    track = f["track"]
    wave = f["wave"]
    if track == "core" and not f.get("alias_of"):
        if not isinstance(wave, int) or isinstance(wave, bool) or not 0 <= wave <= 6:
            wave_problems.append(f"{f['id']}: core wave {wave!r} not int 0..6")
        else:
            for dep in f["hard_dependencies"]:
                d = by_id.get(dep)
                if d and d["track"] == "core" and not d.get("alias_of"):
                    if d["wave"] >= wave:
                        wave_problems.append(f"{f['id']}(W{wave}) dep {dep}(W{d['wave']}) not earlier wave")
    elif track != "core" and wave is not None:
        wave_problems.append(f"{f['id']}: non-core track with wave {wave!r}")
check("wave assignment and ordering rules", not wave_problems, "; ".join(wave_problems))

# dependencies record consistency
check("dependencies.acyclic flag", dependencies.get("acyclic") is True)
hard_edges = {(e["from"], e["to"]) for e in dependencies.get("hard_edges", [])}
expected_edges = {(f["id"], d) for f in features for d in f["hard_dependencies"]}
check("hard edges match register", hard_edges == expected_edges,
      f"{len(hard_edges)} vs {len(expected_edges)}")
check("dependencies.topological_order valid",
      sorted(dependencies.get("topological_order", [])) == sorted(ids))
check("dependencies.alias_entries match", dependencies.get("alias_entries") == alias_map)

# ---------------------------------------------------------------- waves record
wave_list = waves.get("waves", [])
check("waves 0..6 present", sorted(w.get("wave") for w in wave_list) == list(range(7)))
core_canonical = [f for f in features if f["track"] == "core" and not f.get("alias_of")]
listed = []
wave_problem_details = []
for w in wave_list:
    for field in ("id", "name", "goal", "entry_criteria", "exit_criteria", "features", "why"):
        if not w.get(field):
            wave_problem_details.append(f"wave {w.get('wave')}: missing {field}")
    for fid in w.get("features", []):
        if fid not in by_id:
            wave_problem_details.append(f"wave {w.get('wave')}: unknown {fid}")
        elif by_id[fid].get("alias_of"):
            wave_problem_details.append(f"wave {w.get('wave')}: alias {fid} listed")
        elif by_id[fid]["wave"] != w["wave"]:
            wave_problem_details.append(f"wave {w.get('wave')}: {fid} belongs to W{by_id[fid]['wave']}")
        else:
            listed.append(fid)
check("wave structure and membership", not wave_problem_details, "; ".join(wave_problem_details))
check("waves cover all core canonical exactly once",
      sorted(listed) == sorted(f["id"] for f in core_canonical) and len(listed) == len(set(listed)))

ct = waves.get("conditional_tracks", [])
check("one conditional track", len(ct) == 1)
if ct:
    t = ct[0]
    check("conditional gate commission", t.get("gate_commission_id") == R_COMP)
    check("conditional has phases", len(t.get("phases", [])) >= 1)
    phase_features = [fid for p in t.get("phases", []) for fid in p.get("features", [])]
    check("conditional features valid",
          all(fid in by_id and by_id[fid]["track"] == "conditional-compiler-intelligence" for fid in phase_features),
          str(phase_features))
    check("conditional isolation note", "never invalidate" in t.get("negative_branch", ""))
    check("AIC-05 rejected within family", "AIC-05" in t.get("rejected_within_family", []))

rt = waves.get("research_track", {})
check("research track questions == COMP IDs",
      sorted(rt.get("questions", [])) == [f"COMP-0{i}" for i in range(1, 7)])
check("deferred list matches register",
      sorted(waves.get("deferred_candidates", [])) ==
      sorted(f["id"] for f in features if f["track"] == "deferred"))
check("abandoned list matches register",
      sorted(waves.get("abandoned_candidates", [])) ==
      sorted(f["id"] for f in features if f["track"] == "abandoned"))
for fid in waves.get("deferred_candidates", []) + waves.get("abandoned_candidates", []):
    check(f"{fid} track/disposition consistent",
          fid in by_id and by_id[fid]["track"] in ("deferred", "abandoned")
          and by_id[fid]["wave"] is None)

# ---------------------------------------------------------------- research record
commissions = {c["id"]: c for c in research.get("commissions", [])}
check("R-COMP-01 present", "R-COMP-01" in commissions and commissions["R-COMP-01"].get("name") == R_COMP)
check("R-INT-01 present", "R-INT-01" in commissions and commissions["R-INT-01"].get("name") == R_INT)
if "R-COMP-01" in commissions and "R-INT-01" in commissions:
    check("research parallel", "R-INT-01" in commissions["R-COMP-01"].get("parallel_with", [])
          and "R-COMP-01" in commissions["R-INT-01"].get("parallel_with", []))
    check("research no hard dependency between commissions",
          not commissions["R-COMP-01"].get("hard_dependencies_on_other_research")
          and not commissions["R-INT-01"].get("hard_dependencies_on_other_research"))
check("research execution state prepared only",
      research.get("execution_state") == "prepared_only_not_commenced")
hyp_problems = []
hyp_ids = set()
for h in research.get("hypotheses", []):
    hid = h.get("id", "?")
    hyp_ids.add(hid)
    for field in ("id", "commission", "statement", "linked_features", "test_method",
                  "evidence_needed", "positive_consequence", "negative_consequence", "isolation_rule"):
        if not h.get(field):
            hyp_problems.append(f"{hid}: missing {field}")
    if h.get("commission") not in (R_COMP, R_INT):
        hyp_problems.append(f"{hid}: unknown commission")
    for fid in h.get("linked_features", []):
        if fid not in by_id:
            hyp_problems.append(f"{hid}: unknown feature {fid}")
check("hypotheses well-formed", not hyp_problems, "; ".join(hyp_problems))
check("H-01..H-14 present",
      {f"H-0{i}" for i in range(1, 10)} | {"H-10", "H-11", "H-12", "H-13", "H-14"} == hyp_ids)
check("H-06 isolation hypothesis present", any(h["id"] == "H-06" for h in research.get("hypotheses", [])))
check("research independence block",
      "R-COMP-01_and_R-INT-01" in research.get("independence", {})
      and "compiler_intelligence_isolation" in research.get("independence", {}))

# ---------------------------------------------------------------- decisions
dec_list = {d["id"]: d for d in decisions.get("decisions", [])}
expected_decs = {f"DEC-0{i}" for i in range(1, 10)} | {"DEC-10", "DEC-11", "DEC-12", "DEC-13"}
check("DEC-01..DEC-13 present", expected_decs == set(dec_list), str(sorted(set(dec_list))))
dec_problems = []
allowed_impacts = {"All features", "All core features", R_COMP, R_INT, "R-COMP-01", "R-INT-01"}
for d in decisions.get("decisions", []):
    for field in ("id", "title", "status", "decision", "rationale", "evidence"):
        if not d.get(field):
            dec_problems.append(f"{d.get('id')}: missing {field}")
    if "impacts" not in d or not isinstance(d["impacts"], list):
        dec_problems.append(f"{d.get('id')}: missing impacts list")
    for imp in d.get("impacts", []):
        if imp not in by_id and imp not in allowed_impacts:
            dec_problems.append(f"{d.get('id')}: unknown impact {imp}")
check("decisions well-formed", not dec_problems, "; ".join(dec_problems))
check("DEC-05 answers precedence yes",
      "DEC-05" in dec_list and dec_list["DEC-05"]["decision"].strip().startswith("Yes"))
check("DEC-06 isolation recorded", "DEC-06" in dec_list and "never invalidate" in dec_list["DEC-06"]["decision"])
check("DEC-11 disposition A", "DEC-11" in dec_list and dec_list["DEC-11"]["decision"].startswith("Terminal disposition A"))

# ---------------------------------------------------------------- gates
gate_list = gates.get("gates", [])
gate_ids = [g.get("id") for g in gate_list]
expected_gates = [f"G{i:02d}" for i in range(13)]
check("G00..G12 present in order", gate_ids == expected_gates, str(gate_ids))
gate_problems = []
for g in gate_list:
    if g.get("status") not in ("pass", "pass_with_limitations"):
        gate_problems.append(f"{g.get('id')}: status {g.get('status')!r}")
    if not g.get("evidence"):
        gate_problems.append(f"{g.get('id')}: no evidence")
    if not g.get("result"):
        gate_problems.append(f"{g.get('id')}: no result")
check("gates satisfied with evidence", not gate_problems, "; ".join(gate_problems))
check("gates.all_gates_satisfied", gates.get("all_gates_satisfied") is True)
check("gates.gate_id_set", gates.get("gate_id_set") == expected_gates)

# ---------------------------------------------------------------- terminal
check("terminal disposition A", terminal.get("terminal_disposition") == "A")
check("terminal gates match gate-results",
      terminal.get("gates") == {g["id"]: g["status"] for g in gate_list})
action = terminal.get("recommended_immediate_action")
check("exactly one recommended action", isinstance(action, dict) and action.get("id") == "ACT-01")
check("action not started", isinstance(action, dict) and action.get("not_started") is True)
check("action has justification", isinstance(action, dict) and bool(action.get("justification")))
check("terminal limitations recorded", len(terminal.get("limitations", [])) >= 5)
check("terminal evidence dir", terminal.get("evidence_directory", "").endswith(COMMISSION))

# ---------------------------------------------------------------- documentation
for doc in SAR_DOCS:
    check(f"doc exists {doc}", os.path.isfile(os.path.join(HERE, doc)))
readme = read_text(os.path.join(HERE, "README.md"))
check("evidence README exists", readme is not None)
if readme:
    for doc in SAR_DOCS:
        check(f"README links {doc}", doc in readme)

roadmap_path = os.path.join(REPO, "docs", "strategic-architecture-roadmap.md")
roadmap = read_text(roadmap_path)
check("strategic roadmap exists", roadmap is not None, "docs/strategic-architecture-roadmap.md")
if roadmap:
    for marker in (COMMISSION, BASELINE, "Terminal disposition: A", "ACT-01", "R-COMP-01", "R-INT-01",
                   "INT-01", "DEC-05"):
        check(f"strategic roadmap contains {marker[:40]}", marker in roadmap)
    check("strategic roadmap references evidence index", "README.md" in roadmap)

roadmap_root = read_text(os.path.join(REPO, "ROADMAP.md"))
check("ROADMAP.md exists", roadmap_root is not None)
if roadmap_root:
    check("ROADMAP.md original header preserved", roadmap_root.startswith("# Andirit Roadmap"))
    check("ROADMAP.md reconciliation section appended",
          "Strategic architecture and dependency-ordered roadmap (added 2026-12-26)" in roadmap_root)
    check("ROADMAP.md links strategic roadmap", "docs/strategic-architecture-roadmap.md" in roadmap_root)
    check("ROADMAP.md links SAR-D11", "SAR-D11-roadmap-reconciliation.md" in roadmap_root)
    check("ROADMAP.md preserves V2 ending", "does not store workflow reputation" in roadmap_root)

# generated docs content
d03 = read_text(os.path.join(HERE, SAR_DOCS[3])) or ""
check("D03 lists all feature IDs", all(f"`{i}`" in d03 for i in ids))
d04 = read_text(os.path.join(HERE, SAR_DOCS[4])) or ""
check("D04 declares acyclic", "acyclic" in d04.lower())
d05 = read_text(os.path.join(HERE, SAR_DOCS[5])) or ""
check("D05 covers families A-G", all(f"## Family {c} " in d05 for c in "ABCDEFG"))
d06 = read_text(os.path.join(HERE, SAR_DOCS[6])) or ""
check("D06 covers waves 0-6", all(f"## Wave {i} -" in d06 for i in range(7)))
check("D06 covers conditional track", "Conditional compiler-intelligence track" in d06)

# script self-presence
check("validator present", os.path.isfile(os.path.join(HERE, "validate_sar_records.py")))

# ---------------------------------------------------------------- report
passed = sum(1 for c in checks if c["status"] == "pass")
failed = sum(1 for c in checks if c["status"] == "fail")
report = {
    "schema": "andirit.sar.validation-report.v1",
    "commission": COMMISSION,
    "baseline": BASELINE,
    "validator": "validate_sar_records.py",
    "checks_total": len(checks),
    "checks_passed": passed,
    "checks_failed": failed,
    "result": "pass" if failed == 0 else "fail",
    "errors": errors,
    "warnings": warnings,
    "checks": checks,
}
with open(os.path.join(HERE, "validation-report.json"), "w", encoding="utf-8", newline="\n") as fh:
    json.dump(report, fh, indent=2)
    fh.write("\n")

lines = [
    "SAR-01 validation report",
    f"Commission: {COMMISSION}",
    f"Baseline: {BASELINE}",
    f"Checks: {passed}/{len(checks)} passed, {failed} failed",
    f"Result: {report['result']}",
    "",
]
if errors:
    lines.append("FAILURES:")
    lines.extend(f"  - {e}" for e in errors)
else:
    lines.append("All checks passed.")
lines.append("")
lines.append("Check list:")
for c in checks:
    lines.append(f"  [{c['status'].upper():4}] {c['name']}" + (f" — {c['detail']}" if c["status"] == "fail" and c["detail"] else ""))
with open(os.path.join(HERE, "validation-report.txt"), "w", encoding="utf-8", newline="\n") as fh:
    fh.write("\n".join(lines) + "\n")

print(f"SAR-01 validation: {passed}/{len(checks)} checks passed; result={report['result']}")
if failed:
    for e in errors:
        print("FAIL:", e, file=sys.stderr)
    sys.exit(1)
sys.exit(0)
