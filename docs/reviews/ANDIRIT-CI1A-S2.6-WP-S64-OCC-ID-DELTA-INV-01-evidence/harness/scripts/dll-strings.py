"""Extract ASCII and UTF-16 strings from LatticeDbSharp.dll (pinned 0.2.0)."""
import re
import sys
from pathlib import Path

DLL = Path(r"C:\Users\Laszlos\.nuget\packages\latticedbsharp\0.2.0\lib\net8.0\LatticeDbSharp.dll")
data = DLL.read_bytes()

# .NET metadata strings are UTF-16LE in #US heap; ASCII strings appear in #Strings (UTF-8).
def utf16_strings(buf: bytes, minlen: int = 4):
    out = []
    for m in re.finditer(rb"(?:[\x20-\x7e]\x00){%d,}" % minlen, buf):
        out.append(m.group().decode("utf-16le"))
    return out

def ascii_strings(buf: bytes, minlen: int = 5):
    return [m.group().decode("ascii") for m in re.finditer(rb"[\x20-\x7e]{%d,}" % minlen, buf)]

u16 = utf16_strings(data)
asc = ascii_strings(data)

interesting_u16 = sorted({s for s in u16 if re.search(r"wal|read.?only|create|open|option|lock|journal|checkpoint|Lattice|flag|preflight|memory", s, re.I)})
interesting_asc = sorted({s for s in asc if re.search(r"wal|read.?only|create|open|option|lock|journal|checkpoint|lattice_|flag", s, re.I)})

print("=== UTF-16 metadata strings (interesting) ===")
for s in interesting_u16:
    print(repr(s))
print()
print("=== ASCII strings (interesting) ===")
for s in interesting_asc:
    print(repr(s))