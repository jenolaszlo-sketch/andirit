#!/usr/bin/env bash
# claim-ownership.sh - exclusive repository mutation ownership.
#
# Contract (ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01, Phase D):
#   * only ONE cooperating mutating commission may own the canonical checkout;
#   * read-only commissions may coexist;
#   * acquisition is ATOMIC, not "the file exists";
#   * ownership identity, timestamp, platform and process are recorded;
#   * release is explicit and refuses to release another commission;
#   * recovery requires an explicit authorization token and is audited;
#   * a stale takeover is never silent.
#
# LAYOUT - and why:
#   <common>/repo-ownership/claim        created by an ATOMIC exclusive create,
#                                       then written ONCE and never rewritten
#   <common>/repo-ownership/heartbeat    written only by the verified owner
#   <common>/repo-ownership/audit.log    append-only audit trail
#
# The decision file is immutable after creation. An earlier design rewrote a
# single claim file in place, and under a 10-way race on Linux, contenders read
# it mid-rewrite: `owner` and `heartbeat` empty while `platform` was set, which
# made a fresh one-second-old claim look 56 years stale and let several racers
# "take over". Separating the immutable claim from the owner-written heartbeat
# removes that failure mode rather than patching around it: a reader sees either
# no claim or a complete one.
#
# The state lives in the repository's COMMON git directory, so the same physical
# file is seen by Windows (<repo>\.git) and WSL2
# (<repo>/.git). There is deliberately no separate Windows and
# Linux namespace: two shells on the same physical checkout contend for the same
# file, which is the whole point.
#
# THIS IS COOPERATIVE GOVERNANCE, NOT AN OPERATING-SYSTEM SECURITY BOUNDARY.
# Any process can delete the file. It prevents honest mistakes and concurrent
# commissions; it does not stop a privileged or malicious process.
#
# Exit codes: 0 ok, 1 refused/conflict, 2 control error.

set -uo pipefail

SCRIPT_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]:-$0}")" && pwd)
# shellcheck source=git-integrity-lib.sh
. "$SCRIPT_DIR/git-integrity-lib.sh"

MODE=""
COMMISSION=""
NONCE=""
FORCE_REASON=""
AUTH_TOKEN=""
TTL_SECONDS=1800
REPO_OVERRIDE=""
REQ_MANIFEST=""
REQ_COMMISSION=""

usage() {
    sed -n '2,26p' "$0"
    exit 2
}

[ $# -ge 1 ] || usage
MODE="$1"; shift
while [ $# -gt 0 ]; do
    case "$1" in
        --commission)   [ $# -ge 2 ] || gi_fatal "--commission requires a value"; COMMISSION="$2"; REQ_COMMISSION="$2"; shift 2 ;;
        --nonce)        [ $# -ge 2 ] || gi_fatal "--nonce requires a value"; NONCE="$2"; shift 2 ;;
        --force)        [ $# -ge 2 ] || gi_fatal "--force requires a reason"; FORCE_REASON="$2"; shift 2 ;;
        --auth)         [ $# -ge 2 ] || gi_fatal "--auth requires a token"; AUTH_TOKEN="$2"; shift 2 ;;
        --ttl)          [ $# -ge 2 ] || gi_fatal "--ttl requires seconds"; TTL_SECONDS="$2"; shift 2 ;;
        --repo)         [ $# -ge 2 ] || gi_fatal "--repo requires a path"; REPO_OVERRIDE="$2"; shift 2 ;;
        --manifest)     [ $# -ge 2 ] || gi_fatal "--manifest requires a value"; REQ_MANIFEST="$2"; shift 2 ;;
        --commission)   [ $# -ge 2 ] || gi_fatal "--commission requires a value"; REQ_COMMISSION="$2"; shift 2 ;;
        *) gi_fatal "unknown argument: $1" ;;
    esac
done

# TTL must be a positive integer. An unvalidated value is written verbatim into
# the claim, and a later integer test on '30m' errors, which made a live claim
# look stale and let a rival seize it - exclusivity failed open.
case "$TTL_SECONDS" in
    ''|*[!0-9]*|0) gi_fatal "--ttl must be a positive integer number of seconds, got: $TTL_SECONDS" ;;
esac

# ---------------------------------------------------------------- identity
detect_platform() {
    if [ -n "${WSL_DISTRO_NAME:-}" ] || [ -n "${WSL_INTEROP:-}" ]; then
        printf 'wsl'
    else
        case "$(uname -s 2>/dev/null)" in
            *CYGWIN*|*MSYS*|*MINGW*) printf 'windows' ;;
            Linux) printf 'wsl' ;;
            *) printf 'unknown' ;;
        esac
    fi
}

now_epoch() { date -u +%s; }

common_dir() {
    local d
    # --repo wins. Otherwise the repository the CALLER is standing in. There is
    # deliberately no fallback to the repository this tool belongs to: a
    # governance control that silently operated on the wrong repository would be
    # worse than one that refuses, and during qualification a cross-shell call
    # from outside the checkout claimed ownership in the real repository while a
    # synthetic fixture was under test.
    if [ -n "$REPO_OVERRIDE" ]; then
        [ -d "$REPO_OVERRIDE" ] || gi_fatal "--repo directory not found: $REPO_OVERRIDE"
        d=$(git -C "$REPO_OVERRIDE" rev-parse --path-format=absolute --git-common-dir 2>/dev/null) ||
            d="$REPO_OVERRIDE/.git"
    else
        d=$(git rev-parse --path-format=absolute --git-common-dir 2>/dev/null) ||
            gi_fatal "not inside a git repository; pass --repo <path>"
    fi
    [ -d "$d" ] || gi_fatal "common git directory not found: $d"
    printf '%s' "$d"
}

COMMON=$(common_dir)
OWNERSHIP_DIR="$COMMON/repo-ownership"
CLAIM_FILE="$OWNERSHIP_DIR/claim"
HEARTBEAT_FILE="$OWNERSHIP_DIR/heartbeat"
AUDIT_LOG="$OWNERSHIP_DIR/audit.log"

ensure_dir() { [ -d "$OWNERSHIP_DIR" ] || mkdir -p "$OWNERSHIP_DIR" 2>/dev/null || gi_fatal "cannot create $OWNERSHIP_DIR"; }
audit() { printf '%s %s %s %s\n' "$(date -u +%Y-%m-%dT%H:%M:%SZ)" "$PLATFORM" "$$" "$*" >> "$AUDIT_LOG" 2>/dev/null || true; }

# Field readers. The claim is read ONCE into a snapshot and parsed from memory:
# reading the file separately for each field let a contender observe a mixture
# of two states (nonce present, owner absent) and conclude that a malformed,
# mid-installation claim was well formed - which is how two of ten racers both
# "acquired" under load on Linux.
CLAIM_SNAPSHOT=""
read_claim_snapshot() {
    CLAIM_SNAPSHOT=""
    [ -f "$CLAIM_FILE" ] || return 1
    CLAIM_SNAPSHOT=$(cat "$CLAIM_FILE" 2>/dev/null) || return 1
    [ -n "$CLAIM_SNAPSHOT" ] || return 1
    return 0
}
snapshot_field() {
    [ -n "$CLAIM_SNAPSHOT" ] || return 0
    printf '%s\n' "$CLAIM_SNAPSHOT" | sed -n "s/.*\"$1\"[[:space:]]*:[[:space:]]*\"\{0,1\}\([^\",}]*\)\"\{0,1\}.*/\1/p" | head -1
}
read_field() { snapshot_field "$1"; }
read_epoch() {
    [ -n "$CLAIM_SNAPSHOT" ] || return 0
    printf '%s\n' "$CLAIM_SNAPSHOT" | sed -n 's/.*"heartbeat"[[:space:]]*:[[:space:]]*\([0-9]*\).*/\1/p' | head -1
}
heartbeat_epoch() { sed -n 's/^\([0-9]*\)$/\1/p' "$HEARTBEAT_FILE" 2>/dev/null | head -1; }

write_heartbeat() {
    local tmp="$HEARTBEAT_FILE.$$.tmp"
    printf '%s\n' "$(now_epoch)" > "$tmp" 2>/dev/null || return 1
    mv -f "$tmp" "$HEARTBEAT_FILE" 2>/dev/null || return 1
}

platform_alive() {
    local pid="$1" claimed_platform="$2"
    [ "$claimed_platform" = "$PLATFORM" ] || return 1
    kill -0 "$pid" 2>/dev/null
}

age_of() {
    # Single value, always. An unreadable heartbeat yields a large age so the
    # caller refuses rather than guessing, but the value is never ambiguous.
    local hb="$1" now
    now=$(now_epoch)
    case "$hb" in
        ''|*[!0-9]*) printf '%s' "$((now + 86400))" ;;
        *) printf '%s' "$((now - hb))" ;;
    esac
}

claim_is_wellformed() {
    [ -n "$(read_field owner)" ] || return 1
    [ -n "$(read_field nonce)" ] || return 1
    local hb
    hb=$(read_epoch)
    case "$hb" in
        ''|*[!0-9]*) return 1 ;;
    esac
    return 0
}

current_heartbeat() {
    # the claim's own heartbeat file, else the immutable claim's timestamp
    local hb
    hb=$(heartbeat_epoch)
    [ -n "$hb" ] || hb=$(read_epoch)
    printf '%s' "$hb"
}

PLATFORM=$(detect_platform)

# ---------------------------------------------------------------- commands
case "$MODE" in
    status)
        if [ -f "$CLAIM_FILE" ]; then
            read_claim_snapshot || true
            local_claim_ttl=$(read_field ttl)
            [ -n "$local_claim_ttl" ] || local_claim_ttl="$TTL_SECONDS"
            printf '[ownership] CLAIMED by %s (platform=%s pid=%s nonce=%s)\n' \
                "$(read_field owner)" "$(read_field platform)" "$(read_field pid)" "$(read_field nonce)"
            local_age=$(age_of "$(current_heartbeat)")
            printf '[ownership] heartbeat age %ss, ttl %ss -> %s\n' "$local_age" "$local_claim_ttl" \
                "$([ "$local_age" -gt "$local_claim_ttl" ] && echo STALE || echo LIVE)"
            exit 0
        fi
        printf '[ownership] FREE (no mutation claim)\n'
        exit 0
        ;;

    claim)
        [ -n "$COMMISSION" ] || gi_fatal "claim requires --commission <id>"
        ensure_dir

        if [ -f "$CLAIM_FILE" ]; then
            read_claim_snapshot || { printf '[ownership] REFUSED - the claim could not be read (unreadable or empty)\n'; audit "claim-REFUSED-unreadable commission=$COMMISSION"; exit 1; }
            holder=$(read_field owner)
            claim_ttl=$(read_field ttl)
            [ -n "$claim_ttl" ] || claim_ttl="$TTL_SECONDS"
            age=$(age_of "$(current_heartbeat)")

            # already ours and live: refresh and report
            if [ "$holder" = "$COMMISSION" ] && [ "$age" -le "$claim_ttl" ]; then
                write_heartbeat || gi_fatal "cannot refresh the heartbeat"
                audit "claim-refresh commission=$COMMISSION"
                printf '[ownership] ALREADY OWNED by %s (refreshed)\n' "$COMMISSION"
                exit 0
            fi

            # A malformed or in-progress claim is NEVER taken over. Fail closed.
            if ! claim_is_wellformed; then
                printf '[ownership] REFUSED - the existing claim is not well formed (an acquisition may be in progress)\n'
                audit "claim-REFUSED-malformed commission=$COMMISSION"
                exit 1
            fi

            alive=no
            platform_alive "$(read_field pid)" "$(read_field platform)" && alive=yes

            # The heartbeat TTL is the decisive signal: fresh means live owner.
            if [ "$age" -le "$claim_ttl" ]; then
                audit "claim-REFUSED commission=$COMMISSION holder=$holder age=${age}s claim-ttl=$claim_ttl holder-process-alive=$alive"
                printf '[ownership] REFUSED - %s already holds mutation ownership (heartbeat age %ss, ttl %ss)\n' "$holder" "$age" "$claim_ttl"
                exit 1
            fi

            # STALE by the claim's own TTL. Never silent, corroborated where possible.
            audit "claim-STALE-TAKEOVER commission=$COMMISSION previous=$holder age=${age}s claim-ttl=$claim_ttl holder-process-alive=$alive previous-platform=$(read_field platform)"
            printf '[ownership] previous claim by %s is STALE (heartbeat age %ss, ttl %ss, holder process alive=%s)\n' "$holder" "$age" "$claim_ttl" "$alive"
            rm -f "$CLAIM_FILE" "$HEARTBEAT_FILE" 2>/dev/null || true
        fi

        # ATOMIC ACQUISITION. noclobber opens with O_CREAT|O_EXCL, so the kernel
        # lets exactly one contender create this path. Winning the race, then
        # installing and verifying our own nonce, is the acquisition - not the
        # mere existence of a file.
        set -o noclobber
        : > "$CLAIM_FILE" 2>/dev/null
        rc=$?
        set +o noclobber
        if [ "$rc" -ne 0 ]; then
            printf '[ownership] REFUSED - another acquisition won the race\n'
            audit "claim-REFUSED-race commission=$COMMISSION"
            exit 1
        fi

        [ -n "$NONCE" ] || NONCE="$(date -u +%s%N | tail -c 12)$RANDOM"
        NOW=$(now_epoch)
        tmp="$CLAIM_FILE.$$.tmp"
        {
            printf '{\n'
            printf '  "owner": "%s",\n' "$COMMISSION"
            printf '  "platform": "%s",\n' "$PLATFORM"
            printf '  "pid": %s,\n' "$$"
            printf '  "acquired": %s,\n' "$NOW"
            printf '  "heartbeat": %s,\n' "$NOW"
            printf '  "ttl": %s,\n' "$TTL_SECONDS"
            printf '  "nonce": "%s"\n' "$NONCE"
            printf '}\n'
        } > "$tmp" 2>/dev/null || { rm -f "$CLAIM_FILE"; gi_fatal "cannot write $tmp"; }
        mv -f "$tmp" "$CLAIM_FILE" 2>/dev/null || { rm -f "$CLAIM_FILE"; gi_fatal "cannot install the claim"; }
        write_heartbeat || gi_fatal "cannot write the heartbeat"

        # Re-read after installing: the snapshot loaded earlier predates our write.
        read_claim_snapshot || true
        if [ "$(read_field nonce)" != "$NONCE" ]; then
            rm -f "$CLAIM_FILE" "$HEARTBEAT_FILE" 2>/dev/null || true
            printf '[ownership] REFUSED - the installed claim is not ours\n'
            audit "claim-REFUSED-verification commission=$COMMISSION"
            exit 1
        fi
        audit "claim-ACQUIRED commission=$COMMISSION nonce=$NONCE"
        printf '[ownership] ACQUIRED by %s (nonce=%s, platform=%s, ttl=%ss)\n' "$COMMISSION" "$NONCE" "$PLATFORM" "$TTL_SECONDS"
        exit 0
        ;;

    heartbeat)
        [ -n "$COMMISSION" ] || gi_fatal "heartbeat requires --commission <id>"
        [ -f "$CLAIM_FILE" ] || gi_fatal "no claim to refresh"
        read_claim_snapshot || gi_fatal "the claim could not be read"
        [ "$(read_field owner)" = "$COMMISSION" ] || gi_fatal "refusing to refresh another commission's claim"
        write_heartbeat || gi_fatal "cannot refresh the heartbeat"
        audit "heartbeat commission=$COMMISSION"
        printf '[ownership] refreshed for %s\n' "$COMMISSION"
        exit 0
        ;;

    release)
        [ -n "$COMMISSION" ] || gi_fatal "release requires --commission <id>"
        if [ ! -f "$CLAIM_FILE" ]; then
            printf '[ownership] nothing to release\n'
            exit 0
        fi
        read_claim_snapshot || gi_fatal "the claim could not be read"
        holder=$(read_field owner)
        [ "$holder" = "$COMMISSION" ] || gi_fatal "refusing to release $holder's claim on behalf of $COMMISSION"
        rm -f "$CLAIM_FILE" "$HEARTBEAT_FILE" 2>/dev/null || gi_fatal "cannot remove the claim"
        audit "release commission=$COMMISSION"
        printf '[ownership] RELEASED by %s\n' "$COMMISSION"
        exit 0
        ;;

    recover)
        [ -n "$COMMISSION" ] || gi_fatal "recover requires --commission <id>"
        [ -n "$AUTH_TOKEN" ] || gi_fatal "recover requires --auth <owner-authorization-token>"
        [ -n "$FORCE_REASON" ] || gi_fatal "recover requires --force <reason> (owner-authorized, never casual)"
        [ -f "$CLAIM_FILE" ] || { printf '[ownership] nothing to recover\n'; exit 0; }
        # An unreadable or empty claim file is exactly the case recovery exists
        # for; fatalling here left the repository wedged with `claim` refusing
        # and `recover` unable to proceed.
        if ! read_claim_snapshot; then
            holder="<unreadable>"
        else
            holder=$(read_field owner)
        fi
        hb=$(current_heartbeat); age=$(age_of "$hb")
        # Owner-authorized recovery is the ONLY path that removes a LIVE claim
        # held by another commission. It is auditable and never silent.
        audit "recover-AUTHORIZED commission=$COMMISSION previous=$holder age=${age}s reason=$FORCE_REASON token=${AUTH_TOKEN:0:6}..."
        rm -f "$CLAIM_FILE" "$HEARTBEAT_FILE" 2>/dev/null || gi_fatal "cannot remove the claim"
        [ -n "$NONCE" ] || NONCE="$(date -u +%s%N | tail -c 12)$RANDOM"
        NOW=$(now_epoch)
        tmp="$CLAIM_FILE.$$.tmp"
        {
            printf '{\n'
            printf '  "owner": "%s",\n' "$COMMISSION"
            printf '  "platform": "%s",\n' "$PLATFORM"
            printf '  "pid": %s,\n' "$$"
            printf '  "acquired": %s,\n' "$NOW"
            printf '  "heartbeat": %s,\n' "$NOW"
            printf '  "ttl": %s,\n' "$TTL_SECONDS"
            printf '  "nonce": "%s"\n' "$NONCE"
            printf '}\n'
        } > "$tmp" 2>/dev/null || gi_fatal "cannot write $tmp"
        mv -f "$tmp" "$CLAIM_FILE" 2>/dev/null || gi_fatal "cannot install the claim"
        write_heartbeat || true
        printf '[ownership] RECOVERED by %s from %s (stale age %ss)\n' "$COMMISSION" "$holder" "$age"
        printf '[ownership] reason recorded: %s\n' "$FORCE_REASON"
        exit 0
        ;;

    requires)
        # For admission controls: is a mutating commission permitted?
        # The manifest is passed as an ARGUMENT, never read from git config:
        # keying off `git config integrity.manifest` meant a caller could pass
        # --manifest and still have the gate report 'not-required' by leaving
        # that config unset - the gate was bypassable by one unset variable.
        manifest_path="$REQ_MANIFEST" commission_id="$REQ_COMMISSION"
        if [ -z "$manifest_path" ]; then
            # No manifest declared by the caller: ordinary owner or maintenance
            # work, no ownership required.
            printf 'not-required\n'
            exit 0
        fi
        if [ ! -f "$manifest_path" ]; then
            gi_fatal "requires: manifest not found: $manifest_path"
        fi
        if [ ! -f "$CLAIM_FILE" ]; then
            printf 'required-and-free\n'
            exit 0
        fi
        read_claim_snapshot || { printf 'required-and-unformed\n'; exit 0; }
        if ! claim_is_wellformed; then
            printf 'required-and-unformed\n'
            exit 0
        fi
        claim_ttl=$(read_field ttl)
        [ -n "$claim_ttl" ] || claim_ttl="$TTL_SECONDS"
        age=$(age_of "$(current_heartbeat)")
        if [ "$age" -gt "$claim_ttl" ]; then
            printf 'required-and-stale\n'
            exit 0
        fi
        holder=$(read_field owner)
        # If the caller named the commission it is admitting, that commission's
        # own claim is not a conflict.
        if [ -n "$commission_id" ] && [ "$holder" = "$commission_id" ]; then
            printf 'held-by-self\n'
            exit 0
        fi
        printf 'held-by:%s\n' "$holder"
        exit 0
        ;;

    *) usage ;;
esac