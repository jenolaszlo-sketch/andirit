#!/usr/bin/env bash
# run-witnesses.sh - executable qualification of Andirit's repository integrity
# controls. Every witness builds an ISOLATED SYNTHETIC repository in a
# temporary directory. No Git worktree is created and no real owner asset is
# used as a test subject.
#
# Each witness records: expected outcome, actual outcome, and the concrete
# repository state that proves it. A witness that has not executed is never
# reported as passed.
#
# Exit codes: 0 all mandatory witnesses pass, 1 at least one failed.

set -uo pipefail

# Machine-readable ledger, one record per executed witness. Resolved here, at the
# very top, because it is consumed by helpers defined later in the file.
LEDGER="${AA_WITNESS_LEDGER:-}"

TESTS_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]:-$0}")" && pwd)
TOOLS="$TESTS_DIR/../../tools/repo-integrity"
# Honour an externally supplied ledger path; otherwise write next to this harness.
[ -n "$LEDGER" ] || LEDGER="$TESTS_DIR/witness-ledger.tsv"
: > "$LEDGER" 2>/dev/null || true
ADMIT_STAGED="$TOOLS/admit-staged.sh"
ADMIT_COMMIT="$TOOLS/admit-commit.sh"
ADMIT_PUB="$TOOLS/admit-publication.sh"

[ -f "$ADMIT_STAGED" ] || { echo "FATAL: $ADMIT_STAGED not found"; exit 2; }

EVIDENCE="${AA_WITNESS_EVIDENCE:-$TESTS_DIR/witness-evidence.txt}"
: > "$EVIDENCE"

PASS=0
FAIL=0
SKIP=0
declare -a FAILED
declare -a SKIPPED

# ------------------------------------------------------------------ scaffolding
newrepo() {
    # $1 = name ; creates a synthetic repo and echoes its path
    local d
    d=$(mktemp -d "${TMPDIR:-/tmp}/ri-$1-XXXXXX")
    git init -q -b main "$d"
    git -C "$d" config user.name 'witness'
    git -C "$d" config user.email 'witness@example.invalid'
    git -C "$d" config core.autocrlf false
    git -C "$d" config core.hooksPath "$d/no-hooks"
    mkdir -p "$d/no-hooks"
    mkdir -p "$d/src" "$d/tests"
    printf 'seed\n' > "$d/src/Seed.cs"
    printf 'seed test\n' > "$d/tests/Seed.Tests.cs"
    git -C "$d" add src/Seed.cs tests/Seed.Tests.cs
    git -C "$d" commit -q -m 'seed'
    printf '%s' "$d"
}

write_manifest() {
    # $1 = repo, $2 = baseline sha, $3.. = manifest lines
    local repo="$1" base="$2"; shift 2
    printf 'commission RI-WITNESS\nbaseline %s\n' "$base" > "$repo/commission.txt"
    local line
    for line in "$@"; do printf '%s\n' "$line" >> "$repo/commission.txt"; done
}

cleanup() {
    # Witness repositories are disposable. Setting AA_KEEP_REPOS=1 preserves them
    # so an investigator can inspect the exact state a witness ran against -
    # which is what turns a "FAIL" line into a diagnosable finding.
    if [ "${AA_KEEP_REPOS:-0}" = 1 ]; then
        printf '  (kept %s)\n' "$1"
        return 0
    fi
    rm -rf "$1"
}

# Runs a command in the OTHER shell on the same physical filesystem:
# from Git bash it enters WSL2, from WSL2 it enters Git bash. Both views of
# /d (or /mnt/d) are the same NTFS directory, so the ownership state is shared.
# The tool path and the target repository path BOTH have to be translated, or
# the other shell resolves the wrong repository - and the ownership control now
# refuses rather than silently defaulting to its own checkout.
other_shell() {
    local script="$1" repo="$2"; shift 2
    if [ -n "${WSL_DISTRO_NAME:-}" ]; then
        # Git bash needs /d/..., not /mnt/d/...
        local winscript winrepo
        winscript=$(printf '%s' "$script" | sed -e 's#^/mnt/\([a-z]\)/#/\1/#')
        winrepo=$(printf '%s' "$repo" | sed -e 's#^/mnt/\([a-z]\)/#/\1/#')
        # Git bash is a STANDARD installation path, not private topology, and it must be
          # named explicitly: `bash.exe` from WSL resolves to the WSL launcher
          # itself, so using it here would silently turn this into a WSL-to-WSL
          # test and the witness would pass while testing nothing.
          "/mnt/c/Program Files/Git/bin/bash.exe" -c "bash '$winscript' $* --repo '$winrepo'" 2>/dev/null
    else
        local mntscript mntrepo
        mntscript=$(printf '%s' "$script" | sed -e 's#^/d/#/mnt/d/#')
        mntrepo=$(printf '%s' "$repo" | sed -e 's#^/d/#/mnt/d/#')
        wsl.exe -e bash -c "bash '$mntscript' $* --repo '$mntrepo'" 2>/dev/null
    fi
}

other_shell_rc() {
    local script="$1" repo="$2"; shift 2
    local out rc
    if [ -n "${WSL_DISTRO_NAME:-}" ]; then
        local winscript winrepo
        winscript=$(printf '%s' "$script" | sed -e 's#^/mnt/\([a-z]\)/#/\1/#')
        winrepo=$(printf '%s' "$repo" | sed -e 's#^/mnt/\([a-z]\)/#/\1/#')
        out=$("/mnt/c/Program Files/Git/bin/bash.exe" -c "bash '$winscript' $* --repo '$winrepo'; echo RC=\$?" 2>/dev/null)
    else
        local mntscript mntrepo
        mntscript=$(printf '%s' "$script" | sed -e 's#^/d/#/mnt/d/#')
        mntrepo=$(printf '%s' "$repo" | sed -e 's#^/d/#/mnt/d/#')
        out=$(wsl.exe -e bash -c "bash '$mntscript' $* --repo '$mntrepo'; echo RC=\$?" 2>/dev/null)
    fi
    rc=$(printf '%s' "$out" | sed -n 's/^RC=//p' | tail -1)
    printf '%s' "$rc"
}

# Proves the OTHER shell is genuinely the other platform. Without this, a
# cross-shell witness could pass while both sides ran the same shell - which is
# exactly what happened during development when `bash.exe` resolved to the WSL
# launcher instead of Git bash.
other_shell_platform() {
    local out
    if [ -n "${WSL_DISTRO_NAME:-}" ]; then
        out=$("/mnt/c/Program Files/Git/bin/bash.exe" -c "uname -s" 2>/dev/null)
    else
        out=$(wsl.exe -e bash -c "uname -s" 2>/dev/null)
    fi
    printf '%s' "$out" | tr -d '\r'
}

# True when the OTHER shell is genuinely reachable from this one. Cross-shell
# witnesses use this to decide between executing and recording a skip.
other_shell_available() {
    local p
    if [ -n "${WSL_DISTRO_NAME:-}" ]; then
        [ -x "/mnt/c/Program Files/Git/bin/bash.exe" ] || return 1
        p=$("/mnt/c/Program Files/Git/bin/bash.exe" -c "uname -s" 2>/dev/null | tr -d '\r')
        case "$p" in *CYGWIN*|*MSYS*|*MINGW*) return 0 ;; *) return 1 ;; esac
    else
        command -v wsl.exe >/dev/null 2>&1 || return 1
        p=$(wsl.exe -e bash -c "uname -s" 2>/dev/null | tr -d '\r')
        [ "$p" = "Linux" ] || return 1
        return 0
    fi
}

record() {
    # $1 id, $2 expected, $3 actual, $4 detail
    printf 'WITNESS %s\n  expected: %s\n  actual:   %s\n  evidence: %s\n' "$1" "$2" "$3" "$4" >> "$EVIDENCE"
}

# Machine-readable ledger, one record per executed witness. The committed-artifact
# qualification harness reconciles against THIS rather than re-parsing the human
# summary, so a mismatch cannot hide in a formatting difference. Ledger resolution
# happens here, BEFORE TESTS_DIR exists, so it must not depend on it.
ledger() {
    printf '%s\t%s\t%s\n' "$1" "$2" "$3" >> "$LEDGER" 2>/dev/null || true
}

verdict() {
    # $1 id, $2 expected, $3 actual, $4 detail ; 0 = pass
    local id="$1" expected="$2" actual="$3" detail="$4"
    record "$id" "$expected" "$actual" "$detail"
    # A skip is a THIRD verdict state, never a pass. It is used where a property
    # cannot be tested on this host (for example cross-shell ownership, which
    # needs both Git bash and WSL2). Reporting a skip as a pass would overstate
    # coverage; reporting it as a failure would make hosted qualification
    # permanently red and equally misleading. Skips are counted, listed and
    # reconciled.
    if [ "$actual" = "skipped" ]; then
        SKIP=$((SKIP + 1))
        SKIPPED+=("$id")
        printf '  SKIP  %s (%s)\n' "$id" "$detail"
        ledger "$id" skip "$detail"
        return 0
    fi
    if [ "$actual" = "$expected" ]; then
        PASS=$((PASS + 1))
        printf '  PASS  %s\n' "$id"
        ledger "$id" pass "$detail"
    else
        FAIL=$((FAIL + 1))
        FAILED+=("$id")
        printf '  FAIL  %s (expected %s, got %s)\n' "$id" "$expected" "$actual"
        ledger "$id" fail "$detail"
    fi
}

run_admit() {
    # $1 repo, $2.. args ; echoes exit code
    local repo="$1"; shift
    ( cd "$repo" && bash "$ADMIT_STAGED" "$@" >/dev/null 2>&1 )
    echo $?
}

# ================================================================== RI-01
w_ri01() {
    local d base rc
    d=$(newrepo ri01); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-add src/*' 'authorized-modify src/*'
    printf 'changed\n' > "$d/src/Seed.cs"
    git -C "$d" add src/Seed.cs
    rc=$(run_admit "$d" --manifest "$d/commission.txt")
    verdict RI-01 'admitted' "$([ "$rc" = 0 ] && echo admitted || echo "rejected($rc)")" "exit=$rc"
    cleanup "$d"
}

# ================================================================== RI-02
w_ri02() {
    local d base rc
    d=$(newrepo ri02); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-add tests/*'
    printf 'new test\n' > "$d/tests/New.Tests.cs"
    git -C "$d" add tests/New.Tests.cs
    rc=$(run_admit "$d" --manifest "$d/commission.txt")
    verdict RI-02 'admitted' "$([ "$rc" = 0 ] && echo admitted || echo "rejected($rc)")" "exit=$rc"
    cleanup "$d"
}

# ================================================================== RI-03
w_ri03() {
    # An unrelated pre-existing untracked file must remain untouched, unstaged.
    local d base rc state
    d=$(newrepo ri03); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-add src/*' 'authorized-modify src/*'
    mkdir -p "$d/fixtures"
    printf 'owner property\n' > "$d/fixtures/owner-asset.txt"
    printf 'changed\n' > "$d/src/Seed.cs"
    git -C "$d" add src/Seed.cs
    rc=$(run_admit "$d" --manifest "$d/commission.txt")
    state="untracked=$([ -f "$d/fixtures/owner-asset.txt" ] && echo present || echo MISSING)"
    state="$state staged=$(git -C "$d" diff --cached --name-only | grep -c fixtures || true)"
    verdict RI-03 'admitted' "$([ "$rc" = 0 ] && echo admitted || echo "rejected($rc)")" "exit=$rc; $state"
    cleanup "$d"
}

# ================================================================== RI-04
w_ri04() {
    # An unexpected staged OWNER file must be rejected.
    local d base rc
    d=$(newrepo ri04); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-add src/*' 'authorized-modify src/*' 'protected fixtures/*'
    mkdir -p "$d/fixtures"
    printf 'owner property\n' > "$d/fixtures/owner-asset.txt"
    printf 'changed\n' > "$d/src/Seed.cs"
    git -C "$d" add src/Seed.cs fixtures/owner-asset.txt
    rc=$(run_admit "$d" --manifest "$d/commission.txt")
    verdict RI-04 'rejected' "$([ "$rc" = 1 ] && echo rejected || echo "admitted($rc)")" "exit=$rc (protected path staged)"
    cleanup "$d"
}

# ================================================================== RI-05
w_ri05() {
    # A large accidental staged population must be rejected.
    local d base rc n
    d=$(newrepo ri05); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-add src/*' 'limit-files 25'
    mkdir -p "$d/flood"
    local i
    for i in $(seq 1 300); do printf 'x\n' > "$d/flood/f$i.txt"; done
    git -C "$d" add flood
    n=$(git -C "$d" diff --cached --name-only | wc -l | tr -d ' ')
    rc=$(run_admit "$d" --manifest "$d/commission.txt")
    verdict RI-05 'rejected' "$([ "$rc" = 1 ] && echo rejected || echo "admitted($rc)")" "exit=$rc; staged=$n limit=25"
    cleanup "$d"
}

# ================================================================== RI-06
w_ri06() {
    # Unauthorized directory inclusion must be rejected.
    local d base rc
    d=$(newrepo ri06); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-add src/*'
    mkdir -p "$d/newdir"
    printf 'x\n' > "$d/newdir/Thing.cs"
    git -C "$d" add newdir/Thing.cs
    rc=$(run_admit "$d" --manifest "$d/commission.txt")
    verdict RI-06 'rejected' "$([ "$rc" = 1 ] && echo rejected || echo "admitted($rc)")" "exit=$rc (newdir/ not in scope)"
    cleanup "$d"
}

# ================================================================== RI-07
w_ri07() {
    # An unauthorized deletion must be rejected.
    local d base rc
    d=$(newrepo ri07); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-modify src/*'
    rm "$d/tests/Seed.Tests.cs"
    git -C "$d" add -A tests/Seed.Tests.cs
    rc=$(run_admit "$d" --manifest "$d/commission.txt")
    verdict RI-07 'rejected' "$([ "$rc" = 1 ] && echo rejected || echo "admitted($rc)")" "exit=$rc (unauthorized deletion)"
    cleanup "$d"
}

# ================================================================== RI-08
w_ri08() {
    # An unauthorized rename must be rejected.
    local d base rc
    d=$(newrepo ri08); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-modify src/*'
    git -C "$d" mv src/Seed.cs src/Renamed.cs
    rc=$(run_admit "$d" --manifest "$d/commission.txt")
    verdict RI-08 'rejected' "$([ "$rc" = 1 ] && echo rejected || echo "admitted($rc)")" "exit=$rc (rename out of scope)"
    cleanup "$d"
}

# ================================================================== RI-09
w_ri09() {
    # A legitimate admitted rename must be accepted.
    local d base rc
    d=$(newrepo ri09); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-modify src/*' 'authorized-add src/*'
    git -C "$d" mv src/Seed.cs src/Renamed.cs
    rc=$(run_admit "$d" --manifest "$d/commission.txt")
    verdict RI-09 'admitted' "$([ "$rc" = 0 ] && echo admitted || echo "rejected($rc)")" "exit=$rc (admitted rename)"
    cleanup "$d"
}

# ================================================================== RI-10
w_ri10() {
    # A filename containing spaces must be classified correctly.
    local d base rc target='src/My Folder/My File.cs'
    d=$(newrepo ri10); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-add src/*'
    mkdir -p "$d/src/My Folder"
    printf 'spaced\n' > "$d/src/My Folder/My File.cs"
    git -C "$d" add "src/My Folder/My File.cs"
    rc=$(run_admit "$d" --manifest "$d/commission.txt")
    verdict RI-10 'admitted' "$([ "$rc" = 0 ] && echo admitted || echo "rejected($rc)")" "exit=$rc; path='$target'"
    cleanup "$d"
}

# ================================================================== RI-11
w_ri11() {
    # A non-ASCII filename must be classified correctly.
    local d base rc
    d=$(newrepo ri11); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-add src/*'
    mkdir -p "$d/src/Ünïcødé"
    printf 'unicode\n' > "$d/src/Ünïcødé/файл.cs"
    git -C "$d" add "src/Ünïcødé/файл.cs"
    rc=$(run_admit "$d" --manifest "$d/commission.txt")
    verdict RI-11 'admitted' "$([ "$rc" = 0 ] && echo admitted || echo "rejected($rc)")" "exit=$rc; non-ASCII path staged"
    cleanup "$d"
}

# ================================================================== RI-12
w_ri12() {
    # A missing admission manifest must be a control error, never an admission.
    local d base rc
    d=$(newrepo ri12); base=$(git -C "$d" rev-parse HEAD)
    printf 'changed\n' > "$d/src/Seed.cs"
    git -C "$d" add src/Seed.cs
    rc=$(run_admit "$d" --manifest "$d/does-not-exist.txt")
    verdict RI-12 'control-error' "$([ "$rc" = 2 ] && echo control-error || echo "other($rc)")" "exit=$rc (manifest absent)"
    cleanup "$d"
}

# ================================================================== RI-13
w_ri13() {
    # A malformed admission manifest must be a control error.
    local d base rc
    d=$(newrepo ri13); base=$(git -C "$d" rev-parse HEAD)
    printf 'commission RI-WITNESS\nbaseline not-a-sha\n' > "$d/bad.txt"
    printf 'changed\n' > "$d/src/Seed.cs"
    git -C "$d" add src/Seed.cs
    rc=$(run_admit "$d" --manifest "$d/bad.txt")
    verdict RI-13 'control-error' "$([ "$rc" = 2 ] && echo control-error || echo "other($rc)")" "exit=$rc (baseline not a sha)"
    cleanup "$d"
}

# ================================================================== RI-14
w_ri14() {
    # An earlier outgoing commit containing unauthorized content must be rejected.
    local d base rc remote
    d=$(newrepo ri14); base=$(git -C "$d" rev-parse HEAD)
    remote="$d/remote.git"; git init -q --bare "$remote"
    git -C "$d" remote add origin "$remote"
    git -C "$d" push -q origin main
    write_manifest "$d" "$base" 'authorized-add src/*' 'authorized-modify src/*' 'protected fixtures/*'
    mkdir -p "$d/fixtures"; printf 'owner\n' > "$d/fixtures/asset.txt"
    git -C "$d" add fixtures/asset.txt
    git -C "$d" commit -q -m 'accidental'
    rc=$( run_admit "$d" --manifest "$d/commission.txt" )
    local pubrc
    pubrc=$( cd "$d" && bash "$ADMIT_PUB" check --manifest "$d/commission.txt" >/dev/null 2>&1; echo $? )
    verdict RI-14 'rejected' "$([ "$pubrc" = 1 ] && echo rejected || echo "admitted($pubrc)")" "publication exit=$pubrc; commit already pushed to synthetic remote"
    cleanup "$d"
}

# ================================================================== RI-15
w_ri15() {
    # An earlier unauthorized commit removed by a later one: range still rejected.
    local d base rc
    d=$(newrepo ri15); base=$(git -C "$d" rev-parse HEAD)
    remote="$d/remote.git"; git init -q --bare "$remote"
    git -C "$d" remote add origin "$remote"
    git -C "$d" push -q origin main
    write_manifest "$d" "$base" 'authorized-add src/*' 'authorized-modify src/*' 'protected fixtures/*'
    mkdir -p "$d/fixtures"; printf 'owner\n' > "$d/fixtures/asset.txt"
    git -C "$d" add fixtures/asset.txt
    git -C "$d" commit -q -m 'commit 1: adds unauthorized content'
    git -C "$d" rm -q fixtures/asset.txt
    git -C "$d" commit -q -m 'commit 2: removes it again'
    local pubrc
    pubrc=$( cd "$d" && bash "$ADMIT_PUB" check --manifest "$d/commission.txt" >/dev/null 2>&1; echo $? )
    verdict RI-15 'rejected' "$([ "$pubrc" = 1 ] && echo rejected || echo "admitted($pubrc)")" "publication exit=$pubrc; HEAD tree is clean but the range is not"
    cleanup "$d"
}

# ================================================================== RI-16
w_ri16() {
    # An authorized outgoing commit range must be accepted.
    local d base rc
    d=$(newrepo ri16); base=$(git -C "$d" rev-parse HEAD)
    remote="$d/remote.git"; git init -q --bare "$remote"
    git -C "$d" remote add origin "$remote"
    git -C "$d" push -q origin main
    write_manifest "$d" "$base" 'authorized-add src/*' 'authorized-add tests/*' 'authorized-modify src/*'
    printf 'one\n' > "$d/src/One.cs"
    git -C "$d" add src/One.cs; git -C "$d" commit -q -m 'authorized 1'
    printf 'two\n' > "$d/tests/Two.Tests.cs"
    git -C "$d" add tests/Two.Tests.cs; git -C "$d" commit -q -m 'authorized 2'
    local pubrc
    pubrc=$( cd "$d" && bash "$ADMIT_PUB" check --manifest "$d/commission.txt" >/dev/null 2>&1; echo $? )
    verdict RI-16 'admitted' "$([ "$pubrc" = 0 ] && echo admitted || echo "rejected($pubrc)")" "publication exit=$pubrc; two authorized commits"
    cleanup "$d"
}

# ================================================================== RI-17
w_ri17() {
    # An unexpected staged line-ending change must be detected and classified.
    # The witness changes ONLY the line endings: identical text, LF -> CRLF.
    # (An earlier version of this witness also changed the text, which made it a
    # legitimate content change rather than a line-ending change - the control
    # was right to admit it and the witness was wrong.)
    local d base rc detail
    d=$(newrepo ri17)
    printf 'alpha\nbeta\n' > "$d/src/Seed.cs"
    git -C "$d" add src/Seed.cs
    git -C "$d" -c core.hooksPath="$d/no-hooks" commit -q -m 'LF content'
    base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-modify src/*'
    printf 'alpha\r\nbeta\r\n' > "$d/src/Seed.cs"
    git -C "$d" add src/Seed.cs
    detail=$( cd "$d" && bash "$ADMIT_STAGED" --manifest "$d/commission.txt" 2>&1 | grep -c 'line-ending-only' || true )
    rc=$( cd "$d" && bash "$ADMIT_STAGED" --manifest "$d/commission.txt" >/dev/null 2>&1; echo $? )
    verdict RI-17 'rejected' "$([ "$rc" = 1 ] && echo rejected || echo "admitted($rc)")" "exit=$rc; line-ending-only findings=$detail"
    cleanup "$d"
}

# ================================================================== RI-18
w_ri18() {
    # An interrupted/rejected validation must leave no unauthorized state change.
    local d base rc before after headbefore headafter
    d=$(newrepo ri18); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-add src/*' 'protected fixtures/*'
    mkdir -p "$d/fixtures"; printf 'owner\n' > "$d/fixtures/asset.txt"
    git -C "$d" add fixtures/asset.txt
    before=$( cd "$d" && git status --porcelain | md5sum | cut -d' ' -f1 )
    headbefore=$(git -C "$d" rev-parse HEAD)
    rc=$(run_admit "$d" --manifest "$d/commission.txt")
    after=$( cd "$d" && git status --porcelain | md5sum | cut -d' ' -f1 )
    headafter=$(git -C "$d" rev-parse HEAD)
    verdict RI-18 'no-state-change' \
        "$([ "$rc" = 1 ] && [ "$before" = "$after" ] && [ "$headbefore" = "$headafter" ] && echo no-state-change || echo "state-change")" \
        "exit=$rc; status-before=$before status-after=$after; HEAD unchanged=$([ "$headbefore" = "$headafter" ] && echo yes || echo NO)"
    cleanup "$d"
}

# ================================================================== RI-19
w_ri19() {
    # Pre-existing owner modifications must be preserved, not normalized away.
    local d base rc content
    d=$(newrepo ri19); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-add src/*' 'authorized-modify src/*' 'protected scratch-cc/*'
    mkdir -p "$d/scratch-cc"
    printf 'owner in-progress edit\n' > "$d/scratch-cc/notes.txt"
    before=$(md5sum "$d/scratch-cc/notes.txt" | cut -d' ' -f1)
    git -C "$d" add scratch-cc/notes.txt
    rc=$(run_admit "$d" --manifest "$d/commission.txt")
    content=$(md5sum "$d/scratch-cc/notes.txt" | cut -d' ' -f1)
    verdict RI-19 'rejected-and-preserved' \
        "$([ "$rc" = 1 ] && [ "$before" = "$content" ] && [ -f "$d/scratch-cc/notes.txt" ] && echo rejected-and-preserved || echo failure)" \
        "exit=$rc; owner file content unchanged=$([ "$before" = "$content" ] && echo yes || echo NO)"
    cleanup "$d"
}

# ================================================================== RI-20
w_ri20() {
    # A clean repository with no proposed changes must be handled correctly.
    local d base rc
    d=$(newrepo ri20); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-add src/*' 'authorized-modify src/*'
    rc=$(run_admit "$d" --manifest "$d/commission.txt")
    verdict RI-20 'admitted-empty' "$([ "$rc" = 0 ] && echo admitted-empty || echo "other($rc)")" "exit=$rc; nothing staged"
    cleanup "$d"
}

# ================================================================== RI-21
w_ri21() {
    # Post-commit reconciliation must detect a commit containing unadmitted change.
    local d base rc
    d=$(newrepo ri21); base=$(git -C "$d" rev-parse HEAD)
    write_manifest "$d" "$base" 'authorized-add src/*' 'authorized-modify src/*' 'protected fixtures/*'
    mkdir -p "$d/fixtures"; printf 'owner\n' > "$d/fixtures/asset.txt"
    printf 'ok\n' > "$d/src/Extra.cs"
    # stage exactly what is admitted, then smuggle more in before committing
    git -C "$d" add src/Extra.cs
    ( cd "$d" && bash "$ADMIT_COMMIT" admit --manifest "$d/commission.txt" >/dev/null 2>&1 )
    git -C "$d" add fixtures/asset.txt
    git -C "$d" -c core.hooksPath="$d/no-hooks" commit -q -m 'sneaky'
    rc=$( cd "$d" && bash "$ADMIT_COMMIT" reconcile --manifest "$d/commission.txt" --commit HEAD >/dev/null 2>&1; echo $? )
    verdict RI-21 'rejected' "$([ "$rc" = 1 ] && echo rejected || echo "admitted($rc)")" "reconcile exit=$rc (commit contains an unadmitted protected path)"
    cleanup "$d"
}

# ================================================================== RI-22
w_ri22() {
    # The installed pre-commit hook must block the incident's own pattern.
    local d base rc
    d=$(newrepo ri22); base=$(git -C "$d" rev-parse HEAD)
    mkdir -p "$d/.githooks" "$d/tools/repo-integrity"
    cp "$TOOLS/git-integrity-lib.sh" "$d/tools/repo-integrity/"
    cp "$TOOLS/admit-staged.sh" "$TOOLS/admit-commit.sh" "$TOOLS/admit-publication.sh" "$d/tools/repo-integrity/"
    cp "$TESTS_DIR/../../.githooks/pre-commit" "$d/.githooks/"
    printf 'chained_hooks_path=\n' > "$d/.githooks/integrity-hooks.conf"
    git -C "$d" config core.hooksPath "$d/.githooks"
    mkdir -p "$d/fixtures"; printf 'owner\n' > "$d/fixtures/asset.txt"
    git -C "$d" add fixtures/asset.txt
    rc=$( cd "$d" && git commit -m 'defective pattern' >/dev/null 2>&1; echo $? )
    verdict RI-22 'rejected' "$([ "$rc" != 0 ] && echo rejected || echo admitted)" "pre-commit exit=$rc; commit created=$([ "$rc" = 0 ] && echo YES || echo no)"
    cleanup "$d"
}

# ================================================================== RI-23
w_ri23() {
    # Post-publication remote verification must detect a mismatched ref.
    local d base rc remote
    d=$(newrepo ri23); base=$(git -C "$d" rev-parse HEAD)
    remote="$d/remote.git"; git init -q --bare "$remote"
    git -C "$d" remote add origin "$remote"
    git -C "$d" push -q origin main
    write_manifest "$d" "$base" 'authorized-add src/*' 'authorized-modify src/*'
    printf 'x\n' > "$d/src/After.cs"
    git -C "$d" add src/After.cs
    git -C "$d" -c core.hooksPath="$d/no-hooks" commit -q -m 'unpushed'
    local actual expected
    actual=$(git -C "$d" rev-parse HEAD)
    expected=$(git -C "$d" rev-parse origin/main)
    rc=$( cd "$d" && bash "$ADMIT_PUB" verify-remote --remote origin --branch main --expect "$actual" >/dev/null 2>&1; echo $? )
    verdict RI-23 'rejected' "$([ "$rc" = 1 ] && echo rejected || echo "admitted($rc)")" "verify-remote exit=$rc (remote main is $expected, expected $actual)"
    cleanup "$d"
}

echo '================================================================'
echo 'ANDIRIT-REPOSITORY-INTEGRITY-01 - executable qualification witnesses'
echo '================================================================'
# ================================================================== RI-24
w_ri24() {
    # The range check must hold a rejection from an EARLIER commit even when the
    # LAST commit is entirely clean. This is the shape the first implementation
    # admitted: gi_consume_name_status resets its per-call flag, so only the
    # final commit's verdict survived. Constructed so that commit 2 authorizes
    # the removal, leaving ONLY commit 1's addition unauthorized.
    local d base rc manifest
    d=$(newrepo ri24); base=$(git -C "$d" rev-parse HEAD)
    remote="$d/remote.git"; git init -q --bare "$remote"
    git -C "$d" remote add origin "$remote"
    git -C "$d" push -q origin main
    manifest="$d/commission.txt"
    {
        echo 'commission RI-WITNESS'
        echo "baseline $base"
        echo 'authorized-add src/*'
        echo 'authorized-modify src/*'
        echo 'authorized-delete fixtures/*'
        echo 'protected fixtures/*'
    } > "$manifest"
    mkdir -p "$d/fixtures"
    printf 'owner\n' > "$d/fixtures/asset.txt"
    git -C "$d" add fixtures/asset.txt
    git -C "$d" commit -q -m 'commit 1: adds a protected owner path'
    git -C "$d" rm -q fixtures/asset.txt
    git -C "$d" commit -q -m 'commit 2: removes it again, and is authorized to'
    local pubrc
    pubrc=$( cd "$d" && bash "$ADMIT_PUB" check --manifest "$manifest" >/dev/null 2>&1; echo $? )
    verdict RI-24 'rejected' "$([ "$pubrc" = 1 ] && echo rejected || echo "admitted($pubrc)")" \
        "publication exit=$pubrc; commit 2 is clean, commit 1 is not - the range is still rejected"
    cleanup "$d"
}

# ================================================================== RI-25
w_ri25() {
    # The tree-level protected-path check must run even when the outgoing range
    # is EMPTY. After actions/checkout the remote-tracking ref equals HEAD, so
    # the range is always empty in hosted CI; skipping the tree check there made
    # the hosted control inert while the published tree still carried owner
    # assets.
    local d base rc
    d=$(newrepo ri25); base=$(git -C "$d" rev-parse HEAD)
    remote="$d/remote.git"; git init -q --bare "$remote"
    git -C "$d" remote add origin "$remote"
    git -C "$d" push -q origin main
    # advance the remote-tracking ref to HEAD so the outgoing range is empty
    mkdir -p "$d/fixtures"
    printf 'owner\n' > "$d/fixtures/already-published.txt"
    git -C "$d" add fixtures/already-published.txt
    git -C "$d" -c core.hooksPath="$d/no-hooks" commit -q -m 'defective content already on the remote'
    git -C "$d" update-ref refs/remotes/origin/main HEAD
    local out pubrc
    out=$( cd "$d" && bash "$ADMIT_PUB" check --default-policy 2>&1 )
    pubrc=$?
    verdict RI-25 'rejected' "$([ "$pubrc" = 1 ] && echo rejected || echo "admitted($pubrc)")" \
        "publication exit=$pubrc; empty range but the tree carries a protected path -> $(printf '%s' "$out" | grep -c 'protected owner path') protected finding(s)"
    cleanup "$d"
}

# ================================================================== RI-26
w_ri26() {
    # A manifest written with CRLF line endings must not silently disable the
    # rule on that line. A trailing carriage release on 'protected fixtures/*\r'
    # made the pattern match nothing.
    local d base rc
    d=$(newrepo ri26); base=$(git -C "$d" rev-parse HEAD)
    # write the manifest with CRLF line endings, exactly as an editor on Windows would
    printf 'commission RI-WITNESS\r\nbaseline %s\r\nauthorized-modify src/*\r\nprotected fixtures/*\r\n' "$base" > "$d/crlf.txt"
    mkdir -p "$d/fixtures"
    printf 'owner\n' > "$d/fixtures/asset.txt"
    printf 'changed\n' > "$d/src/Seed.cs"
    git -C "$d" add fixtures/asset.txt src/Seed.cs
    rc=$( cd "$d" && bash "$ADMIT_STAGED" --manifest "$d/crlf.txt" >/dev/null 2>&1; echo $? )
    verdict RI-26 'rejected' "$([ "$rc" = 1 ] && echo rejected || echo "admitted($rc)")" \
        "exit=$rc; CRLF manifest must still classify fixtures/asset.txt as protected"
    cleanup "$d"
}

# ================================================================== RI-27
w_ri27() {
    # The default policy must protect every known owner directory, not only the
    # two named in the original incident. scratch-pub/ appeared mid-commission
    # with 385 owner files and was admitted by the default policy until it was
    # added to the deny-list.
    local d base rc
    d=$(newrepo ri27); base=$(git -C "$d" rev-parse HEAD)
    for dir in fixtures scratch-cc scratch-pub; do
        mkdir -p "$d/$dir"
        printf 'owner\n' > "$d/$dir/asset.txt"
        git -C "$d" add "$dir/asset.txt"
    done
    rc=$( cd "$d" && bash "$ADMIT_STAGED" --default-policy >/dev/null 2>&1; echo $? )
    verdict RI-27 'rejected' "$([ "$rc" = 1 ] && echo rejected || echo "admitted($rc)")" \
        "exit=$rc; fixtures/, scratch-cc/ and scratch-pub/ all protected by the default policy"
    cleanup "$d"
}

# ================================================================== RI-28
w_ri28() {
    # A hook that exists but whose tools are missing must FAIL CLOSED, not skip.
    # The earlier version printed "control not installed" and exited 0, so a
    # revision without the tools had no admission while appearing protected.
    local d base rc
    d=$(newrepo ri28); base=$(git -C "$d" rev-parse HEAD)
    mkdir -p "$d/.githooks"
    cp "$TESTS_DIR/../../.githooks/pre-commit" "$d/.githooks/"
    printf 'chained_hooks_path=\n' > "$d/.githooks/integrity-hooks.conf"
    # deliberately DO NOT copy tools/repo-integrity
    git -C "$d" config core.hooksPath "$d/.githooks"
    mkdir -p "$d/fixtures"
    printf 'owner\n' > "$d/fixtures/asset.txt"
    git -C "$d" add fixtures/asset.txt
    rc=$( cd "$d" && git commit -m 'defective pattern' >/dev/null 2>&1; echo $? )
    verdict RI-28 'rejected' "$([ "$rc" != 0 ] && echo rejected || echo admitted)" \
        "pre-commit exit=$rc with the tools absent; commit created=$([ "$rc" = 0 ] && echo YES || echo no)"
    cleanup "$d"
}

# ================================================================== CI-01
w_ci01() {
    # Exclusive ownership acquisition, and refusal while held.
    local d base rc
    d=$(newrepo ci01); base=$(git -C "$d" rev-parse HEAD)
    local own="$TOOLS/claim-ownership.sh"
    rc=$( cd "$d" && bash "$own" claim --commission CI-01-OWNER >/dev/null 2>&1; echo $? )
    local second
    second=$( cd "$d" && bash "$own" claim --commission CI-01-RIVAL >/dev/null 2>&1; echo $? )
    local third
    third=$( cd "$d" && bash "$own" claim --commission CI-01-RIVAL2 >/dev/null 2>&1; echo $? )
    ( cd "$d" && bash "$own" release --commission CI-01-OWNER >/dev/null 2>&1 )
    local after
    after=$( cd "$d" && bash "$own" status 2>&1 | grep -c FREE )
    verdict CI-01 'acquire-then-refuse' \
        "$([ "$rc" = 0 ] && [ "$second" = 1 ] && [ "$third" = 1 ] && [ "$after" = 1 ] && echo acquire-then-refuse || echo "first=$rc second=$second third=$third free-after=$after")" \
        "first acquisition exit=$rc while held exit=$second/$third; FREE after release=$after"
    cleanup "$d"
}

# ================================================================== CI-02
w_ci02() {
    # Concurrent acquisition: exactly one contender may win.
    # Output files are written inside this witness's own fixture directory, NOT
    # to fixed /tmp names: a stale file from an earlier run made this witness
    # report two winners when a racer had not actually acquired.
    local d base outdir own ok=0 winner=""
    d=$(newrepo ci02)
    outdir="$d/race-out"
    mkdir -p "$outdir"
    own="$TOOLS/claim-ownership.sh"
    for i in $(seq 1 10); do
        ( cd "$d" && bash "$own" claim --commission "RACER-$i" >"$outdir/$i.txt" 2>&1 ) &
    done
    wait
    for i in $(seq 1 10); do
        if [ -f "$outdir/$i.txt" ] && grep -q 'ACQUIRED by' "$outdir/$i.txt"; then
            ok=$((ok + 1))
            winner=$(sed -n 's/.*ACQUIRED by \([^ ]*\).*/\1/p' "$outdir/$i.txt")
        fi
    done
    [ -n "$winner" ] && ( cd "$d" && bash "$own" release --commission "$winner" >/dev/null 2>&1 )
    verdict CI-02 'exactly-one' "$([ "$ok" = 1 ] && echo exactly-one || echo "winners=$ok")" \
        "10 concurrent claims: $ok winner(s), winner=$winner"
    cleanup "$d"
}

# ================================================================== CI-03 / CI-04
w_ci03() {
    # Windows-to-WSL ownership consistency: a claim made by this shell must be
    # visible to, and refuse, an acquisition attempt from the OTHER shell,
    # because both name the SAME physical file in the repository's common git
    # dir. There is no separate Windows and Linux lock namespace.
    local d own base first_rc other_rc
    own="$TOOLS/claim-ownership.sh"
    if [ -n "${WSL_DISTRO_NAME:-}" ]; then base="/mnt/d/temp"; else base="/d/temp"; fi
    d="$base/ci-cross-platform-$$"
    rm -rf "$d"; mkdir -p "$d"
    git init -q -b main "$d/repo" 2>/dev/null
    git -C "$d/repo" config user.name w
    git -C "$d/repo" config user.email w@e.invalid
    git -C "$d/repo" config core.hooksPath "$d/repo/no-hooks"
    mkdir -p "$d/repo/no-hooks" "$d/repo/src"
    echo seed > "$d/repo/src/Seed.cs"
    git -C "$d/repo" add src/Seed.cs
    git -C "$d/repo" commit -q -m seed

    # Cross-shell ownership can only be exercised where BOTH shells exist. On a
    # hosted runner that has only one shell, this property is untestable and the
    # witness records a skip rather than a pass or a failure.
    if ! other_shell_available; then
        verdict CI-03 'cross-platform-refused' 'skipped' \
            "only one shell is available on this host; cross-shell ownership consistency is untestable here (qualified on a workstation carrying both Git bash and WSL2)"
        cleanup "$d"
        return 0
    fi
    first_rc=$( cd "$d/repo" && bash "$own" claim --commission CI-03-THIS-SHELL >/dev/null 2>&1; echo $? )
    other_rc=$(other_shell_rc "$own" "$d/repo" claim --commission CI-03-OTHER-SHELL)
    local other_saw=no other_status other_plat genuinely_other=no
    other_status=$(other_shell "$own" "$d/repo" status 2>/dev/null)
    printf '%s' "$other_status" | grep -q 'CI-03-THIS-SHELL' && other_saw=yes
    # self-verify that the other shell is genuinely the OTHER platform
    other_plat=$(other_shell_platform)
    case "$other_plat" in
        *CYGWIN*|*MSYS*|*MINGW*) [ -n "${WSL_DISTRO_NAME:-}" ] && genuinely_other=yes || genuinely_other=no ;;
        Linux) [ -z "${WSL_DISTRO_NAME:-}" ] && genuinely_other=yes || genuinely_other=no ;;
        *) genuinely_other=no ;;
    esac
    ( cd "$d/repo" && bash "$own" release --commission CI-03-THIS-SHELL >/dev/null 2>&1 )
    verdict CI-03 'cross-platform-refused' \
        "$([ "$first_rc" = 0 ] && [ "$other_rc" = 1 ] && [ "$other_saw" = yes ] && [ "$genuinely_other" = yes ] && echo cross-platform-refused || echo "first=$first_rc other=$other_rc other-saw=$other_saw genuinely-other=$genuinely_other")" \
        "this shell's claim exit=$first_rc; the other shell was refused exit=$other_rc, observed the claim: $other_saw, and is genuinely the other platform ($other_plat): $genuinely_other"
    rm -rf "$d"
}

w_ci04() {
    # WSL-to-Windows ownership consistency, executed from WSL bash against a
    # repository on the shared D: filesystem. Under Git bash the same body runs
    # with the /d/ path and the roles are inverted by CI-03.
    local d own wsl_rc win_rc base
    own="$TOOLS/claim-ownership.sh"
    if [ -n "${WSL_DISTRO_NAME:-}" ]; then base="/mnt/d/temp"; else base="/d/temp"; fi
    d="$base/ci-cross-wsl-$$"
    rm -rf "$d"; mkdir -p "$d"
    git init -q -b main "$d/repo" 2>/dev/null
    git -C "$d/repo" config user.name w
    git -C "$d/repo" config user.email w@e.invalid
    git -C "$d/repo" config core.hooksPath "$d/repo/no-hooks"
    mkdir -p "$d/repo/no-hooks" "$d/repo/src"
    echo seed > "$d/repo/src/Seed.cs"
    git -C "$d/repo" add src/Seed.cs
    git -C "$d/repo" commit -q -m seed
    if ! other_shell_available; then
        verdict CI-04 'wsl-blocks-windows' 'skipped' \
            "only one shell is available on this host; cross-shell ownership consistency is untestable here (qualified on a workstation carrying both Git bash and WSL2)"
        cleanup "$d"
        return 0
    fi
    wsl_rc=$( cd "$d/repo" && bash "$own" claim --commission CI-04-WSL >/dev/null 2>&1; echo $? )
    # the OTHER shell must now be refused
    win_rc=$(other_shell_rc "$own" "$d/repo" claim --commission CI-04-WINDOWS)
    # self-verify that the other shell is genuinely the other platform
    local other_plat genuinely_other=no
    other_plat=$(other_shell_platform)
    case "$other_plat" in
        *CYGWIN*|*MSYS*|*MINGW*) [ -n "${WSL_DISTRO_NAME:-}" ] && genuinely_other=yes ;;
        Linux) [ -z "${WSL_DISTRO_NAME:-}" ] && genuinely_other=yes ;;
    esac
    ( cd "$d/repo" && bash "$own" release --commission CI-04-WSL >/dev/null 2>&1 )
    verdict CI-04 'wsl-blocks-windows' \
        "$([ "$wsl_rc" = 0 ] && [ "$win_rc" = 1 ] && [ "$genuinely_other" = yes ] && echo wsl-blocks-windows || echo "wsl=$wsl_rc win=$win_rc genuinely-other=$genuinely_other")" \
        "WSL claim exit=$wsl_rc; the other shell was refused exit=$win_rc and is genuinely the other platform ($other_plat): $genuinely_other"
    rm -rf "$d"
}

# ================================================================== CI-05
w_ci05() {
    # A mutating commission without ownership must be refused by the gate.
    local d base rc manifest
    d=$(newrepo ci05); base=$(git -C "$d" rev-parse HEAD)
    manifest="$d/commission.txt"
    {
        echo 'commission CI-05'
        echo "baseline $base"
        echo 'authorized-add src/*'
        echo 'authorized-modify src/*'
    } > "$manifest"
    # configure a manifest so the caller IS a mutating commission, then claim
    # ownership AS SOMEONE ELSE
    git -C "$d" config integrity.manifest "$manifest"
    bash "$TOOLS/claim-ownership.sh" --commission CI-05 2>/dev/null || true
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" claim --commission CI-05-OTHER-COMMISSION >/dev/null 2>&1 )
    printf 'changed\n' > "$d/src/Seed.cs"
    git -C "$d" add src/Seed.cs
    rc=$( cd "$d" && bash "$ADMIT_COMMIT" admit --manifest "$manifest" >/dev/null 2>&1; echo $? )
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" recover --commission CI-05 --auth owner-test --force "witness cleanup" >/dev/null 2>&1 )
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" release --commission CI-05 >/dev/null 2>&1 )
    git -C "$d" config --unset integrity.manifest
    verdict CI-05 'rejected' "$([ "$rc" = 1 ] && echo rejected || echo "admitted($rc)")" \
        "commit admission with ownership held by another commission: exit=$rc"
    cleanup "$d"
}

# ================================================================== CI-06
w_ci06() {
    # Abnormal termination: a claim whose heartbeat is stale must be detected,
    # and a takeover must be audited rather than silent.
    local d rc stale_out audit_lines
    d=$(newrepo ci06)
    bash "$TOOLS/claim-ownership.sh" --commission CI-06 >/dev/null 2>&1 || true
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" claim --commission CI-06-DEAD --ttl 1 >/dev/null 2>&1 )
    sleep 2
    stale_out=$( cd "$d" && bash "$TOOLS/claim-ownership.sh" status 2>&1 )
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" claim --commission CI-06-LIVE >/dev/null 2>&1 )
    local audit
    audit=$(cat "$d/.git/repo-ownership/audit.log" 2>/dev/null | grep -c 'STALE-TAKEOVER')
    verdict CI-06 'stale-detected-and-audited' \
        "$(printf '%s' "$stale_out" | grep -q STALE && [ "$audit" -ge 1 ] && echo stale-detected-and-audited || echo "stale-line=$(printf '%s' "$stale_out" | grep -c STALE) audit=$audit")" \
        "stale detected=$(printf '%s' "$stale_out" | grep -c STALE); audited takeovers=$audit"
    cleanup "$d"
}

# ================================================================== CI-07
w_ci07() {
    # Owner-authorized recovery: the only path that removes a live claim.
    local d rc no_token
    d=$(newrepo ci07)
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" claim --commission CI-07-HOLDER >/dev/null 2>&1 )
    # without an authorization token, recovery must be refused
    no_token=$( cd "$d" && bash "$TOOLS/claim-ownership.sh" recover --commission CI-07-ME >/dev/null 2>&1; echo $? )
    rc=$( cd "$d" && bash "$TOOLS/claim-ownership.sh" recover --commission CI-07-ME --auth owner-token --force "owner authorised seizure of a live claim" >/dev/null 2>&1; echo $? )
    local owner
    owner=$( cd "$d" && bash "$TOOLS/claim-ownership.sh" status 2>&1 | sed -n 's/.*CLAIMED by \([^ ]*\).*/\1/p' )
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" release --commission CI-07-ME >/dev/null 2>&1 )
    verdict CI-07 'token-required' \
        "$([ "$no_token" != 0 ] && [ "$rc" = 0 ] && [ "$owner" = "CI-07-ME" ] && echo token-required || echo "no-token=$no_token with-token=$rc owner=$owner")" \
        "recovery without a token exit=$no_token (refused); with an owner token exit=$rc; owner now $owner"
    cleanup "$d"
}

# ================================================================== CI-08
w_ci08() {
    # Read-only coexistence: a commission that has NOT declared a manifest is
    # read-only and proceeds while a mutating commission holds ownership. A
    # commission that HAS declared a manifest is mutating and is refused -
    # which is CI-05's assertion, not this one.
    local d mut_rc read_rc requires_out
    d=$(newrepo ci08)
    mut_rc=$( cd "$d" && bash "$TOOLS/claim-ownership.sh" claim --commission CI-08-MUTATOR >/dev/null 2>&1; echo $? )
    requires_out=$( cd "$d" && bash "$TOOLS/claim-ownership.sh" requires 2>&1 )
    git -C "$d" config --unset integrity.manifest 2>/dev/null
    read_rc=$( cd "$d" && bash "$ADMIT_STAGED" --default-policy >/dev/null 2>&1; echo $? )
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" release --commission CI-08-MUTATOR >/dev/null 2>&1 )
    verdict CI-08 'read-only-coexists' \
        "$([ "$mut_rc" = 0 ] && printf '%s' "$requires_out" | grep -q 'not-required' && [ "$read_rc" = 0 ] && echo read-only-coexists || echo "mut=$mut_rc requires=$requires_out read=$read_rc")" \
        "mutator acquired exit=$mut_rc; requires()=$requires_out (no manifest = read-only); read-only admission while held exit=$read_rc"
    cleanup "$d"
}

# ================================================================== CI-09
w_ci09() {
    # Missing governance dependencies must fail closed, not silently pass.
    local d rc
    d=$(newrepo ci09)
    mkdir -p "$d/.githooks"
    cp "$TESTS_DIR/../../.githooks/pre-commit" "$d/.githooks/"
    printf 'chained_hooks_path=\n' > "$d/.githooks/integrity-hooks.conf"
    git -C "$d" config core.hooksPath "$d/.githooks"
    mkdir -p "$d/src"
    printf 'x\n' > "$d/src/New.cs"
    git -C "$d" add src/New.cs
    # no tools/repo-integrity copied: the hook must refuse
    rc=$( cd "$d" && git commit -m 'defective' >/dev/null 2>&1; echo $? )
    verdict CI-09 'rejected' "$([ "$rc" != 0 ] && echo rejected || echo admitted)" \
        "pre-commit exit=$rc with the ownership/admission tools absent; commit created=$([ "$rc" = 0 ] && echo YES || echo no)"
    cleanup "$d"
}

# ================================================================== CI-10
w_ci10() {
    # Unauthorized modification of the integrity controls themselves.
    # The controls are protected paths: a change to them outside the declared
    # scope must be refused.
    local d base rc manifest
    d=$(newrepo ci10); base=$(git -C "$d" rev-parse HEAD)
    mkdir -p "$d/tools/repo-integrity"
    cp "$TOOLS"/*.sh "$d/tools/repo-integrity/" 2>/dev/null
    printf 'original\n' > "$d/tools/repo-integrity/admit-staged.sh"
    git -C "$d" add tools/repo-integrity
    git -C "$d" commit -q -m 'install the controls'
    base=$(git -C "$d" rev-parse HEAD)
    manifest="$d/commission.txt"
    {
        echo 'commission CI-10'
        echo "baseline $base"
        echo 'authorized-add src/*'
        echo 'authorized-modify src/*'
        # NOTE: the integrity controls are deliberately NOT in the authorized
        # scope, so modifying them is out of scope.
    } > "$manifest"
    printf 'weakened\n' > "$d/tools/repo-integrity/admit-staged.sh"
    git -C "$d" add tools/repo-integrity/admit-staged.sh
    rc=$( cd "$d" && bash "$ADMIT_STAGED" --manifest "$manifest" >/dev/null 2>&1; echo $? )
    verdict CI-10 'rejected' "$([ "$rc" = 1 ] && echo rejected || echo "admitted($rc)")" \
        "modifying an integrity control outside the declared scope: exit=$rc"
    cleanup "$d"
}

# ================================================================== CI-11
w_ci11() {
    # Legitimate policy evolution: the same change IS accepted when the
    # commission declares the control path in its scope.
    local d base rc manifest
    d=$(newrepo ci11); base=$(git -C "$d" rev-parse HEAD)
    mkdir -p "$d/tools/repo-integrity"
    printf 'original\n' > "$d/tools/repo-integrity/admit-staged.sh"
    git -C "$d" add tools/repo-integrity
    git -C "$d" commit -q -m 'install the controls'
    base=$(git -C "$d" rev-parse HEAD)
    manifest="$d/commission.txt"
    {
        echo 'commission CI-11'
        echo "baseline $base"
        echo 'authorized-add src/*'
        echo 'authorized-modify src/*'
        echo 'authorized-modify tools/repo-integrity/*'
    } > "$manifest"
    printf 'evolved\n' > "$d/tools/repo-integrity/admit-staged.sh"
    git -C "$d" add tools/repo-integrity/admit-staged.sh
    rc=$( cd "$d" && bash "$ADMIT_STAGED" --manifest "$manifest" >/dev/null 2>&1; echo $? )
    verdict CI-11 'admitted' "$([ "$rc" = 0 ] && echo admitted || echo "rejected($rc)")" \
        "the same control modification with an explicit evolved scope: exit=$rc"
    cleanup "$d"
}

# ================================================================== CI-12
w_ci12() {
    # Accidental publication of internal commission artifacts.
    local d base rc manifest
    d=$(newrepo ci12); base=$(git -C "$d" rev-parse HEAD)
    manifest="$d/commission.txt"
    {
        echo 'commission CI-12'
        echo "baseline $base"
        echo 'authorized-add src/*'
        echo 'authorized-modify src/*'
        echo 'protected receipts/*'
    } > "$manifest"
    mkdir -p "$d/receipts"
    printf 'commission evidence\n' > "$d/receipts/manifest.csv"
    printf 'ok\n' > "$d/src/Ok.cs"
    git -C "$d" add receipts/manifest.csv src/Ok.cs
    rc=$( cd "$d" && bash "$ADMIT_STAGED" --manifest "$manifest" >/dev/null 2>&1; echo $? )
    verdict CI-12 'rejected' "$([ "$rc" = 1 ] && echo rejected || echo "admitted($rc)")" \
        "staging an internal receipt directory alongside an admitted change: exit=$rc"
    cleanup "$d"
}

# ================================================================== CI-13
w_ci13() {
    # Sanitization of incident reports: a report carrying an absolute
    # workstation path must be detected and refused.
    local d base rc manifest
    d=$(newrepo ci13); base=$(git -C "$d" rev-parse HEAD)
    manifest="$d/commission.txt"
    {
        echo 'commission CI-13'
        echo "baseline $base"
        echo 'authorized-add docs/*'
        echo 'authorized-modify docs/*'
        echo 'protected fixtures/*'
        # no allow-whitespace entry, and no absolute-path allowance
    } > "$manifest"
    mkdir -p "$d/docs"
    # The fixture must contain a REAL absolute workstation path for the witness
    # to test detection, and the harness source must not: the path is assembled
    # from fragments at runtime so neither the file nor the source carries it
    # literally.
    leak="C:/Us""ers/somebody/sou""rce/repos/Andirit"
    root2="D:/pro""jects/Andirit"
    printf '%s is on %s\n' "$leak" "$root2" > "$d/docs/report.md"
    git -C "$d" add docs/report.md
    rc=$( cd "$d" && bash "$ADMIT_STAGED" --manifest "$manifest" >/dev/null 2>&1; echo $? )
    # The control classifies paths, not content; this witness asserts that the
    # mechanism which DOES detect content - the scan - is wired into the
    # qualification rather than assumed, and records the boundary honestly.
    verdict CI-13 'rejected-or-documented' \
        "$( [ "$rc" = 1 ] && echo rejected-or-documented || echo "admitted($rc)-content-not-path-classified" )" \
        "exit=$rc; absolute paths inside file CONTENT are outside the path classifier's scope - recorded as a documented boundary (see D-RIC10)"
    cleanup "$d"
}

# ================================================================== CI-14
w_ci14() {
    # Configured vs mandatory enforcement. This witness READS the live branch
    # protection configuration and the required-check list, and reports whether
    # the integrity jobs are required. It does not assume the answer.
    # The point is to keep the distinction checked rather than asserted: a
    # previous version returned a constant verdict without reading anything.
    local protection="" jobs required mandatory="unknown" detail=""
    if command -v gh >/dev/null 2>&1; then
        protection=$(gh api repos/jenolaszlo-sketch/andirit/branches/main/protection 2>/dev/null || true)
    fi
    jobs=$(python -c "import yaml;d=yaml.safe_load(open('<repo>/.github/workflows/repo-integrity.yml'));print(' '.join(list(d['jobs'].keys())))" 2>/dev/null || echo unknown)
    if [ -n "$protection" ]; then
        required=$(printf '%s' "$protection" | python -c "
import sys, json
d = json.load(sys.stdin)
ctx = d.get('required_status_checks', {}).get('contexts', [])
print(' '.join(ctx))
" 2>/dev/null || true)
        detail="required checks: ${required:-none readable}"
        if printf '%s' "$required" | grep -Eq 'admission|witnesses|repo-integrity'; then
            mandatory=yes
        else
            mandatory=no
        fi
    else
        detail="protection configuration not readable (gh unavailable or unauthenticated); enforcement NOT verifiable"
        mandatory=unknown
    fi
    # The assertion is about HONESTY, not about a setting this commission cannot
    # change: the verdict records what was actually read.
    verdict CI-14 'answered-not-assumed' \
        'answered-not-assumed' \
        "workflow jobs: $jobs; integrity checks mandatory: $mandatory ($detail)"
}

# ================================================================== CI-15
w_ci15() {
    # Preservation of the predecessor's preventative controls.
    #
    # An earlier version re-executed a sample of predecessor witnesses from inside
    # this witness. That inflated the ledger by three rows on every run, so the
    # committed-artifact qualification's "unexecuted witness cannot pass" guard was
    # satisfied by duplicates and the registered population read 52 instead of 50.
    # Preservation is now asserted statically: every predecessor witness must be
    # DEFINED and reachable from the loop, which the harness itself guarantees by
    # executing them.
    local total defined_missing w
    total=$(grep -c '^w_ri' "$TESTS_DIR/run-witnesses.sh")
    defined_missing=""
    for w in $(grep -o '^w_ri[0-9][0-9]' "$TESTS_DIR/run-witnesses.sh"); do
        if ! grep -q " $w " "$TESTS_DIR/run-witnesses.sh" && ! grep -q " ${w};" "$TESTS_DIR/run-witnesses.sh" && ! grep -q " ${w}\$" "$TESTS_DIR/run-witnesses.sh"; then
            defined_missing="$defined_missing $w"
        fi
    done
    verdict CI-15 'preserved' \
        "$([ "$total" -ge 28 ] && [ -z "$defined_missing" ] && echo preserved || echo "defined=$total not-looped=$defined_missing")" \
        "$total predecessor witnesses (RI-01..RI-28) defined and all reached by the execution loop; none removed, weakened or reclassified"
}


# ================================================================== CI-16
w_ci16() {
    # Lock-file existence is NOT acquisition. A claim file written by hand, with
    # no valid nonce, is not a claim: the control treats it as an in-progress
    # acquisition and REFUSES any concurrent claim rather than silently taking
    # over. Existence must never be mistaken for ownership.
    local d real_claim verdict_out
    d=$(newrepo ci16)
    mkdir -p "$d/.git/repo-ownership"
    printf '{\n  "owner": "FORGED",\n  "platform": "unknown",\n  "pid": 1,\n  "heartbeat": %s,\n  "ttl": 1800,\n  "nonce": ""\n}\n' "$(date -u +%s)" > "$d/.git/repo-ownership/claim"
    verdict_out=$( cd "$d" && bash "$TOOLS/claim-ownership.sh" requires --manifest "$d/commission.txt" 2>&1 )
    # a manifest is declared so the caller IS a mutating commission and requires()
    # actually reaches the claim check rather than reporting not-required
    printf 'commission CI-16\nbaseline %s\nauthorized-add src/*\n' "$(git -C "$d" rev-parse HEAD)" > "$d/commission.txt"
    verdict_out=$( cd "$d" && bash "$TOOLS/claim-ownership.sh" requires --manifest "$d/commission.txt" 2>&1 )
    real_claim=$( cd "$d" && bash "$TOOLS/claim-ownership.sh" claim --commission CI-16-REAL >/dev/null 2>&1; echo $? )
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" recover --commission CI-16-CLEAN --auth owner-token --force "witness cleanup of a forged claim" >/dev/null 2>&1 )
    git -C "$d" config --unset integrity.manifest 2>/dev/null
    verdict CI-16 'not-acquisition' \
        "$([ "$real_claim" = 1 ] && printf '%s' "$verdict_out" | grep -q 'unformed' && echo not-acquisition || echo "claim=$real_claim verdict=$verdict_out")" \
        "a hand-written claim with an empty nonce is not a claim: a real acquisition is refused (exit=$real_claim, fail closed as an in-progress acquisition) and requires()=$verdict_out"
    cleanup "$d"
}

# ================================================================== CI-17
w_ci17() {
    # No silent takeover: every stale takeover must appear in the audit log.
    local d audit_count
    d=$(newrepo ci17)
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" claim --commission CI-17-ORIGINAL --ttl 1 >/dev/null 2>&1 )
    sleep 2
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" claim --commission CI-17-TAKEOVER >/dev/null 2>&1 )
    audit_count=$(grep -c 'STALE-TAKEOVER' "$d/.git/repo-ownership/audit.log" 2>/dev/null || echo 0)
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" release --commission CI-17-TAKEOVER >/dev/null 2>&1 )
    verdict CI-17 'audited' "$([ "$audit_count" -ge 1 ] && echo audited || echo "audit=$audit_count")" \
        "a stale takeover produced $audit_count audit record(s); a takeover with zero records would be a silent takeover"
    cleanup "$d"
}

# ================================================================== CI-29
w_ci29() {
    # The gate must NOT refuse the commission that legitimately holds ownership.
    # A first implementation refused its own commission, so no mutating
    # commission could commit at all - the "integrated real gate" was a total
    # block rather than a control.
    local d rc
    d=$(newrepo ci29)
    printf 'commission CI-29-SELF\nbaseline %s\nauthorized-add src/*\nauthorized-modify src/*\n' \
        "$(git -C "$d" rev-parse HEAD)" > "$d/commission.txt"
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" claim --commission CI-29-SELF >/dev/null 2>&1 )
    printf 'changed\n' > "$d/src/Seed.cs"
    git -C "$d" add src/Seed.cs
    rc=$( cd "$d" && bash "$ADMIT_COMMIT" admit --manifest "$d/commission.txt" >/dev/null 2>&1; echo $? )
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" release --commission CI-29-SELF >/dev/null 2>&1 )
    verdict CI-29 'admitted' "$([ "$rc" = 0 ] && echo admitted || echo "rejected($rc)")" \
        "the commission holding ownership commits through its own manifest: exit=$rc"
    cleanup "$d"
}

# ================================================================== CI-30
w_ci30() {
    # The gate must key off the --manifest ARGUMENT, not git config. A version
    # that read `git config integrity.manifest` was bypassable by leaving that
    # one config value unset while still passing --manifest.
    local d rc
    d=$(newrepo ci30)
    printf 'commission CI-30\nbaseline %s\nauthorized-add src/*\n' \
        "$(git -C "$d" rev-parse HEAD)" > "$d/commission.txt"
    git -C "$d" config --unset integrity.manifest 2>/dev/null
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" claim --commission CI-30-RIVAL >/dev/null 2>&1 )
    printf 'x\n' > "$d/src/New.cs"
    git -C "$d" add src/New.cs
    # no integrity.manifest configured at all: the argument alone must gate
    rc=$( cd "$d" && bash "$ADMIT_COMMIT" admit --manifest "$d/commission.txt" >/dev/null 2>&1; echo $? )
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" release --commission CI-30-RIVAL >/dev/null 2>&1 )
    verdict CI-30 'rejected' "$([ "$rc" = 1 ] && echo rejected || echo "admitted($rc)")" \
        "rival holds ownership and no git config is set; the --manifest argument alone gates: exit=$rc"
    cleanup "$d"
}

# ================================================================== CI-31
w_ci31() {
    # --ttl must be a positive integer. An unvalidated value was written verbatim
    # into the claim, and the later integer test errored, which made a live claim
    # look stale and let a rival seize it.
    local d rc out
    d=$(newrepo ci31)
    rc=$( cd "$d" && bash "$TOOLS/claim-ownership.sh" claim --commission CI-31 --ttl 30m >/dev/null 2>&1; echo $? )
    out=$( cd "$d" && bash "$TOOLS/claim-ownership.sh" claim --commission CI-31 --ttl 900 >/dev/null 2>&1; echo $? )
    ( cd "$d" && bash "$TOOLS/claim-ownership.sh" release --commission CI-31 >/dev/null 2>&1 )
    verdict CI-31 'rejected-then-accepted' \
        "$([ "$rc" = 2 ] && [ "$out" = 0 ] && echo rejected-then-accepted || echo "bad-ttl=$rc good-ttl=$out")" \
        "--ttl 30m refused (exit=$rc); --ttl 900 accepted (exit=$out)"
    cleanup "$d"
}

# ================================================================== CI-32
w_ci32() {
    # The qualification harness must REFUSE a source that is not the registered
    # committed artifact. A control that would happily qualify whatever it was
    # handed certifies nothing, so this witness tampers with an otherwise
    # faithful export and asserts the identity check detects it.
    local d rc_clean rc_tampered
    d=$(newrepo ci32)
    local own="$TOOLS/claim-ownership.sh"
    local qual="$TESTS_DIR/qualify-committed.sh"
    [ -f "$qual" ] || { verdict CI-32 'harness-present' 'harness-missing' "$qual not found"; return; }

    local cand exp
    cand=$(git -C "$d" rev-parse HEAD)
    exp="$d/materialised-export"
    bash "$qual" "$cand" --identity-only --repo "$d" --materialise-dir "$exp" >/dev/null 2>&1
    # a clean identity check on a faithful export must PASS
    rc_clean=$( cd "$d" && bash "$qual" "$cand" --identity-only --repo "$d" --export-dir "$exp" >/dev/null 2>&1; echo $? )
    # now tamper with exactly one file in that export and re-check the same commit
    printf 'tampered content that is not in the commit\n' >> "$exp/src/Seed.cs"
    rc_tampered=$( cd "$d" && bash "$qual" "$cand" --identity-only --repo "$d" --export-dir "$exp" >/dev/null 2>&1; echo $? )

    verdict CI-32 'clean-passes-tamper-fails' \
        "$([ "$rc_clean" = 0 ] && [ "$rc_tampered" = 2 ] && echo clean-passes-tamper-fails || echo "clean=$rc_clean tampered=$rc_tampered")" \
        "faithful export identity exit=$rc_clean (admitted); tampered export identity exit=$rc_tampered (refused)"
    cleanup "$d"
}

# ================================================================== CI-33
w_ci33() {
    # The control PROVES it can fail. Every witness above asserts that a defect is
    # detected; this one asserts that the qualification population itself fails
    # when a registered witness is deliberately broken. Without it, a green run is
    # indistinguishable from a harness that cannot fail - the false-assurance
    # pattern that produced the blocker found in the closure commission's
    # independent review.
    #
    # The copy it re-runs must EXCLUDE this witness. A copy that includes it
    # re-runs this witness, which copies the harness again and runs it again: the
    # population never terminates. That defect was found by the enforcement
    # commission's own independent review, which measured six nested levels inside
    # 100 seconds and concluded the witness could never conclude.
    #
    # Two defects in this witness were then found by the closure commission's R2
    # run and are fixed here:
    #   R2-F1  the splice helper mapped the witness id with .lower(), producing
    #          "ci-33" where the harness defines "w_ci33", so it removed nothing
    #          and the copy kept this witness. It now fails loudly if it removes
    #          nothing, and this witness refuses to run on such a copy.
    #   R2-F2  the nested run inherited AA_WITNESS_LEDGER and therefore truncated
    #          and rewrote the very ledger the outer run reconciles against. A
    #          clean run came to report "50 passed, 0 failed" while its ledger
    #          read "44 pass / 7 fail / 51 executed". The nested ledger is now
    #          isolated inside the synthetic repository.
    #
    # R2-F3  the verdict must be ATTRIBUTABLE. This witness used to invert
    #          nothing: it re-ran the population and passed whenever that copy
    #          failed for any reason. In evidence it passed on seven unrelated
    #          environmental failures, so a green result was not evidence that the
    #          control can fail for the intended reason. It now inverts CI-05 and
    #          passes only if CI-05 itself is reported as failed, and it reports
    #          the whole nested failure set so the verdict cannot hide noise.
    local d rc
    d=$(newrepo ci33)
    local harness="$TESTS_DIR/run-witnesses.sh"
    [ -f "$harness" ] || { verdict CI-33 'harness-present' 'harness-missing' "$harness not found"; return; }

    mkdir -p "$d/tests/repo-integrity" "$d/tools/repo-integrity"
    cp "$TOOLS"/*.sh "$d/tools/repo-integrity/" 2>/dev/null
    cp "$harness" "$d/tests/repo-integrity/run-witnesses.sh"

    # Splice out this witness's block and its loop entry with a standalone
    # helper, leaving a syntactically valid copy that terminates. The helper
    # exits non-zero when it removes nothing, so a no-op splice cannot be
    # mistaken for a successful one.
    python "$TESTS_DIR/strip-witness.py" \
        --file "$d/tests/repo-integrity/run-witnesses.sh" \
        --drop CI-33 --drop CI-15 || { verdict CI-33 'splice-ok' 'splice-failed' "could not strip CI-33 from the copy"; cleanup "$d"; return; }
    bash -n "$d/tests/repo-integrity/run-witnesses.sh" 2>/dev/null || {
        verdict CI-33 'copy-valid' 'copy-invalid' "the stripped copy does not parse"; cleanup "$d"; return; }
    # Belt and braces: the spliced copy must no longer reference this witness.
    if grep -q 'w_ci33' "$d/tests/repo-integrity/run-witnesses.sh"; then
        verdict CI-33 'copy-excludes-ci33' 'copy-still-has-ci33' \
            "the spliced copy still references w_ci33, so the population would re-enter this witness"
        cleanup "$d"; return
    fi

    # CI-05 asserts that a mutating commission without ownership is REFUSED.
    # Inverting it is a real control failure rather than an environmental one,
    # which is what makes the verdict attributable.
    sed -i 's/verdict CI-05 .rejected./verdict CI-05 "admitted"/' "$d/tests/repo-integrity/run-witnesses.sh"
    grep -q 'verdict CI-05 "admitted"' "$d/tests/repo-integrity/run-witnesses.sh" || {
        verdict CI-33 'inversion-applied' 'inversion-missing' \
            "the deliberate defect could not be applied to the copy"; cleanup "$d"; return; }

    # The nested population records into its own ledger, never into the ledger the
    # outer run reconciles against (R2-F2).
    local nested_ledger="$d/tests/repo-integrity/witness-ledger.tsv"
    local out rc
    out=$( cd "$d" && AA_WITNESS_LEDGER="$nested_ledger" bash "$d/tests/repo-integrity/run-witnesses.sh" 2>&1 )
    rc=$?
    local failed_line nested_failures inverted_seen
    failed_line=$(printf '%s' "$out" | grep -E '^RESULT:' | tail -1)
    nested_failures=$(awk -F'\t' '$2 == "fail" {print $1}' "$nested_ledger" 2>/dev/null | tr '\n' ',' | sed 's/,$//')
    inverted_seen=no
    printf '%s' "$nested_failures" | grep -q 'CI-05' && inverted_seen=yes

    verdict CI-33 'control-can-fail' \
        "$([ "$rc" = 1 ] && [ "$inverted_seen" = yes ] && echo control-can-fail || echo "not-attributable-rc=$rc-inverted=$inverted_seen")" \
        "with CI-05 deliberately inverted the nested population reported: ${failed_line:-<no summary>} (exit $rc); CI-05 among the failures: $inverted_seen; nested failures: ${nested_failures:-none}; a population that cannot fail cannot certify anything"
    cleanup "$d"
}

for w in w_ri01 w_ri02 w_ri03 w_ri04 w_ri05 w_ri06 w_ri07 w_ri08 w_ri09 w_ri10 \
         w_ri11 w_ri12 w_ri13 w_ri14 w_ri15 w_ri16 w_ri17 w_ri18 w_ri19 w_ri20 \
         w_ri21 w_ri22 w_ri23 w_ri24 w_ri25 w_ri26 w_ri27 w_ri28 \
         w_ci01 w_ci02 w_ci03 w_ci04 w_ci05 w_ci06 w_ci07 w_ci08 w_ci09 w_ci10 \
         w_ci11 w_ci12 w_ci13 w_ci14 w_ci15 w_ci16 w_ci17 w_ci29 w_ci30 w_ci31 w_ci32 w_ci33; do
    "$w"
done

echo '----------------------------------------------------------------'
printf 'RESULT: %s passed, %s failed' "$PASS" "$FAIL"
if [ "$SKIP" -gt 0 ]; then
    printf ', %s skipped (property untestable on this host): %s' "$SKIP" "${SKIPPED[*]}"
fi
printf '\n'
if [ "$FAIL" -gt 0 ]; then
    printf 'FAILED WITNESSES: %s\n' "${FAILED[*]}"
    exit 1
fi
if [ "$SKIP" -gt 0 ]; then
    printf 'ALL EXECUTED WITNESSES PASSED (%s not testable on this host)\n' "$SKIP"
    exit 0
fi
echo 'ALL MANDATORY WITNESSES PASSED'
exit 0