#!/usr/bin/env bash
# admit-commit.sh - commit admission control (commission Phase E4).
#
# Two directions:
#
#   admit-commit.sh admit --manifest <file>
#       Validates the PROPOSED tree (the index) before `git commit` runs, and
#       records a local receipt of what was admitted.
#
#   admit-commit.sh reconcile --manifest <file> --commit <rev>
#       INDEPENDENT POST-COMMIT reconciliation: reads the actual commit's
#       name-status, re-derives admission from the manifest, and compares. A
#       successful `git commit` exit code is never accepted as evidence of
#       correct contents.
#
# Exit codes: 0 admitted/reconciled, 1 rejected, 2 control error.
# The 'admit' direction never modifies the index; the receipt is written under
# the repository's .git directory (local, never tracked, never pushed).

set -uo pipefail

SCRIPT_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]:-$0}")" && pwd)
# shellcheck source=git-integrity-lib.sh
. "$SCRIPT_DIR/git-integrity-lib.sh"

MODE=""
MANIFEST=""
COMMIT=""

[ $# -ge 1 ] || gi_fatal "usage: admit-commit.sh {admit|reconcile} --manifest <file> [--commit <rev>]"
MODE="$1"; shift

while [ $# -gt 0 ]; do
    case "$1" in
        --manifest) [ $# -ge 2 ] || gi_fatal "--manifest requires a value"; MANIFEST="$2"; shift 2 ;;
        --commit)   [ $# -ge 2 ] || gi_fatal "--commit requires a value"; COMMIT="$2"; shift 2 ;;
        *) gi_fatal "unknown argument: $1" ;;
    esac
done

[ -n "$MANIFEST" ] || gi_fatal "no admission manifest supplied"
ROOT=$(gi_repo_root)
RECEIPT="$ROOT/.git/integrity-admission.receipt"

case "$MODE" in
    admit)
        gi_load_manifest "$MANIFEST"
        GI_WHITESPACE_ONLY_NAMES=$(git diff --cached --ignore-all-space --name-only -z 2>/dev/null | tr '\0' '\n')
        GI_BYTES=0
        gi_consume_name_status < <(gi_staged_name_status)
        gi_check_limits

        if [ "$GI_REJECTED" -ne 0 ]; then
            printf '[commit admission] PROPOSED TREE REJECTED - do not commit\n'
            exit 1
        fi

        {
            printf 'commission=%s\n' "$GI_COMMISSION"
            printf 'baseline=%s\n' "$GI_BASELINE"
            printf 'admitted-entries=%s\n' "$GI_ENTRY_COUNT"
            printf 'admitted-at=%s\n' "$(date -u +%Y-%m-%dT%H:%M:%SZ)"
        } > "$RECEIPT"
        printf '[commit admission] PROPOSED TREE ADMITTED (%s entries); receipt recorded\n' "$GI_ENTRY_COUNT"
        exit 0
        ;;

    reconcile)
        gi_load_manifest "$MANIFEST"
        [ -n "$COMMIT" ] || gi_fatal "reconcile requires --commit <rev>"
        git rev-parse --verify -q "$COMMIT^{commit}" >/dev/null 2>&1 || gi_fatal "not a commit: $COMMIT"

        GI_WHITESPACE_ONLY_NAMES=""
        GI_BYTES=0
        gi_consume_name_status < <(gi_committed_name_status "$COMMIT")

        if [ "$GI_REJECTED" -ne 0 ]; then
            printf '[commit reconciliation] ACTUAL COMMIT REJECTED - it contains unadmitted changes\n'
            exit 1
        fi

        # Independent post-commit reconciliation against the recorded receipt.
        if [ -f "$RECEIPT" ]; then
            ADMITTED=$(sed -n 's/^admitted-entries=//p' "$RECEIPT")
            printf '[commit reconciliation] manifest admitted %s entries; commit %s contains %s entries\n' \
                "$ADMITTED" "${COMMIT:0:8}" "$GI_ENTRY_COUNT"
            if [ -n "$ADMITTED" ] && [ "$ADMITTED" != "$GI_ENTRY_COUNT" ]; then
                printf '[commit reconciliation] ENTRY COUNT MISMATCH against receipt\n'
                exit 1
            fi
        else
            gi_warn "no admission receipt found; reconciliation is against the manifest only"
        fi

        # The committed tree must not contain protected owner assets that are not
        # already tracked at the admitted baseline.
        PROTECTED_IN_TREE=$(gi_protected_in_tree "$COMMIT")
        if [ -n "$PROTECTED_IN_TREE" ]; then
            n=$(printf '%s\n' "$PROTECTED_IN_TREE" | wc -l | tr -d ' ')
            printf '[commit reconciliation] REJECTED - the committed tree contains %s protected owner path(s) not tracked at the baseline, e.g.:\n' "$n"
            printf '%s\n' "$PROTECTED_IN_TREE" | head -n 5 | while IFS= read -r p; do printf '    %s\n' "$p"; done
            exit 1
        fi

        printf '[commit reconciliation] RECONCILED - commit %s contains only admitted changes\n' "${COMMIT:0:8}"
        exit 0
        ;;

    *) gi_fatal "unknown mode: $MODE (expected 'admit' or 'reconcile')" ;;
esac