#!/usr/bin/env bash
# admit-publication.sh - outgoing-range publication admission (Phase E5).
#
#   admit-publication.sh check --manifest <file> [--head REV] [--max-commits N]
#   admit-publication.sh check --default-policy [--head REV]
#   admit-publication.sh verify-remote --remote origin --branch main --expect <sha>
#
# 'check' validates the ENTIRE outgoing commit range - every commit not already
# reachable from a remote-tracking ref - not the working tree and not only the
# final commit. A commit earlier in the range that added unauthorized content is
# rejected even when a later commit removed it. That is exactly the scenario a
# single-commit or tree-level check misses, and exactly the shape of the
# 2026-12-14 incident.
#
# 'verify-remote' is the post-publication reference verification: it re-queries
# the remote and asserts the published ref equals the expected local commit.
#
# Exit codes: 0 admitted/verified, 1 rejected, 2 control error. Read-only.

set -uo pipefail

SCRIPT_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]:-$0}")" && pwd)
# shellcheck source=git-integrity-lib.sh
. "$SCRIPT_DIR/git-integrity-lib.sh"

MODE=""
MANIFEST=""
DEFAULT_POLICY=no
HEAD_REV="HEAD"
EXPECT=""
REMOTE="origin"
BRANCH="main"
MAX_COMMITS=50

[ $# -ge 1 ] || gi_fatal "usage: admit-publication.sh {check|verify-remote} [options]"
MODE="$1"; shift

while [ $# -gt 0 ]; do
    case "$1" in
        --manifest)       [ $# -ge 2 ] || gi_fatal "--manifest requires a value"; MANIFEST="$2"; shift 2 ;;
        --default-policy) DEFAULT_POLICY=yes; shift ;;
        --head)           [ $# -ge 2 ] || gi_fatal "--head requires a value"; HEAD_REV="$2"; shift 2 ;;
        --expect)         [ $# -ge 2 ] || gi_fatal "--expect requires a value"; EXPECT="$2"; shift 2 ;;
        --remote)         [ $# -ge 2 ] || gi_fatal "--remote requires a value"; REMOTE="$2"; shift 2 ;;
        --branch)         [ $# -ge 2 ] || gi_fatal "--branch requires a value"; BRANCH="$2"; shift 2 ;;
        --max-commits)    [ $# -ge 2 ] || gi_fatal "--max-commits requires a value"; MAX_COMMITS="$2"; shift 2 ;;
        *) gi_fatal "unknown argument: $1" ;;
    esac
done

gi_repo_root >/dev/null

case "$MODE" in
    check)
        if [ "$DEFAULT_POLICY" = yes ]; then
            [ -z "$MANIFEST" ] || gi_fatal "--default-policy and --manifest are mutually exclusive"
            gi_load_default_policy
        else
            [ -n "$MANIFEST" ] || gi_fatal "no admission information supplied: pass --manifest <file> or --default-policy"
            gi_load_manifest "$MANIFEST"
        fi

        git rev-parse --verify -q "$HEAD_REV^{commit}" >/dev/null 2>&1 || gi_fatal "not a commit: $HEAD_REV"

        # Outgoing = every commit reachable from HEAD that no remote-tracking
        # ref reaches. This is independent of which branch is being pushed and
        # does not require the branch to exist on the remote yet.
        #
        # Argument order is load-bearing: in `rev-list --not --remotes HEAD`
        # the --not applies to HEAD as well, so the range is empty and the
        # control would report "nothing outgoing" for a defective push. HEAD
        # must precede --not. Witness RI-14 exists to keep this true.
        COMMITS=$(git rev-list --reverse "$HEAD_REV" --not --remotes 2>/dev/null)

        # The tree-level check runs UNCONDITIONALLY, including when the outgoing
        # range is empty. That empty case is the normal hosted-CI state: after
        # actions/checkout, origin/<branch> == HEAD, so the range is always
        # empty, and skipping the tree check there made the hosted control
        # inert - it reported "nothing outgoing" and exited 0 while the
        # published tree still carried protected owner paths. Witness RI-25
        # exists to keep this from regressing.
        PUBLISHED_PROTECTED=$(gi_protected_in_tree "$HEAD_REV")
        if [ -n "$PUBLISHED_PROTECTED" ]; then
            n=$(printf '%s\n' "$PUBLISHED_PROTECTED" | wc -l | tr -d ' ')
            printf '[publication admission] REJECTED - the tree to be published contains %s protected owner path(s), e.g.:\n' "$n"
            printf '%s\n' "$PUBLISHED_PROTECTED" | head -n 5 | while IFS= read -r p; do printf '    %s\n' "$p"; done
            exit 1
        fi

        if [ -z "$COMMITS" ]; then
            printf '[publication admission] OUTCOME: NOTHING OUTGOING (HEAD is already on every remote; tree-level protected-path check passed)\n'
            exit 0
        fi

        COUNT=$(printf '%s\n' "$COMMITS" | wc -l | tr -d ' ')
        if [ "$COUNT" -gt "$MAX_COMMITS" ]; then
            gi_fatal "outgoing range of $COUNT commits exceeds --max-commits $MAX_COMMITS; raise the bound deliberately"
        fi
        printf '[publication admission] commission=%s strict-scope=%s outgoing-commits=%s\n' \
            "$GI_COMMISSION" "$GI_STRICT_SCOPE" "$COUNT"

        # Rejections accumulate across the WHOLE range. gi_consume_name_status resets
        # its own per-call flag, so per-commit verdicts would otherwise be
        # discarded and only the final commit's rejection would survive - which
        # is exactly how an add-then-remove pair slipped through. Witness RI-24
        # exists to keep this true.
        GI_RANGE_REJECTED=0
        GI_ENTRY_COUNT=0
        GI_WHITESPACE_ONLY_NAMES=""
        GI_BYTES=0
        while IFS= read -r c; do
            [ -n "$c" ] || continue
            if ! git rev-parse --verify -q "$c^" >/dev/null 2>&1; then
                gi_warn "outgoing commit $c has no parent (root commit)"
            fi
            printf '  -- commit %s --\n' "${c:0:10}"
            gi_consume_name_status < <(git show --name-status -z --format= "$c" 2>/dev/null)
            if [ "$GI_REJECTED" -ne 0 ]; then
                GI_RANGE_REJECTED=1
                printf '  (commit %s contains unadmitted content; the range is rejected)\n' "${c:0:10}"
            fi
        done <<< "$COMMITS"

        if [ "$GI_RANGE_REJECTED" -ne 0 ]; then
            printf '[publication admission] OUTCOME: REJECTED (%s commits examined, at least one contains unadmitted content)\n' "$COUNT"
            exit 1
        fi
        printf '[publication admission] OUTCOME: ADMITTED (%s commits examined)\n' "$COUNT"
        exit 0
        ;;

    verify-remote)
        [ -n "$EXPECT" ] || gi_fatal "verify-remote requires --expect <sha>"
        ACTUAL=$(git ls-remote "$REMOTE" "refs/heads/$BRANCH" 2>/dev/null | awk '{print $1}')
        [ -n "$ACTUAL" ] || gi_fatal "could not read refs/heads/$BRANCH from $REMOTE"
        printf '[publication admission] %s refs/heads/%s = %s (expected %s)\n' "$REMOTE" "$BRANCH" "$ACTUAL" "$EXPECT"
        if [ "$ACTUAL" != "$EXPECT" ]; then
            printf '[publication admission] OUTCOME: REJECTED - published ref does not match the expected commit\n'
            exit 1
        fi
        printf '[publication admission] OUTCOME: VERIFIED - published ref matches the expected commit\n'
        exit 0
        ;;

    *) gi_fatal "unknown mode: $MODE (expected 'check' or 'verify-remote')" ;;
esac