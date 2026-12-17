"""Remove a witness's definition and its loop entry from a harness copy.

Used by witness CI-33 so the copy it re-executes cannot re-enter CI-33 itself.
Editing the copy in place with a heredoc was the earlier approach; the heredoc's
terminator was indented by an editor, so the block never closed and the copy
re-ran itself anyway - which is how the unbounded recursion survived its first
"fix".
"""
import argparse
import io
import re
import sys


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--file", required=True)
    ap.add_argument("--drop", action="append", required=True)
    args = ap.parse_args()

    with io.open(args.file, encoding="utf-8", errors="replace") as fh:
        text = fh.read()

    original = text
    # Witness ids are hyphenated (CI-05) but the harness names their functions
    # without the hyphen (w_ci05). Mapping the id with .lower() alone produced
    # "ci-05", which matched nothing and made this helper a silent no-op - the
    # defect that let the CI-33 recursion survive its first "fix" (R2-F1).
    missing = []
    for wid in args.drop:
        body = wid.lower().replace("-", "")
        # The definition block: banner comment, function, closing brace.
        text = re.sub(
            r"^# =+ %s\nw_%s\(\) \{.*?^\}\n" % (wid, body),
            "",
            text,
            flags=re.S | re.M,
        )
        # Any loop entry that referenced it.
        text = re.sub(r"[ \t]*\bw_%s\b[ \t]*" % body, "", text)

    for wid in args.drop:
        body = wid.lower().replace("-", "")
        # Flag a witness that is STILL PRESENT after splicing: that is the
        # failure, not the success case.
        if re.search(r"w_%s\b" % body, text):
            missing.append(wid)
    if missing:
        # A splice that removes nothing is a failure, not an observation: the
        # caller relies on the copy being unable to re-enter the witness.
        print("strip-witness: FAILED to remove %s from %s" % (", ".join(missing), args.file))
        return 3

    with io.open(args.file, "w", encoding="utf-8", newline="") as fh:
        fh.write(text)
    return 0


if __name__ == "__main__":
    sys.exit(main())