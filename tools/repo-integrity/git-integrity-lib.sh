#!/usr/bin/env bash
# git-integrity-lib.sh - shared primitives for Andirit's repository integrity
# controls. Sourced by admit-staged.sh, admit-commit.sh and admit-publication.sh.
#
# Exit-code contract (all controls):
#   0  admitted (may carry warnings)
#   1  REJECTED - a rule was violated
#   2  CONTROL ERROR - the control itself could not run (manifest missing or
#      malformed, unexpected git state). Fail closed: never admit on error.
#
# Nothing in this library writes to the index, the working tree or any ref.
# Every operation is read-only.

GI_VERSION=1
GI_EMPTY_TREE=4b825dc642cb6eb9a060e54bf8d69288fbee4904
GI_WARNINGS=0

# ---------------------------------------------------------------- diagnostics
gi_fatal() { printf 'FATAL: %s\n' "$*" >&2; exit 2; }
gi_warn()  { printf '  WARNING: %s\n' "$*" >&2; GI_WARNINGS=$((GI_WARNINGS + 1)); }

# ---------------------------------------------------------------- glob -> regex
# Documented pattern semantics: '*' matches any run of characters including '/',
# '?' matches exactly one character, everything else is literal. 'tools/**' and
# 'tools/*' therefore behave identically by design - there is no separate '**'
# token to misuse.
gi_glob_to_regex() {
    printf '%s' "$1" | sed -e 's/[][\\.^$()+{}|]/\\&/g' -e 's/\*/.*/g' -e 's/\?/./g'
}

gi_path_matches() {
    # $1 = repository-relative path, $2 = pattern
    local re
    re=$(gi_glob_to_regex "$2")
    printf '%s' "$1" | grep -Eq "^${re}$"
}

gi_any_match() {
    # $1 = path, remaining args = patterns. Returns 0 if any pattern matches.
    local p="$1"; shift
    local pat
    for pat in "$@"; do
        [ -n "$pat" ] || continue
        if gi_path_matches "$p" "$pat"; then return 0; fi
    done
    return 1
}

# ---------------------------------------------------------------- manifest
# The manifest grammar is deliberately line-based and strictly validated, so
# the control needs no JSON dependency and a malformed manifest is always
# detectable:
#
#   commission <non-empty id>
#   baseline <full 40-hex commit sha>
#   authorized-add <pattern>
#   authorized-modify <pattern>
#   authorized-delete <pattern>
#   protected <pattern>
#   allow-whitespace <pattern>
#   limit-files <positive integer>
#   limit-bytes <positive integer>
#   forbidden-ext <space separated extensions>
#   forbidden-name <space separated patterns>
#
# Unknown keys, empty values, duplicate single-valued keys and missing
# required keys are control errors (exit 2), never admissions.

gi_load_manifest() {
    local mf="$1"
    [ -n "$mf" ] || gi_fatal "no admission manifest supplied"
    [ -f "$mf" ] || gi_fatal "admission manifest not found: $mf"
    [ -r "$mf" ] || gi_fatal "admission manifest not readable: $mf"

    GI_COMMISSION=""; GI_BASELINE=""
    GI_LIMIT_FILES=""; GI_LIMIT_BYTES=""
    GI_STRICT_SCOPE=yes
    GI_ADD=(); GI_MODIFY=(); GI_DELETE=(); GI_PROTECTED=(); GI_ALLOW_WS=()
    GI_FORBIDDEN_EXT=(); GI_FORBIDDEN_NAME=()
    local lineno=0 line key value

    while IFS= read -r line || [ -n "$line" ]; do
        lineno=$((lineno + 1))
        case "$line" in
            ''|\#*) continue ;;
        esac
        case "$line" in
            *' '*) ;;
            *) gi_fatal "manifest line $lineno has no key/value separator: '$line'" ;;
        esac
        key="${line%% *}"
        value="${line#* }"
        [ -n "$value" ] || gi_fatal "manifest line $lineno has an empty value: '$line'"
        case "$value" in
            ' '*) gi_fatal "manifest line $lineno has a blank-prefixed value: '$line'" ;;
        esac
        case "$key" in
            commission)
                [ -z "$GI_COMMISSION" ] || gi_fatal "duplicate 'commission' key at line $lineno"
                GI_COMMISSION="$value" ;;
            baseline)
                [ -z "$GI_BASELINE" ] || gi_fatal "duplicate 'baseline' key at line $lineno"
                GI_BASELINE="$value" ;;
            limit-files)
                [ -z "$GI_LIMIT_FILES" ] || gi_fatal "duplicate 'limit-files' key at line $lineno"
                GI_LIMIT_FILES="$value" ;;
            limit-bytes)
                [ -z "$GI_LIMIT_BYTES" ] || gi_fatal "duplicate 'limit-bytes' key at line $lineno"
                GI_LIMIT_BYTES="$value" ;;
            authorized-add)    GI_ADD+=("$value") ;;
            authorized-modify) GI_MODIFY+=("$value") ;;
            authorized-delete) GI_DELETE+=("$value") ;;
            protected)         GI_PROTECTED+=("$value") ;;
            allow-whitespace) GI_ALLOW_WS+=("$value") ;;
            forbidden-ext)     read -r -a GI_FORBIDDEN_EXT <<< "$value" ;;
            forbidden-name)    read -r -a GI_FORBIDDEN_NAME <<< "$value" ;;
            *) gi_fatal "unknown manifest key at line $lineno: '$key'" ;;
        esac
    done < "$mf"

    [ -n "$GI_COMMISSION" ] || gi_fatal "manifest is missing the required 'commission' key"
    [ -n "$GI_BASELINE" ]  || gi_fatal "manifest is missing the required 'baseline' key"
    [ ${#GI_BASELINE} -eq 40 ] || gi_fatal "manifest 'baseline' must be a full 40-character sha, got: $GI_BASELINE"
    case "$GI_BASELINE" in
        *[!0-9a-f]*) gi_fatal "manifest 'baseline' must be lowercase hexadecimal: $GI_BASELINE" ;;
    esac
    if [ -n "$GI_LIMIT_FILES" ]; then
        case "$GI_LIMIT_FILES" in
            *[!0-9]*|0) gi_fatal "manifest 'limit-files' must be a positive integer, got: $GI_LIMIT_FILES" ;;
        esac
    fi
    if [ -n "$GI_LIMIT_BYTES" ]; then
        case "$GI_LIMIT_BYTES" in
            *[!0-9]*|0) gi_fatal "manifest 'limit-bytes' must be a positive integer, got: $GI_LIMIT_BYTES" ;;
        esac
    fi
}

# The default policy runs when no commission manifest is configured. It is
# deliberately narrow: it protects the two owner asset populations that caused
# the 2026-12-14 incident, forbids credential-shaped artifacts, and refuses
# abnormally large staged populations.
gi_load_default_policy() {
    GI_COMMISSION="default-policy"
    GI_BASELINE="0000000000000000000000000000000000000000"
    GI_LIMIT_FILES=25
    GI_LIMIT_BYTES=5000000
    GI_STRICT_SCOPE=no
    GI_ADD=(); GI_MODIFY=(); GI_DELETE=(); GI_ALLOW_WS=()
    GI_PROTECTED=("fixtures/*" "scratch-cc/*")
    GI_FORBIDDEN_EXT=(.pfx .p12 .key .pem .crt .cer .der .jks .keystore .ppk .kdbx .asc .p8 .ovpn .env)
    GI_FORBIDDEN_NAME=('*secret*' '*token*' '*credential*' '*password*' 'id_rsa*' 'id_ed25519*' '*.env' '.netrc' '.npmrc' '.pypirc')
}

# ---------------------------------------------------------------- classification
gi_basename() { printf '%s' "${1##*/}"; }

gi_extension() {
    local b; b=$(gi_basename "$1")
    case "$b" in
        *.*) printf '%s' ".${b##*.}" ;;
        *)   printf '' ;;
    esac
}

gi_classify_operation() {
    # $1 = status letter (A, M, D, R, C), $2 = path (new path for renames)
    # Echoes one of: admitted / deletion-reported / protected / forbidden-ext /
    #                forbidden-name / unauthorized-scope
    #
    # Protected paths, forbidden extensions and forbidden names are ALWAYS
    # rejections, in both strict and default mode. Exact scope (authorized-add
    # / -modify / -delete) and the line-ending rule apply only when a commission
    # manifest configured strict mode, so the everyday default policy stays
    # proportionate and does not obstruct ordinary work.
    local st="$1" path="$2"

    if gi_any_match "$path" "${GI_PROTECTED[@]}"; then echo protected; return; fi

    local ext name
    ext=$(gi_extension "$path")
    if [ -n "$ext" ] && gi_any_match "$ext" "${GI_FORBIDDEN_EXT[@]}"; then echo forbidden-ext; return; fi
    name=$(gi_basename "$path")
    if gi_any_match "$name" "${GI_FORBIDDEN_NAME[@]}"; then echo forbidden-name; return; fi

    case "$st" in
        D)
            if [ "$GI_STRICT_SCOPE" = no ]; then echo deletion-reported; return; fi
            if gi_any_match "$path" "${GI_DELETE[@]}"; then echo admitted; else echo unauthorized-scope; fi ;;
        *)
            if [ "$GI_STRICT_SCOPE" = no ]; then echo admitted; return; fi
            case "$st" in
                A) if gi_any_match "$path" "${GI_ADD[@]}"; then echo admitted; else echo unauthorized-scope; fi ;;
                M) if gi_any_match "$path" "${GI_MODIFY[@]}" || gi_any_match "$path" "${GI_ADD[@]}"; then echo admitted; else echo unauthorized-scope; fi ;;
                R) if gi_any_match "$path" "${GI_ADD[@]}"; then echo admitted; else echo unauthorized-scope; fi ;;
                C) if gi_any_match "$path" "${GI_ADD[@]}"; then echo admitted; else echo unauthorized-scope; fi ;;
                *) echo unauthorized-scope ;;
            esac ;;
    esac
}

# ---------------------------------------------------------------- record intake
# Reads NUL-delimited name-status records from stdin and classifies each.
# Record form: "status<TAB>path" or, for renames/copies,
# "status<TAB>old<TAB>new".
gi_consume_name_status() {
    # Reads git's NUL-delimited name-status token stream from stdin.
    # Token layout: <status> NUL <path> NUL, and for renames/copies
    # <status> NUL <old> NUL <new> NUL. Each token is a separate NUL-terminated
    # field - there is no TAB separator in -z output. Reading token-by-token is
    # what makes filenames containing spaces and non-ASCII characters safe.
    local st p1 p2 cls
    GI_REJECTED=0
    GI_ENTRY_COUNT=0
    while IFS= read -r -d '' st; do
        case "$st" in
            R*|C*)
                IFS= read -r -d '' p1 || p1=''
                IFS= read -r -d '' p2 || p2=''
                GI_ENTRY_COUNT=$((GI_ENTRY_COUNT + 1))
                cls=$(gi_classify_operation "M" "$p1")
                gi_apply_classification "$cls" "$st $p1 -> $p2 ($p1)"
                cls=$(gi_classify_operation "${st:0:1}" "$p2")
                gi_apply_classification "$cls" "$st $p1 -> $p2 ($p2)"
                ;;
            *)
                IFS= read -r -d '' p1 || p1=''
                [ -n "$p1" ] || continue
                GI_ENTRY_COUNT=$((GI_ENTRY_COUNT + 1))
                cls=$(gi_classify_operation "${st:0:1}" "$p1")
                gi_apply_classification "$cls" "$st $p1"
                ;;
        esac
    done
    return 0
}

gi_apply_classification() {
    # $1 = classification, $2 = description
    case "$1" in
        admitted) ;;
        deletion-reported) gi_warn "deletion reported (not authorized in default mode): $2" ;;
        *) gi_reject "$2 : $1" ;;
    esac
}

gi_reject() {
    GI_REJECTED=1
    printf '  REJECT %s\n' "$1"
}

# A staged change that vanishes under --ignore-all-space is a line-ending or BOM
# change. Such a change is never admitted silently: it is detected, classified
# and rejected unless the manifest explicitly allows it.
#
# The comparison is a SET DIFFERENCE: files present in the full staged diff but
# absent from the whitespace-insensitive diff are the ones whose only change is
# whitespace. Callers must set GI_STAGED_ALL and GI_STAGED_NONWS first.
gi_in_list() {
    printf '%s\n' "$2" | grep -Fxq -- "$1"
}

gi_is_whitespace_only() {
    # $1 = path ; true when the staged change is line-ending/BOM only
    gi_in_list "$1" "$GI_STAGED_ALL" || return 1
    ! gi_in_list "$1" "$GI_STAGED_NONWS"
}

gi_check_whitespace_only() {
    local f
    while IFS= read -r f; do
        [ -n "$f" ] || continue
        gi_is_whitespace_only "$f" || continue
        if gi_any_match "$f" "${GI_ALLOW_WS[@]}"; then
            gi_warn "line-ending-only change admitted by manifest allowance: $f"
        elif [ "$GI_STRICT_SCOPE" = no ]; then
            gi_warn "line-ending-only staged change detected and reported (default policy): $f"
        else
            gi_reject "unexpected line-ending-only staged change (not allowed by manifest): $f"
        fi
    done < <(printf '%s\n' "$GI_STAGED_ALL")
}

gi_check_limits() {
    if [ -n "$GI_LIMIT_FILES" ] && [ "$GI_ENTRY_COUNT" -gt "$GI_LIMIT_FILES" ]; then
        gi_reject "staged population of $GI_ENTRY_COUNT files exceeds the admitted maximum of $GI_LIMIT_FILES"
    fi
}

# ---------------------------------------------------------------- git helpers
gi_repo_root() {
    git rev-parse --show-toplevel 2>/dev/null || gi_fatal "not inside a git repository"
}

# Prints the NUL-delimited name-status stream for the staged (index vs HEAD)
# state, tolerating a repository with no commits yet.
gi_staged_name_status() {
    if git rev-parse --verify -q HEAD >/dev/null 2>&1; then
        git diff --cached --name-status -z
    else
        git diff --cached "$GI_EMPTY_TREE" --name-status -z
    fi
}

gi_committed_name_status() {
    # $1 = commit revision
    git show --name-status -z --format= "$1" 2>/dev/null || gi_fatal "cannot read commit: $1"
}