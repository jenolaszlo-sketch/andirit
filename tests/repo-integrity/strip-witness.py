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
    for wid in args.drop:
        body = wid.lower()
        # The definition block: banner comment, function, closing brace.
        text = re.sub(
            r"^# =+ %s\nw_%s\(\) \{.*?^\}\n" % (wid, body),
            "",
            text,
            flags=re.S | re.M,
        )
        # Any loop entry that referenced it.
        text = re.sub(r"[ \t]*\bw_%s\b[ \t]*" % body, "", text)

    if text == original:
        print("strip-witness: nothing removed for %s" % ", ".join(args.drop))

    with io.open(args.file, "w", encoding="utf-8") as fh:
        fh.write(text)
    return 0


if __name__ == "__main__":
    sys.exit(main())