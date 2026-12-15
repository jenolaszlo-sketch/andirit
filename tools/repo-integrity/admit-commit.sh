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
COMMISSION_ID=""

[ $# -ge 1 ] || gi_fatal "usage: admit-commit.sh {admit|reconcile} --manifest <file> [--commission <id>] [--commit <rev>]"
MODE="$1"; shift

while [ $# -gt 0 ]; do
    case "$1" in
        --manifest)   [ $# -ge 2 ] || gi_fatal "--manifest requires a value"; MANIFEST="$2"; shift 2 ;;
        --commission) [ $# -ge 2 ] || gi_fatal "--commission requires a value"; COMMISSION_ID="$2"; shift 2 ;;
        --commit)     [ $# -ge 2 ] || gi_fatal "--commit requires a value"; COMMIT="$2"; shift 2 ;;
        *) gi_fatal "unknown argument: $1" ;;
    esac
done

[ -n "$MANIFEST" ] || gi_fatal "no admission manifest supplied"
ROOT=$(gi_repo_root)
RECEIPT="$ROOT/.git/integrity-admission.receipt"

# ---------------------------------------------------------------- ownership gate
# A commission operating under a declared admission manifest is a MUTATING
# commission and must hold exclusive repository mutation ownership before its
# commits are admitted. Without a manifest the caller is ordinary owner or
# maintenance work, which needs no claim. This is the technically enforced part
# of the ownership contract; the pre-commit hook's default-policy path and
# direct git use remain cooperative.
gi_check_ownership() {
    local verdict holder
    [ -f "$SCRIPT_DIR/claim-ownership.sh" ] || gi_fatal "ownership control missing: $SCRIPT_DIR/claim-ownership.sh"
    [ -n "$MANIFEST" ] || gi_fatal "ownership gate requires --manifest (there is no config fallback)"
    # The manifest path and the commission it names are passed as ARGUMENTS.
    # Reading them from `git config integrity.manifest` made the gate bypassable
    # by leaving one config value unset while still passing --manifest.
    verdict=$(bash "$SCRIPT_DIR/claim-ownership.sh" requires --manifest "$MANIFEST" --commission "$GI_COMMISSION" 2>/dev/null) ||
        gi_fatal "ownership control failed to run"
    case "$verdict" in
        not-required|required-and-free|required-and-stale|held-by-self) return 0 ;;
        held-by:*)
            holder=${verdict#held-by:}
            gi_reject "mutation ownership is held by $holder; a mutating commission may not commit concurrently"
            return 1 ;;
        *) gi_fatal "unexpected ownership verdict: $verdict" ;;
    esac
}

case "$MODE" in
    admit)
        gi_load_manifest "$MANIFEST"
        gi_check_ownership || exit 1
        # The commission path must apply the SAME checks as the default path.
        # An earlier version ran only the scope classification here, so a
        # staged file could be admitted by scope while carrying an absolute
        # workstation path in its CONTENT, or a line-ending-only change - the
        # default policy caught both, the commission path caught neither.
        GI_STAGED_ALL=$(git diff --cached --name-only -z 2>/dev/null | tr '\0' '\n')
        GI_STAGED_NONWS=$(git diff --cached --ignore-all-space --name-only -z 2>/dev/null | tr '\0' '\n')
        GI_STAGED_ALL_FILE=$(mktemp "${TMPDIR:-/tmp}/gi-staged-XXXXXX")
        printf '%s\n' "$GI_STAGED_ALL" > "$GI_STAGED_ALL_FILE"
        trap 'rm -f "$GI_STAGED_ALL_FILE"' EXIT
        # Initialise BEFORE the checks so their rejections are counted, then capture
        # that verdict and restore it after classification, which resets the flag.
        GI_REJECTED=0
        gi_check_whitespace_only
        gi_check_staged_content
        PRESANITIZE_REJECTED=$GI_REJECTED
        GI_BYTES=0
        gi_consume_name_status < <(gi_staged_name_status)
        gi_check_limits
        [ "$PRESANITIZE_REJECTED" -ne 0 ] && GI_REJECTED=1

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