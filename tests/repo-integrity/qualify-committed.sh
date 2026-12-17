#!/usr/bin/env bash
# qualify-committed.sh - committed-artifact qualification.
#
# Contract (ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01, Phase A):
#   Fix -> commit -> qualify the COMMITTED revision -> independently verify.
#
# The qualification inputs are materialised from the exact commit with
# `git archive`, which is a pure source export: no .git directory, no checkout,
# no index, and therefore no way for uncommitted working-tree files to
# participate. The harness then verifies its own source identity against the
# registered commit before executing a single witness, and aborts if the tree it
# is about to qualify is not the tree that was registered.
#
# Usage:
#   qualify-committed.sh <commit> [--evidence <file>]
#
# Exit codes: 0 qualified, 1 qualification failed, 2 candidate not qualifiable.

set -uo pipefail

CANDIDATE="${1:-}"
EVIDENCE=""
IDENTITY_ONLY=no
REPO_OVERRIDE=""
MATERIALISE_DIR=""
EXPORT_DIR_ARG=""
[ -n "$CANDIDATE" ] || { echo "usage: qualify-committed.sh <commit> [--evidence <file>] [--identity-only] [--repo <path>]" >&2; exit 2; }
shift || true
while [ $# -gt 0 ]; do
    case "$1" in
        --evidence)      [ $# -ge 2 ] || { echo "--evidence requires a value" >&2; exit 2; }; EVIDENCE="$2"; shift 2 ;;
        --identity-only)  IDENTITY_ONLY=yes; shift ;;
        --materialise-dir) [ $# -ge 2 ] || { echo "--materialise-dir requires a value" >&2; exit 2; }; MATERIALISE_DIR="$2"; shift 2 ;;
        --export-dir)     [ $# -ge 2 ] || { echo "--export-dir requires a value" >&2; exit 2; }; EXPORT_DIR_ARG="$2"; shift 2 ;;
        --repo)          [ $# -ge 2 ] || { echo "--repo requires a value" >&2; exit 2; }; REPO_OVERRIDE="$2"; shift 2 ;;
        *) echo "unknown argument: $1" >&2; exit 2 ;;
    esac
done

if [ "$IDENTITY_ONLY" = yes ]; then
    # Two actions, used by witness CI-32 to prove identity verification detects a
    # source that is not the committed artifact:
    #   --materialise-dir <dir>  write a faithful export of <commit> to <dir>
    #   --identity-only --export-dir <dir>
    #                            verify an EXISTING directory against <commit>
    # Verifying a re-materialised copy could never detect a tamper, because the
    # materialisation would overwrite it.
    [ -n "$REPO_OVERRIDE" ] || { echo "--identity-only requires --repo <path>" >&2; exit 2; }
    REPO="$REPO_OVERRIDE"
    CANDIDATE_FULL=$(git -C "$REPO" rev-parse --verify "${CANDIDATE}^{commit}" 2>/dev/null) || {
        echo "FATAL: '$CANDIDATE' is not a commit in $REPO" >&2; exit 2
    }
    if [ "$MATERIALISE_DIR" != "" ]; then
        mkdir -p "$MATERIALISE_DIR" || exit 2
        git -C "$REPO" ls-tree -r -z "$CANDIDATE_FULL" |
        while IFS= read -r -d '' entry; do
            meta=${entry%%$'\t'*}; path=${entry#*$'\t'}
            set -- $meta; sha="$3"
            mkdir -p "$MATERIALISE_DIR/$(dirname "$path")" 2>/dev/null
            git -C "$REPO" cat-file blob "$sha" > "$MATERIALISE_DIR/$path" 2>/dev/null
        done
        echo "[identity] materialised to $MATERIALISE_DIR"
        exit 0
    fi
    VERIFY_DIR="${EXPORT_DIR_ARG:-}"
    [ -n "$VERIFY_DIR" ] || { echo "--identity-only requires --export-dir <path> to verify" >&2; exit 2; }
    git -C "$REPO" ls-tree -r "$CANDIDATE_FULL" | awk -v d="$VERIFY_DIR" '{print d "/" $4}' > "$VERIFY_DIR/.idp"
    git -C "$REPO" ls-tree -r "$CANDIDATE_FULL" | awk '{print $3}' > "$VERIFY_DIR/.idb"
    # Absolute paths passed as ARGUMENTS, not via --stdin-paths: --stdin-paths
    # resolves paths against the CWD, which made a verification run against the
    # wrong directory and report a match for tampered content.
    xargs -d '\n' -a "$VERIFY_DIR/.idp" -n 200 git hash-object --no-filters -- > "$VERIFY_DIR/.ide" 2>/dev/null
    total=$(wc -l < "$VERIFY_DIR/.idb" | tr -d ' ')
    matched=$(paste -d' ' "$VERIFY_DIR/.idb" "$VERIFY_DIR/.ide" | awk '$1 == $2' | wc -l | tr -d ' ')
    if [ "$total" -gt 0 ] && [ "$matched" = "$total" ]; then
        echo "[identity] MATCH ($matched/$total)"
        exit 0
    fi
    echo "[identity] MISMATCH ($matched/$total) - refusing"
    exit 2
fi

SCRIPT_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]:-$0}")" && pwd)
# --repo selects the repository whose objects are resolved. It was parsed and
# advertised but silently ignored here, which forced the driver to sit inside
# the working tree it is meant to be independent of (R2-F5). It fails closed
# and changes nothing else: materialisation, identity verification, the
# witness population and the reconciliation are all untouched.
if [ -n "$REPO_OVERRIDE" ]; then
    REPO=$(cd -- "$REPO_OVERRIDE" 2>/dev/null && pwd) || REPO=""
    if [ -z "$REPO" ] || ! git -C "$REPO" rev-parse --git-dir >/dev/null 2>&1; then
        echo "FATAL: --repo is not a usable git repository: $REPO_OVERRIDE" >&2
        exit 2
    fi
else
    REPO=$(cd -- "$SCRIPT_DIR/../.." && pwd)
fi

# ---------------------------------------------------------------- 1. record
CANDIDATE_FULL=$(git -C "$REPO" rev-parse --verify "$CANDIDATE^{commit}" 2>/dev/null) || {
    echo "FATAL: '$CANDIDATE' is not a commit in $REPO" >&2; exit 2
}
CANDIDATE_TREE=$(git -C "$REPO" rev-parse "$CANDIDATE_FULL^{tree}")
CANDIDATE_SUBJECT=$(git -C "$REPO" log -1 --format='%s' "$CANDIDATE_FULL")

echo "[qualify] candidate commit : $CANDIDATE_FULL"
echo "[qualify] candidate tree   : $CANDIDATE_TREE"
echo "[qualify] subject          : $CANDIDATE_SUBJECT"

# ---------------------------------------------------------------- 2. materialise
# The export is materialised on the SHARED drive, not in ${TMPDIR}: the
# cross-shell witnesses (CI-03, CI-04) must invoke the other shell against the
# same physical files, and /tmp on Windows is not visible to WSL while /tmp in
# WSL is not visible to Git bash. A shared-drive path that both shells can
# translate is the only way an export-based run can exercise cross-platform
# ownership at all.
shared_root=""
for cand in /d/temp /mnt/d/temp; do
    [ -d "$cand" ] && { shared_root="$cand/ri-qualify"; break; }
done
[ -n "$shared_root" ] || shared_root="${TMPDIR:-/tmp}/ri-qualify"
mkdir -p "$shared_root" 2>/dev/null || shared_root="${TMPDIR:-/tmp}/ri-qualify"
EXPORT_DIR=$(mktemp -d "$shared_root-XXXXXX")
trap 'rm -rf "$EXPORT_DIR"' EXIT

# Materialise by exact blob extraction, NOT `git archive`: archive honours
# `export-ignore` attributes and silently omits 334 files from this candidate,
# producing a tree that is not the committed tree. Reading each blob with
# `git cat-file blob` also applies no filters, so the bytes are exactly those
# registered in the commit. It uses no worktree, no checkout and no temporary
# index.
materialise() {
    git -C "$REPO" ls-tree -r -z "$CANDIDATE_FULL" |
    while IFS= read -r -d '' entry; do
        meta=${entry%%$'\t'*}
        path=${entry#*$'\t'}
        set -- $meta
        mode="$1"
        sha="$3"
        target="$EXPORT_DIR/$path"
        mkdir -p "$(dirname "$target")" 2>/dev/null || return 1
        git -C "$REPO" cat-file blob "$sha" > "$target" 2>/dev/null || return 1
        # Reproduce the committed mode. Seven files in this candidate are
        # 100755 and a re-add with core.filemode=false would record them as
        # 100644, changing the tree for reasons unrelated to the source.
        case "$mode" in
            100755) chmod 755 "$target" 2>/dev/null || true ;;
            *)      chmod 644 "$target" 2>/dev/null || true ;;
        esac
    done
}
materialise || { echo "FATAL: could not materialise the candidate tree" >&2; exit 2; }
echo "[qualify] materialised an exact-blob source export at $EXPORT_DIR"

# ---------------------------------------------------------------- 3. identity
# The harness must qualify the source it says it is qualifying. The identity
# check compares CONTENT directly - every export file's blob hash against the
# candidate tree's recorded blob hash - rather than rebuilding a tree.
# Rebuilding was tried and is structurally unreliable: on Windows the exec bit
# cannot be carried, and the repository's own .gitignore alters what a re-add
# sees. Both produced false mismatches on perfectly faithful exports.
identity_ok=no
candidate_count=0
matched_count=0
first_mismatch=""

git -C "$REPO" ls-tree -r "$CANDIDATE_FULL" | awk '{print $4}' > "$EXPORT_DIR/.cand-paths"
git -C "$REPO" ls-tree -r "$CANDIDATE_FULL" | awk '{print $3}' > "$EXPORT_DIR/.cand-blobs"
(
    cd "$EXPORT_DIR" || exit 1
    # --no-filters: hash the raw bytes, exactly as the commit recorded them.
    # --stdin-paths: one process for the whole population, in tree order.
    git hash-object --no-filters --stdin-paths < .cand-paths > .export-blobs 2>/dev/null
)

candidate_count=$(wc -l < "$EXPORT_DIR/.cand-blobs" | tr -d ' ')
matched_count=$(paste -d' ' "$EXPORT_DIR/.cand-blobs" "$EXPORT_DIR/.export-blobs" | awk '$1 == $2' | wc -l | tr -d ' ')
first_mismatch=$(paste -d' ' "$EXPORT_DIR/.cand-blobs" "$EXPORT_DIR/.export-blobs" "$EXPORT_DIR/.cand-paths" |
    awk '$1 != $2 {print $3; exit}')
if [ "$candidate_count" -gt 0 ] && [ "$matched_count" = "$candidate_count" ]; then
    identity_ok=yes
fi
exported_tree=content-identity-verified
        echo "[qualify] candidate blobs  : $candidate_count"
echo "[qualify] matched blobs    : $matched_count"
echo "[qualify] identity match   : $identity_ok"
[ -n "$first_mismatch" ] && echo "[qualify] first mismatch   : $first_mismatch"

if [ "$identity_ok" != yes ]; then
    echo "[qualify] FATAL: the materialised source does not match the registered candidate tree." >&2
    echo "[qualify] Refusing to qualify a source that is not the committed artifact." >&2
    exit 2
fi

# The witness harness must be the one from the candidate, not from the caller's
# working tree: resolve it from the export.
HARNESS="$EXPORT_DIR/tests/repo-integrity/run-witnesses.sh"
[ -f "$HARNESS" ] || { echo "FATAL: witness harness not present in the candidate" >&2; exit 2; }
TOOLS="$EXPORT_DIR/tools/repo-integrity"
[ -f "$TOOLS/claim-ownership.sh" ] || { echo "FATAL: ownership control not present in the candidate" >&2; exit 2; }

echo "[qualify] harness          : $HARNESS"
echo "[qualify] platform         : $(uname -s) / bash ${BASH_VERSION%%(*}"

# ---------------------------------------------------------------- 4. execute
WITNESS_OUT="$EXPORT_DIR/witness-output.txt"
LEDGER="$EXPORT_DIR/tests/repo-integrity/witness-ledger.tsv"
( cd "$EXPORT_DIR" && AA_WITNESS_LEDGER="$LEDGER" bash "$HARNESS" ) > "$WITNESS_OUT" 2>&1
rc=$?
echo "[qualify] witness exit     : $rc"

RESULT_LINE=$(grep -E '^RESULT:' "$WITNESS_OUT" | tail -1)
echo "[qualify] $RESULT_LINE"

FAILED=$(grep -E '^  FAIL ' "$WITNESS_OUT" | sed 's/^  FAIL  //; s/ (.*//' | tr '\n' ' ')
echo "[qualify] failed witnesses : ${FAILED:-none}"

# ---------------------------------------------------------------- 5. reconcile
# Independently reconcile from the machine-readable ledger, not from the human
# summary line. Each ledger record is one executed witness.
LEDGER="$EXPORT_DIR/tests/repo-integrity/witness-ledger.tsv"
if [ -f "$LEDGER" ]; then
    actual_pass=$(awk -F'\t' '$2 == "pass"' "$LEDGER" | wc -l | tr -d ' ')
    actual_fail=$(awk -F'\t' '$2 == "fail"' "$LEDGER" | wc -l | tr -d ' ')
    actual_skip=$(awk -F'\t' '$2 == "skip"' "$LEDGER" | wc -l | tr -d ' ')
    actual_total=$(wc -l < "$LEDGER" | tr -d ' ')
else
    actual_pass=0; actual_fail=0; actual_skip=0; actual_total=0
fi
reported_pass=$(printf '%s' "$RESULT_LINE" | sed -n 's/^RESULT: \([0-9]*\) passed.*/\1/p')
reported_fail=$(printf '%s' "$RESULT_LINE" | sed -n 's/.* \([0-9]*\) failed.*/\1/p')
echo "[qualify] ledger           : $actual_pass pass / $actual_fail fail / $actual_skip skip / $actual_total executed"
echo "[qualify] harness reported : ${reported_pass:-?} pass / ${reported_fail:-?} fail"
if [ "$actual_pass" != "${reported_pass:-}" ] || [ "$actual_fail" != "${reported_fail:-}" ]; then
    echo "[qualify] RECONCILIATION MISMATCH: the ledger does not match the harness summary" >&2
    rc=1
fi
# Every registered witness must have an outcome. A skip is an outcome; silence
# is not. And a skip is never counted as a pass.
# The registered population is DERIVED from the harness that is about to run, not
# hand-written. A constant had drifted from the population (52 claimed, 50
# defined), which is how a reconciliation defect could hide inside a run that had
# already been corrupted by another defect (R2-F4).
REGISTERED=$(awk '/^for w in /{f=1} f{for(i=1;i<=NF;i++) if($i ~ /^w_/) c++} f&&/^done/{f=0} END{print c+0}' "$HARNESS")
echo "[qualify] registered       : $REGISTERED (derived from $HARNESS)"
if [ "$actual_total" -lt "$REGISTERED" ]; then
    echo "[qualify] RECONCILIATION DEFECT: only $actual_total witnesses executed; $REGISTERED are registered" >&2
    rc=1
fi
if [ "$actual_fail" -gt 0 ]; then
    echo "[qualify] RECONCILIATION DEFECT: skips and passes must not conceal a failure" >&2
    rc=1
fi

if [ -n "$EVIDENCE" ]; then
    # Preserve the witness output next to the record and hash the PRESERVED file.
    # The output used to live only in EXPORT_DIR, which the trap deletes, so the
    # published hash could never be recomputed by a reader (D-1).
    WITNESS_KEEP="${EVIDENCE%.txt}-witness-output.txt"
    cp "$WITNESS_OUT" "$WITNESS_KEEP" 2>/dev/null || WITNESS_KEEP=""
    {
        echo "ANDIRIT-REPOSITORY-INTEGRITY-ENFORCEMENT-01 committed-artifact qualification"
        echo "candidate-commit: $CANDIDATE_FULL"
        echo "candidate-tree:   $CANDIDATE_TREE"
        echo "exported-tree:    $exported_tree"
        echo "identity-match:   $identity_ok"
        echo "platform:         $(uname -s) / bash ${BASH_VERSION%%(*}"
        echo "harness:          $HARNESS"
        echo "witness-exit:     $rc"
        echo "result:           $RESULT_LINE"
        echo "recounted:        $actual_pass pass / $actual_fail fail"
        echo "failed:           ${FAILED:-none}"
        echo "witness-output-path: ${WITNESS_KEEP:-<not preserved>}"
        echo "witness-output-sha256: $(sha256sum "${WITNESS_KEEP:-$WITNESS_OUT}" | cut -d' ' -f1)"
    } > "$EVIDENCE"
    echo "[qualify] evidence written: $EVIDENCE"
    [ -n "$WITNESS_KEEP" ] && echo "[qualify] witness output preserved: $WITNESS_KEEP ($(sha256sum "$WITNESS_KEEP" | cut -d' ' -f1))"
fi

echo "[qualify] OUTCOME: $([ "$rc" = 0 ] && echo QUALIFIED || echo NOT-QUALIFIED)"
exit "$rc"