"""
Dev-only helper: reproduces the tool's offline PE scan against a local UnityPlayer.dll
and prints the resolved Application.targetFrameRate RVA plus the .data bounds checks.

Usage:
    python tools/scan_layout.py [path-to-UnityPlayer.dll]

Without an argument it uses the default Global install path below. Read-only: never
writes to the DLL, never touches a running process. Not shipped in the .exe.
"""
import struct, sys

DEFAULT_PATH = r"C:\Program Files\HoYoPlay\games\Petit Planet Game\UnityPlayer.dll"
PATH = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_PATH

PATTERN = [
    0x8B, 0x05, -1, -1, -1, -1,
    0x0F, 0x5B, 0xC9,
    0xF3, 0x0F, 0x59, 0x0D, -1, -1, -1, -1,
    0xF3, 0x0F, 0x58, 0xC8,
    0xF3, 0x0F, 0x11, 0x4B, 0x1C,
    0x85, 0xC0,
    0x7E, -1,
    0xF3, 0x0F, 0x10, 0x0D, -1, -1, -1, -1,
    0x66, 0x0F, 0x6E, 0xC0,
    0x0F, 0x5B, 0xC0,
    0xF3, 0x0F, 0x5E, 0xC8,
]

data = open(PATH, "rb").read()
pe = struct.unpack_from("<I", data, 0x3C)[0]
nsec = struct.unpack_from("<H", data, pe + 6)[0]
optsz = struct.unpack_from("<H", data, pe + 20)[0]
opt = pe + 24
size_of_image = struct.unpack_from("<I", data, opt + 0x38)[0]

sec = opt + optsz
S = {}
for i in range(nsec):
    off = sec + i * 40
    name = data[off:off+8].rstrip(b"\0").decode("latin1")
    vsize, va, rawsize, rawptr = struct.unpack_from("<IIII", data, off + 8)
    S[name] = (va, vsize, rawptr, rawsize)

tva, tvsize, traw, trawsize = S[".text"]
dva, dvsize, draw, drawsize = S[".data"]

scan = data[traw:traw+trawsize]

ANCHOR = bytes([0xF3, 0x0F, 0x11, 0x4B, 0x1C])
AOFF = 21
n = len(PATTERN)
hits = []
i = scan.find(ANCHOR)
while i != -1:
    start = i - AOFF
    if start >= 0 and start + n <= len(scan):
        if all(PATTERN[k] == -1 or scan[start + k] == PATTERN[k] for k in range(n)):
            hits.append(start)
    i = scan.find(ANCHOR, i + 1)

print("scan range      : .text raw 0x%X..0x%X (%d bytes)" % (traw, traw + trawsize, trawsize))
print("pattern matches :", len(hits))
print()

ok = False
for h in hits:
    match_rva = tva + h
    disp = struct.unpack_from("<i", data, traw + h + 2)[0]
    cand = match_rva + 6 + disp
    print("  match @ file 0x%08X  RVA 0x%08X  disp=0x%X" % (traw + h, match_rva, disp & 0xFFFFFFFF))
    print("    -> target RVA 0x%08X" % cand)
    in_data = dva <= cand < dva + dvsize
    in_raw = (cand - dva) + 4 <= drawsize
    print("    in .data vrange :", in_data)
    print("    in .data raw    :", in_raw)
    if in_data and in_raw:
        val = struct.unpack_from("<i", data, draw + (cand - dva))[0]
        print("    initial value   : %d   (tool requires -1)" % val)
        if val == -1:
            ok = True
            print("    ==> RESULT: tool would ACCEPT this install, RVA 0x%X" % cand)
    print()

if not hits:
    print("RESULT: no match -> tool would REFUSE with 'signature not found'")
elif not ok:
    print("RESULT: match found but checks fail -> tool would REFUSE")
