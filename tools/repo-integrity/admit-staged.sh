#!/usr/bin/env bash
# admit-staged.sh - staged-file admission control (commission Phase E3).
#
# Validates the proposed *index* (the tree that `git commit` would create)
# against an admission manifest, before anything is committed.
#
#   admit-staged.sh --manifest <file>
#   admit-staged.sh --default-policy
#   admit-staged.sh --json --manifest <file>
#
# Detects: unexpected files, unauthorized paths, pre-existing owner assets,
# unexpected deletions, abnormal populations, abnormal aggregate staged size,
# prohibited artifact categories, out-of-scope changes, and unexpected
# line-ending-only changes.
#
# Handles filenames containing spaces and non-ASCII characters (all intake is
# NUL-delimited). Fail closed on a missing or malformed manifest.
#
# READ-ONLY: never writes to the index, the working tree, or any ref.

set -uo pipefail

SCRIPT_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]:-$0}")" && pwd)
# shellcheck source=git-integrity-lib.sh
. "$SCRIPT_DIR/git-integrity-lib.sh"

MANIFEST=""
DEFAULT_POLICY=no
JSON=no

while [ $# -gt 0 ]; do
    case "$1" in
        --manifest)       [ $# -ge 2 ] || gi_fatal "--manifest requires a value"; MANIFEST="$2"; shift 2 ;;
        --default-policy) DEFAULT_POLICY=yes; shift ;;
        --json)           JSON=yes; shift ;;
        -h|--help)        sed -n '2,20p' "$0"; exit 0 ;;
        *) gi_fatal "unknown argument: $1" ;;
    esac
done

gi_repo_root >/dev/null

if [ "$DEFAULT_POLICY" = yes ] && [ -n "$MANIFEST" ]; then
    gi_fatal "--default-policy and --manifest are mutually exclusive"
fi
if [ "$DEFAULT_POLICY" = no ] && [ -z "$MANIFEST" ]; then
    gi_fatal "no admission information supplied: pass --manifest <file> or --default-policy"
fi

if [ "$DEFAULT_POLICY" = yes ]; then
    gi_load_default_policy
else
    gi_load_manifest "$MANIFEST"
fi

# Line-ending/BOM-only detection works on a set difference, so both lists are
# captured before classification.
GI_STAGED_ALL=$(git diff --cached --name-only -z 2>/dev/null | tr '\0' '\n')
GI_STAGED_NONWS=$(git diff --cached --ignore-all-space --name-only -z 2>/dev/null | tr '\0' '\n')
# The same list on disk, so the content scan can read it repeatedly without
# re-forking git for every file.
GI_STAGED_ALL_FILE=$(mktemp "${TMPDIR:-/tmp}/gi-staged-XXXXXX")
printf '%s\n' "$GI_STAGED_ALL" > "$GI_STAGED_ALL_FILE"
trap 'rm -f "$GI_STAGED_ALL_FILE"' EXIT

# Staged payload size, in ONE git process for the whole population.
# The previous per-path `git cat-file -s` loop spawned a process per staged file,
# which at incident scale (2,315 files) was the dominant cost of the control.
# `git cat-file --batch-check` answers every blob's size in a single process.
STAGED_BYTES=0
if git diff --cached --name-only -z 2>/dev/null | grep -q .; then
    STAGED_BYTES=$(git diff --cached --name-only -z 2>/dev/null |
        tr '\0' '\n' |
        while IFS= read -r p; do
            [ -n "$p" ] && printf ':%s\n' "$p"
        done |
        git cat-file --batch-check='%(objectsize)' 2>/dev/null |
        awk '{ s += $1 } END { printf "%d", s + 0 }')
fi

printf '[staged-file admission] commission=%s strict-scope=%s\n' "$GI_COMMISSION" "$GI_STRICT_SCOPE"

GI_BYTES=$STAGED_BYTES
gi_consume_name_status < <(gi_staged_name_status)

# Line-ending / BOM-only changes are a distinct class: detected and rejected
# unless the manifest explicitly allows them.
gi_check_whitespace_only

# Content sanitization: a report that is admissible BY PATH can still leak the
# workstation's private topology. Staged text files are scanned for absolute
# workstation paths, and any hit is reported with the file and the pattern class
# but never the matched content.
gi_check_staged_content

gi_check_limits
if [ -n "$GI_LIMIT_BYTES" ] && [ "$STAGED_BYTES" -gt "$GI_LIMIT_BYTES" ]; then
    gi_reject "staged payload of $STAGED_BYTES bytes exceeds the admitted maximum of $GI_LIMIT_BYTES"
fi

if [ "$JSON" = yes ]; then
    printf '{"control":"admit-staged","commission":"%s","entries":%s,"bytes":%s,"warnings":%s,"admitted":%s}\n' \
        "$GI_COMMISSION" "$GI_ENTRY_COUNT" "$STAGED_BYTES" "$GI_WARNINGS" \
        "$([ "$GI_REJECTED" -eq 0 ] && echo true || echo false)"
fi

if [ "$GI_REJECTED" -ne 0 ]; then
    printf '[staged-file admission] OUTCOME: REJECTED (%s entries, %s bytes)\n' "$GI_ENTRY_COUNT" "$STAGED_BYTES"
    exit 1
fi

if [ "$GI_ENTRY_COUNT" -eq 0 ]; then
    printf '[staged-file admission] OUTCOME: NOTHING TO ADMIT (index matches HEAD)\n'
else
    printf '[staged-file admission] OUTCOME: ADMITTED (%s entries, %s bytes)\n' "$GI_ENTRY_COUNT" "$STAGED_BYTES"
fi
exit 0