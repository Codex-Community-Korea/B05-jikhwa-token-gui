"""Split the windmill into a tower and six turning-sail frames.
    python Tools/make_mill.py
"""
import math, pathlib, struct, zlib
root = pathlib.Path(__file__).resolve().parent.parent
def load(path):
    b = path.read_bytes(); i = 8; data = b""
    while i < len(b):
        n, = struct.unpack(">I", b[i:i + 4]); tag, body = b[i + 4:i + 8], b[i + 8:i + 8 + n]; i += 12 + n
        if tag == b"IHDR": w, h, depth, kind = struct.unpack(">IIBB", body[:10])
        elif tag == b"IDAT": data += body
    assert depth == 8 and kind == 6
    raw = zlib.decompress(data); stride = w * 4; prev = bytearray(stride); rows = []
    for y in range(h):
        f = raw[y * (stride + 1)]; line = bytearray(raw[y * (stride + 1) + 1:(y + 1) * (stride + 1)])
        for x in range(stride):
            a = line[x - 4] if x >= 4 else 0; u = prev[x]; q = prev[x - 4] if x >= 4 else 0
            p = a + u - q; near = min((abs(p - a), 0, a), (abs(p - u), 1, u), (abs(p - q), 2, q))[2]
            line[x] = (line[x] + (0, a, u, (a + u) // 2, near)[f]) & 255
        prev = line; rows.append(line)
    return w // 2, h // 2, {(x, y): bytes(rows[y * 2][x * 8:x * 8 + 4]) for y in range(h // 2) for x in range(w // 2) if rows[y * 2][x * 8 + 3]}
def save(path, w, h, cells):
    def chunk(tag, body): return struct.pack(">I", len(body)) + tag + body + struct.pack(">I", zlib.crc32(tag + body))
    raw = b"".join(b"\0" + b"".join(cells.get((x, y), b"\0\0\0\0") for x in range(w)) for y in range(h))
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))
w, h, mill = load(root / "Assets/World/Art/Mill.png")
HX, HY = 57, 54  # hub
PAL = {k: bytes.fromhex(v) + b"\xff" for k, v in {"#": "1A1719", "a": "09080D", "b": "F1E3C1", "s": "D9C6A4", "c": "E0BF86", "d": "CE8D63", "e": "98584C", "f": "923B4C",
    "g": "D2694D", "h": "C04849", "i": "6A4547", "j": "DAA274", "l": "D0BEAD", "m": "B09895", "o": "A8827D"}.items()}
def tower():
    out = {p: c for p, c in mill.items() if p[1] >= 99 or (p[1] < 30 and 49 <= p[0] <= 65 and abs(p[0] - 56) <= 4 + max(0, p[1] - 20) * .75)}
    eave = [x for x in range(w) if (x, 61) in mill]; left, right = min(eave), max(eave)
    def put(x, y, k): out[x, y] = PAL[k]
    for y in range(28, 60):
        half = round(7 + (y - 28) * .8) if y < 50 else round(24.6 + (y - 50) * .85)
        for x in range(56 - half, 57 + half):
            edge = min(x - 56 + half, 56 + half - x)
            seam = y in (28, 34, 41, 47, 53, 59) or (y // 6 * 5 + x) % 13 == 0 and y % 6 > 2
            put(x, y, "#" if edge < 1 else ("g" if seam else "h") if x < 56 else ("h" if seam and x % 3 else "f"))
    for x in range(left, right + 1):
        side = x in (left, right)
        for y, k in ((60, "a"), (61, "j"), (62, "f"), (63, "f"), (64, "#")): put(x, y, "#" if side else k)
    for y in range(65, 99):
        for x in range(33, 80):
            old = mill.get((x, y))
            window, door = 50 <= x <= 63 and 69 <= y <= 84, 47 <= x <= 69 and y >= 90
            if window or door: put(x, y, "l"); out[x, y] = old or out[x, y]; continue
            row = (y - 65) // 5
            stone = "m" if (x + row * 7) // 9 % 3 == row % 3 else "l"
            put(x, y, "#" if x in (33, 79) else "a" if x in (34, 35) or y == 65 else "o" if x > 74 else stone)
    return out
def sails(turn):
    out = {}
    for y in range(h):
        for x in range(w):
            r = math.hypot(x - HX, y - HY)
            if r < 10.5: out[x, y] = mill[x, y] if (x, y) in mill and r < 9.6 else PAL["a"]; continue
            for arm in range(4):
                a = math.radians(turn * 15 + arm * 90 - 45); dx, dy = x - HX, y - HY
                u, v = dx * math.cos(a) + dy * math.sin(a), dy * math.cos(a) - dx * math.sin(a)
                if u < 9: continue
                k = None
                if u < 52 and -2.6 <= v <= 1.6: k = "a" if v < -1.6 or u > 50.8 else "d"
                elif 13 < u < 51.4 and 1.6 < v <= 12.4:
                    k = "#" if v > 11.2 or u < 14.2 or u > 50.2 else "e" if abs((u - 14) % 9 - 4.5) < .62 else "s" if v < 3 else "b"
                if k: out[x, y] = PAL[k]
    return out
if __name__ == "__main__":
    ui = root / "Assets/Core/Resources/HeroUI"
    save(ui / "MillTower.png", w, h, tower())
    save(ui / "MillSails.png", w * 6, h, {(x + n * w, y): c for n in range(6) for (x, y), c in sails(n).items()})
    print("mill", w, h)
