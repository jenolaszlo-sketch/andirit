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

TESTS_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]:-$0}")" && pwd)
TOOLS="$TESTS_DIR/../../tools/repo-integrity"
ADMIT_STAGED="$TOOLS/admit-staged.sh"
ADMIT_COMMIT="$TOOLS/admit-commit.sh"
ADMIT_PUB="$TOOLS/admit-publication.sh"

[ -f "$ADMIT_STAGED" ] || { echo "FATAL: $ADMIT_STAGED not found"; exit 2; }

EVIDENCE="${AA_WITNESS_EVIDENCE:-$TESTS_DIR/witness-evidence.txt}"
: > "$EVIDENCE"

PASS=0
FAIL=0
declare -a FAILED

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

record() {
    # $1 id, $2 expected, $3 actual, $4 detail
    printf 'WITNESS %s\n  expected: %s\n  actual:   %s\n  evidence: %s\n' "$1" "$2" "$3" "$4" >> "$EVIDENCE"
}

verdict() {
    # $1 id, $2 expected, $3 actual, $4 detail ; 0 = pass
    local id="$1" expected="$2" actual="$3" detail="$4"
    record "$id" "$expected" "$actual" "$detail"
    if [ "$actual" = "$expected" ]; then
        PASS=$((PASS + 1))
        printf '  PASS  %s\n' "$id"
    else
        FAIL=$((FAIL + 1))
        FAILED+=("$id")
        printf '  FAIL  %s (expected %s, got %s)\n' "$id" "$expected" "$actual"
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

for w in w_ri01 w_ri02 w_ri03 w_ri04 w_ri05 w_ri06 w_ri07 w_ri08 w_ri09 w_ri10 \
         w_ri11 w_ri12 w_ri13 w_ri14 w_ri15 w_ri16 w_ri17 w_ri18 w_ri19 w_ri20 \
         w_ri21 w_ri22 w_ri23 w_ri24 w_ri25 w_ri26 w_ri27 w_ri28; do
    "$w"
done

echo '----------------------------------------------------------------'
printf 'RESULT: %s passed, %s failed\n' "$PASS" "$FAIL"
if [ "$FAIL" -gt 0 ]; then
    printf 'FAILED WITNESSES: %s\n' "${FAILED[*]}"
    exit 1
fi
echo 'ALL MANDATORY WITNESSES PASSED'
exit 0