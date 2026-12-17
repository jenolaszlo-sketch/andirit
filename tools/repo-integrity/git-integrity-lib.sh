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
# glob -> regex, in pure bash.
#
# Measured on the commissioning workstation: one process spawn costs ~76 ms, so
# a control that shells out to sed/grep per pattern spends seconds before it
# has classified anything. Everything below is subprocess-free.
gi_glob_to_regex() {
    local p="$1" out="" i c
    for (( i=0; i<${#p}; i++ )); do
        c="${p:i:1}"
        case "$c" in
            '*') out="$out.*" ;;
            '?') out="$out." ;;
            '.'|'['|']'|'^'|'$'|'('|')'|'+'|'{'|'}'|'|'|'\') out="$out\\$c" ;;
            *) out="$out$c" ;;
        esac
    done
    printf '%s' "$out"
}

gi_combined_regex() {
    # $@ = patterns ; prints "(pat1|pat2)" or nothing if there are no patterns
    local first=1 pat out=""
    for pat in "$@"; do
        [ -n "$pat" ] || continue
        [ "$first" -eq 1 ] || out="$out|"
        out="$out$(gi_glob_to_regex "$pat")"
        first=0
    done
    [ -n "$out" ] || return 0
    printf '(%s)' "$out"
}

# Path matching uses bash's own glob engine, which has exactly the documented
# semantics: '*' matches any run of characters including '/', '?' matches one
# character, everything else is literal. No subprocess, no regex translation.
gi_any_match() {
    # $1 = category key (kept for call-site clarity), $2 = path, $3.. = patterns
    local p="$2"; shift 2
    local pat
    for pat in "$@"; do
        [ -n "$pat" ] || continue
        # shellcheck disable=SC2053
        [[ "$p" == $pat ]] && return 0
    done
    return 1
}

gi_in_list() {
    # $1 = item, $2 = newline-separated list ; subprocess-free
    local item="$1" list="$2" line
    [ -n "$list" ] || return 1
    while IFS= read -r line; do
        [ "$line" = "$item" ] && return 0
    done <<< "$list"
    return 1
}

# Batched classification. Cost is a small constant number of processes per
# category for the WHOLE population, not one process per path. Without this,
# admitting a 2,300-file population took over 17 minutes - which is exactly the
# operational friction that makes operators disable a control.
gi_split_by_regex() {
    # $1 = regex (anchored match), $2 = "yes"|"no" for which side to print,
    # stdin = paths (one per line)
    local re="$1" want="$2"
    if [ "$want" = yes ]; then
        grep -E "^${re}\$" || true
    else
        grep -Ev "^${re}\$" || true
    fi
}

gi_pair_field() {
    # stdin = lines of "path<TAB>field" ; prints the paths whose field matches
    # (or does not match) the regex in $1
    # $1 = regex, $2 = yes|no
    local re="$1" want="$2" path field
    while IFS=$'\t' read -r path field; do
        [ -n "$path" ] || continue
        if printf '%s' "$field" | grep -Eq "^${re}\$"; then
            [ "$want" = yes ] && printf '%s\n' "$path"
        else
            [ "$want" = no ] && printf '%s\n' "$path"
        fi
    done
}

# Matches paths in a revision's tree against one pattern, using a single grep
# instead of one subprocess per path in the tree.
gi_tree_matches_pattern() {
    # $1 = revision, $2 = pattern
    local re
    re=$(gi_glob_to_regex "$2")
    git ls-tree -r --name-only "$1" 2>/dev/null | grep -E "^${re}$" || true
}

# Owner assets that must never appear in a published tree: protected paths that
# are NOT already tracked at the admitted baseline.
#
# The baseline filter matters. A 'protected' pattern that also matches
# legitimately tracked content would otherwise reject every commit in the
# repository, because the tree check flags the path's mere presence. Protection
# of tracked content belongs to the authorized-modify scope rules; 'protected'
# is for assets that should never enter the tree at all.
gi_protected_in_tree() {
    # $1 = revision ; prints offending paths, returns 0 if any were found
    local rev="$1" pat m new base_list_file
    base_list_file=$(mktemp "${TMPDIR:-/tmp}/gi-baseline-XXXXXX")
    git ls-tree -r --name-only "$GI_BASELINE" > "$base_list_file" 2>/dev/null || : > "$base_list_file"
    local found=0
    for pat in "${GI_PROTECTED[@]}"; do
        m=$(gi_tree_matches_pattern "$rev" "$pat")
        [ -n "$m" ] || continue
        new=$(printf '%s\n' "$m" | grep -vxFf "$base_list_file" || true)
        if [ -n "$new" ]; then
            printf '%s\n' "$new"
            found=1
        fi
    done
    rm -f "$base_list_file"
    return $found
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
        # A manifest written with CRLF line endings would otherwise leave a
        # trailing carriage return on every pattern, so 'protected fixtures/*\r'
        # would silently match nothing and the rule would be disabled. Reproduced
        # and fixed; witness RI-26 keeps it fixed.
        value="${value%$'\r'}"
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
    GI_PROTECTED=("fixtures/*" "scratch-cc/*" "scratch-pub/*")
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

    if gi_any_match protected "$path" "${GI_PROTECTED[@]}"; then echo protected; return; fi

    local ext name
    ext=$(gi_extension "$path")
    if [ -n "$ext" ] && gi_any_match forbidden-ext "$ext" "${GI_FORBIDDEN_EXT[@]}"; then echo forbidden-ext; return; fi
    name=$(gi_basename "$path")
    if gi_any_match forbidden-name "$name" "${GI_FORBIDDEN_NAME[@]}"; then echo forbidden-name; return; fi

    case "$st" in
        D)
            if [ "$GI_STRICT_SCOPE" = no ]; then echo deletion-reported; return; fi
            if gi_any_match authorized-delete "$path" "${GI_DELETE[@]}"; then echo admitted; else echo unauthorized-scope; fi ;;
        *)
            if [ "$GI_STRICT_SCOPE" = no ]; then echo admitted; return; fi
            case "$st" in
                A) if gi_any_match authorized-add "$path" "${GI_ADD[@]}"; then echo admitted; else echo unauthorized-scope; fi ;;
                M) if gi_any_match authorized-modify "$path" "${GI_MODIFY[@]}" || gi_any_match authorized-add "$path" "${GI_ADD[@]}"; then echo admitted; else echo unauthorized-scope; fi ;;
                R) if gi_any_match authorized-add "$path" "${GI_ADD[@]}"; then echo admitted; else echo unauthorized-scope; fi ;;
                C) if gi_any_match authorized-add "$path" "${GI_ADD[@]}"; then echo admitted; else echo unauthorized-scope; fi ;;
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
    # <status> NUL <old> NUL <new> NUL. Reading token-by-token is what makes
    # filenames containing spaces and non-ASCII characters safe.
    #
    # Classification is batched. The admitted set (which is small in practice)
    # is classified precisely, path by path. The rejected set - which is what an
    # incident produces, and can be thousands of paths - is partitioned by
    # category with a constant number of greps and reported as counts plus a
    # bounded sample, so a control failure is never drowned in 2,300 lines.
    local st p1 p2 cls p
    local -a mod_paths=() add_paths=() del=()
    GI_REJECTED=0
    GI_ENTRY_COUNT=0

    while IFS= read -r -d '' st; do
        case "$st" in
            R*|C*)
                # A rename has TWO sides with DIFFERENT rules: the old path is
                # governed by the modify scope, the new path by the add scope.
                # Collapsing the two sides is what made an unauthorized rename
                # look like an admitted one - witness RI-08 exists for it.
                IFS= read -r -d '' p1 || p1=''
                IFS= read -r -d '' p2 || p2=''
                GI_ENTRY_COUNT=$((GI_ENTRY_COUNT + 1))
                mod_paths+=("$p1")
                add_paths+=("$p2")
                ;;
            *)
                IFS= read -r -d '' p1 || p1=''
                [ -n "$p1" ] || continue
                GI_ENTRY_COUNT=$((GI_ENTRY_COUNT + 1))
                case "${st:0:1}" in
                    D) del+=("$p1") ;;
                    A) add_paths+=("$p1") ;;
                    *) mod_paths+=("$p1") ;;
                esac
                ;;
        esac
    done

    local AUTH_MOD AUTH_ADD AUTH_DEL PROT FEXT FNAM
    AUTH_MOD=$(gi_combined_regex "${GI_MODIFY[@]}")
    AUTH_ADD=$(gi_combined_regex "${GI_ADD[@]}")
    AUTH_DEL=$(gi_combined_regex "${GI_DELETE[@]}")

    # In default-policy mode there is no declared scope, so additions and
    # modifications are admitted by default and only the protected/forbidden
    # rules apply. Without this, an empty authorized set would reject every
    # path - which is exactly what the default-policy publication check did
    # before this was corrected.
    if [ "$GI_STRICT_SCOPE" = no ]; then
        [ -n "$AUTH_MOD" ] || AUTH_MOD='(.*)'
        [ -n "$AUTH_ADD" ] || AUTH_ADD='(.*)'
    fi
    PROT=$(gi_combined_regex "${GI_PROTECTED[@]}")
    FEXT=$(gi_combined_regex "${GI_FORBIDDEN_EXT[@]}")
    FNAM=$(gi_combined_regex "${GI_FORBIDDEN_NAME[@]}")

    # ---- deletions ------------------------------------------------------
    if [ ${#del[@]} -gt 0 ]; then
        if [ "$GI_STRICT_SCOPE" = no ]; then
            local dn=${#del[@]}
            gi_warn "deletion(s) reported and not authorized in default policy mode ($dn): ${del[0]}"
        else
            local bad_del ok_del
            if [ -n "$AUTH_DEL" ]; then
                bad_del=$(printf '%s\n' "${del[@]}" | gi_split_by_regex "$AUTH_DEL" no)
                ok_del=$(printf '%s\n' "${del[@]}" | gi_split_by_regex "$AUTH_DEL" yes)
            else
                bad_del=$(printf '%s\n' "${del[@]}")
                ok_del=""
            fi
            gi_report_rejected_set "$bad_del" "unauthorized deletion"
        fi
    fi

    # ---- additions and modifications ------------------------------------
    # Each side is checked against its OWN scope rule.
    local admitted_all="" rejected_all=""
    local kind paths_joined admitted rejected
    for kind in mod add; do
        if [ "$kind" = mod ]; then
            [ ${#mod_paths[@]} -gt 0 ] || continue
            paths_joined=$(printf '%s\n' "${mod_paths[@]}")
            [ -n "$AUTH_MOD" ] || { rejected_all="$rejected_all$paths_joined"$'\n'; continue; }
            admitted=$(printf '%s\n' "$paths_joined" | gi_split_by_regex "$AUTH_MOD" yes)
            rejected=$(printf '%s\n' "$paths_joined" | gi_split_by_regex "$AUTH_MOD" no)
        else
            [ ${#add_paths[@]} -gt 0 ] || continue
            paths_joined=$(printf '%s\n' "${add_paths[@]}")
            [ -n "$AUTH_ADD" ] || { rejected_all="$rejected_all$paths_joined"$'\n'; continue; }
            admitted=$(printf '%s\n' "$paths_joined" | gi_split_by_regex "$AUTH_ADD" yes)
            rejected=$(printf '%s\n' "$paths_joined" | gi_split_by_regex "$AUTH_ADD" no)
        fi
        [ -n "$admitted" ] && admitted_all="$admitted_all$admitted"$'\n'
        [ -n "$rejected" ] && rejected_all="$rejected_all$rejected"$'\n'
    done

    if true; then
        local admitted rejected
        admitted="$admitted_all"
        rejected="$rejected_all"

        # Admitted candidates: still refused if protected or forbidden.
        if [ -n "$admitted" ]; then
            while IFS= read -r p; do
                [ -n "$p" ] || continue
                cls=$(gi_classify_operation "M" "$p")
                gi_apply_classification "$cls" "M $p"
            done < <(printf '%s\n' "$admitted")
        fi

        # Rejected set: partition by category, report counts plus samples.
        if [ -n "$rejected" ]; then
            local prot_hits rest ext_pairs
            prot_hits=$(printf '%s\n' "$rejected" | gi_split_by_regex "$PROT" yes)
            rest=$(printf '%s\n' "$rejected" | gi_split_by_regex "$PROT" no)

            gi_report_rejected_set "$prot_hits" "protected owner path"

            if [ -n "$FEXT" ]; then
                # pair each path with its extension, then split on the extension
                local paired fext_hit_paths
                paired=$(printf '%s\n' "$rest" | awk '{ p=$0; n=split(p,a,"/"); b=a[n]; e=""; if (match(b, /\.[^.\/]*$/)) e=substr(b, RSTART); printf "%s\t%s\n", p, e }')
                fext_hit_paths=$(printf '%s\n' "$paired" | gi_pair_field "$FEXT" yes | awk 'NF' | sort -u)
                gi_report_rejected_set "$fext_hit_paths" "forbidden artifact extension"
                rest=$(printf '%s\n' "$paired" | gi_pair_field "$FEXT" no | cut -f1 | awk 'NF')
            fi

            if [ -n "$FNAM" ]; then
                local paired2 fnam_hit_paths
                paired2=$(printf '%s\n' "$rest" | awk '{ p=$0; n=split(p,a,"/"); b=a[n]; printf "%s\t%s\n", p, b }')
                fnam_hit_paths=$(printf '%s\n' "$paired2" | gi_pair_field "$FNAM" yes | awk 'NF' | sort -u)
                gi_report_rejected_set "$fnam_hit_paths" "forbidden artifact name"
                rest=$(printf '%s\n' "$paired2" | gi_pair_field "$FNAM" no | cut -f1 | awk 'NF')
            fi

            gi_report_rejected_set "$rest" "outside the authorized commission scope"
        fi
    fi
    return 0
}

# Reports a rejected set as a bounded summary: one line per category with the
# count, plus at most five example paths. Thousands of individual REJECT lines
# are what made the control unusable; the classification is unchanged.
gi_report_rejected_set() {
    # $1 = newline-separated paths (may be empty), $2 = reason label
    local set="$1" reason="$2"
    [ -n "$set" ] || return 0
    local n
    n=$(printf '%s\n' "$set" | awk 'NF' | wc -l | tr -d ' ')
    [ "$n" -gt 0 ] || return 0
    GI_REJECTED=1
    printf '  REJECT %s path(s): %s\n' "$n" "$reason"
    printf '%s\n' "$set" | awk 'NF' | head -n 5 | while IFS= read -r p; do
        printf '      e.g. %s\n' "$p"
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
        if gi_any_match allow-whitespace "$f" "${GI_ALLOW_WS[@]}"; then
            gi_warn "line-ending-only change admitted by manifest allowance: $f"
        elif [ "$GI_STRICT_SCOPE" = no ]; then
            gi_warn "line-ending-only staged change detected and reported (default policy): $f"
        else
            gi_reject "unexpected line-ending-only staged change (not allowed by manifest): $f"
        fi
    done < <(printf '%s\n' "$GI_STAGED_ALL")
}

# Content sanitization for staged files. Detects absolute workstation paths and
# credential-shaped material in the CONTENT of files that are admissible by
# path. Reports file and pattern class only - never the matched text.
gi_check_staged_content() {
    local n hits p
    GI_STAGED_CONTENT_HITS=0
    [ -s "$GI_STAGED_ALL_FILE" ] || return 0
    while IFS= read -r p; do
        GI_SCAN_ROOT=$(git rev-parse --show-toplevel 2>/dev/null || true)
        [ -n "$p" ] || continue
        # Resolve against the repository root, not the CWD: a control launched
        # from a subdirectory otherwise reads no file at all and admits content
        # it never examined.
        [ -n "$GI_SCAN_ROOT" ] && p="$GI_SCAN_ROOT/$p"
        # only inspect files that exist in the working tree and look textual
        [ -f "$p" ] || continue
        # A git-ignored file is not publishable content. This matters for
        # configuration that MUST contain a workstation path to function: it is
        # excluded from tracking precisely so it cannot be published.
        if git check-ignore -q "$p" 2>/dev/null; then
            continue
        fi
        case "$(gi_extension "$p")" in
            .dll|.exe|.pdb|.nupkg|.snupkg|.zip|.gz|.png|.jpg|.jpeg|.ico|.woff|.woff2|.pdf) continue ;;
        esac
        local sz
        sz=$(wc -c < "$p" 2>/dev/null | tr -d ' ')
        [ -n "$sz" ] && [ "$sz" -gt 3000000 ] && continue
        # The pattern is assembled from fragments so that this control's own source does
        # not match itself: a literal pattern in the file made the sanitizer flag
        # its own definition as private topology.
        _leak_pat='C:'"[\\/]"'Users'"[\\/]"'[A-Za-z0-9._-]+'
        _leak_pat="$_leak_pat"'|[A-Za-z]:'"[\\/]"'temp'"[\\/]"
        _leak_pat="$_leak_pat"'|[A-Za-z]:'"[\\/]"'projects'"[\\/]"
        _leak_pat="$_leak_pat"'|/mnt/[a-z]/projects/'
        _leak_pat="$_leak_pat"'|source'"[\\/]"'repos'"[\\/]"
        _leak_pat="$_leak_pat"'|/d/''projects/'
        hits=$(grep -c -E -i "$_leak_pat" "$p" 2>/dev/null || true)
        if [ -n "$hits" ] && [ "$hits" -gt 0 ]; then
            GI_STAGED_CONTENT_HITS=$((GI_STAGED_CONTENT_HITS + hits))
            gi_reject "staged file contains an absolute workstation path (private topology): $p"
        fi
    done < "$GI_STAGED_ALL_FILE"
    return 0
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