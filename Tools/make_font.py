"""Build the game's bundled Korean font from Noto Sans KR (variable, SIL OFL 1.1).

Browsers expose no system fonts to Unity, so the game must ship its own. This script
fixes the weight axis, keeps only the glyphs the game can show, and writes a static TTF.
Standard library only.

    python Tools/make_font.py NotoSansKR-VF.ttf Assets/Core/Resources/Fonts/HeroSansKR.ttf
"""
import struct, sys, pathlib

WEIGHT = 700
root = pathlib.Path(__file__).resolve().parent.parent

def u16(b, o): return struct.unpack_from(">H", b, o)[0]
def i16(b, o): return struct.unpack_from(">h", b, o)[0]
def u32(b, o): return struct.unpack_from(">I", b, o)[0]

def wanted():
    chars = set(range(0x20, 0x7F)) | set(range(0xA0, 0x100))
    for hi in range(0xB0, 0xC9):                      # KS X 1001 Hangul, 2,350 syllables
        for lo in range(0xA1, 0xFF):
            chars.add(ord(bytes([hi, lo]).decode("euc-kr")))
    chars |= set(range(0x3131, 0x3164))               # compatibility jamo
    chars |= {ord(c) for c in "·…—–‘’“”→←↑↓▲▼◀▶■□●○★☆♥♡×÷　、。「」『』㈜℃"}
    for path in (root / "Assets").rglob("*"):         # anything written in the project
        if path.suffix in (".cs", ".asset", ".prefab", ".unity"):
            text = path.read_text(encoding="utf-8", errors="ignore")
            chars |= {ord(c) for c in text if ord(c) > 0x7F and ord(c) != 0xFEFF}
            if path.suffix != ".cs":
                import re
                chars |= {int(h, 16) for h in re.findall(r"\\u([0-9A-Fa-f]{4})", text)}
    return chars

def read_tables(data):
    return {data[12+i*16:16+i*16].decode(): data[u32(data, 20+i*16):u32(data, 20+i*16)+u32(data, 24+i*16)]
            for i in range(u16(data, 4))}

def read_cmap(t):
    best = None
    for i in range(u16(t, 2)):
        off = u32(t, 8+i*8)
        if u16(t, off) == 12: best = off
    assert best is not None, "format 12 cmap expected"
    out = {}
    for i in range(u32(t, best+12)):
        a, b, g = struct.unpack_from(">III", t, best+16+i*12)
        for c in range(a, b+1): out[c] = g+c-a
    return out

def read_glyph(g):
    """Return (contour ends, [x, y, on]) or composite records."""
    n = i16(g, 0)
    if n < 0:
        o, parts = 10, []
        while True:
            flags, gid = u16(g, o), u16(g, o+2); o += 4
            if flags & 1: dx, dy = i16(g, o), i16(g, o+2); o += 4
            else: dx, dy = struct.unpack_from(">bb", g, o); o += 2
            size = 2 if flags & 8 else 4 if flags & 0x40 else 8 if flags & 0x80 else 0
            scale = g[o:o+size]; o += size
            assert flags & 2, "point-matched composites are not supported"
            parts.append([flags, gid, dx, dy, scale])
            if not flags & 0x20: return None, parts
    ends = [u16(g, 10+2*i) for i in range(n)]
    count = ends[-1]+1
    o = 10+2*n; o += 2+u16(g, o)
    flags = []
    while len(flags) < count:
        f = g[o]; o += 1; flags.append(f)
        if f & 8: flags += [f]*g[o]; o += 1
    axes = []
    for short, same in ((2, 16), (4, 32)):
        v, vals = 0, []
        for f in flags:
            if f & short: v += g[o] if f & same else -g[o]; o += 1
            elif not f & same: v += i16(g, o); o += 2
            vals.append(v)
        axes.append(vals)
    return ends, [[x, y, f & 1] for x, y, f in zip(*axes, flags)]

def packed_points(b, o):
    n = b[o]; o += 1
    if n & 0x80: n = (n & 0x7F) << 8 | b[o]; o += 1
    if n == 0: return None, o
    pts, v = [], 0
    while len(pts) < n:
        run = b[o]; o += 1
        for _ in range((run & 0x7F)+1):
            if run & 0x80: v += u16(b, o); o += 2
            else: v += b[o]; o += 1
            pts.append(v)
    return pts, o

def packed_deltas(b, o, n):
    out = []
    while len(out) < n:
        run = b[o]; o += 1; k = (run & 0x3F)+1
        if run & 0x80: out += [0]*k
        elif run & 0x40: out += struct.unpack_from(f">{k}h", b, o); o += 2*k
        else: out += struct.unpack_from(f">{k}b", b, o); o += k
    return out, o

def infer(points, ends, given):
    """IUP: interpolate points a tuple leaves out, one axis pair at a time."""
    result = [given.get(i, None) for i in range(len(points))]
    start = 0
    for end in ends:
        known = [i for i in range(start, end+1) if i in given]
        if not known:
            for i in range(start, end+1): result[i] = (0, 0)
        else:
            for k, a in enumerate(known):
                b = known[(k+1) % len(known)]
                i = a+1 if a < end else start
                while i != b:
                    if i in given: break
                    pair = []
                    for axis in (0, 1):
                        pa, pb, p = points[a][axis], points[b][axis], points[i][axis]
                        da, db = given[a][axis], given[b][axis]
                        if pa > pb: pa, pb, da, db = pb, pa, db, da
                        if pa == pb: pair.append(da if da == db else 0)
                        elif p <= pa: pair.append(da)
                        elif p >= pb: pair.append(db)
                        else: pair.append(da+(db-da)*(p-pa)/(pb-pa))
                    result[i] = tuple(pair)
                    i = i+1 if i < end else start
        start = end+1
    return result

def deltas(var, shared, coord, count, points, ends):
    """Summed (dx, dy) for every point including the four phantom points."""
    total = [[0.0, 0.0] for _ in range(count)]
    if not var: return total
    header, data = u16(var, 0), u16(var, 2)
    common = None
    if header & 0x8000: common, data = packed_points(var, data)
    o = 4
    for _ in range(header & 0x0FFF):
        size, index = u16(var, o), u16(var, o+2); o += 4
        if index & 0x8000: peak = i16(var, o)/16384; o += 2
        else: peak = shared[index & 0x0FFF]
        lo, hi = min(peak, 0), max(peak, 0)
        if index & 0x4000: lo, hi = i16(var, o)/16384, i16(var, o+2)/16384; o += 4
        if peak == 0: s = 1
        elif coord <= lo and coord != peak or coord >= hi and coord != peak: s = 0
        elif coord == peak: s = 1
        else: s = (coord-lo)/(peak-lo) if coord < peak else (hi-coord)/(hi-peak)
        p = data; data += size
        if s == 0: continue
        pts = common
        if index & 0x2000: pts, p = packed_points(var, p)
        n = count if pts is None else len(pts)
        xs, p = packed_deltas(var, p, n); ys, p = packed_deltas(var, p, n)
        if pts is None: full = list(zip(xs, ys))
        else:
            given = dict(zip(pts, zip(xs, ys)))
            if ends is None: full = [given.get(i, (0, 0)) for i in range(count)]
            else: full = infer(points, ends, given)+[given.get(i, (0, 0)) for i in range(count-4, count)]
        for i, (x, y) in enumerate(full): total[i][0] += s*x; total[i][1] += s*y
    return total

def r(v): return int(v+0.5) if v >= 0 else -int(-v+0.5)

def write_simple(ends, pts):
    xs, ys = [p[0] for p in pts], [p[1] for p in pts]
    box = (min(xs), min(ys), max(xs), max(ys))
    out = struct.pack(">h4h", len(ends), *box)+b"".join(struct.pack(">H", e) for e in ends)+b"\0\0"
    flags, bx, by, px, py = bytearray(), b"", b"", 0, 0
    for x, y, on in pts:
        f = on; dx, dy = x-px, y-py; px, py = x, y
        if dx == 0: f |= 16
        elif abs(dx) < 256: f |= 2 | (16 if dx > 0 else 0); bx += bytes([abs(dx)])
        else: bx += struct.pack(">h", dx)
        if dy == 0: f |= 32
        elif abs(dy) < 256: f |= 4 | (32 if dy > 0 else 0); by += bytes([abs(dy)])
        else: by += struct.pack(">h", dy)
        flags.append(f)
    packed, i = bytearray(), 0
    while i < len(flags):
        k = 1
        while i+k < len(flags) and flags[i+k] == flags[i] and k < 256: k += 1
        packed += bytes([flags[i] | 8, k-1]) if k > 1 else bytes([flags[i]])
        i += k
    return out+bytes(packed)+bx+by, box

def main(source, target):
    t = read_tables(pathlib.Path(source).read_bytes())
    fvar = t["fvar"]; o = u16(fvar, 4)
    assert u16(fvar, 8) == 1 and fvar[o:o+4] == b"wght", "single weight axis expected"
    low, default, high = (struct.unpack_from(">i", fvar, o+4+4*i)[0]/65536 for i in range(3))
    coord = (WEIGHT-default)/((high-default) if WEIGHT > default else (default-low))
    if "avar" in t:
        a = t["avar"]; pairs = [(i16(a, 10+4*i)/16384, i16(a, 12+4*i)/16384) for i in range(u16(a, 8))]
        for (x0, y0), (x1, y1) in zip(pairs, pairs[1:]):
            if x0 <= coord <= x1 and x1 > x0: coord = y0+(y1-y0)*(coord-x0)/(x1-x0); break
    gvar = t["gvar"]
    shared = [i16(gvar, u32(gvar, 8)+2*i)/16384 for i in range(u16(gvar, 6))]
    base = u32(gvar, 16)
    def variation(g):
        if u16(gvar, 14) & 1: a, b = u32(gvar, 20+4*g), u32(gvar, 24+4*g)
        else: a, b = 2*u16(gvar, 20+2*g), 2*u16(gvar, 22+2*g)
        return gvar[base+a:base+b]
    long = i16(t["head"], 50)
    def outline(g):
        a, b = (u32(t["loca"], 4*g), u32(t["loca"], 4*g+4)) if long else (2*u16(t["loca"], 2*g), 2*u16(t["loca"], 2*g+2))
        return t["glyf"][a:b]
    metrics = u16(t["hhea"], 34)
    def metric(g):
        if g < metrics: return u16(t["hmtx"], 4*g), i16(t["hmtx"], 4*g+2)
        return u16(t["hmtx"], 4*metrics-4), i16(t["hmtx"], 4*metrics+2*(g-metrics))

    cmap = {c: g for c, g in read_cmap(t["cmap"]).items() if c in wanted_chars}
    order, index = [], {}
    def add(g):
        if g not in index: index[g] = len(order); order.append(g)
    add(0)
    for c in sorted(cmap): add(cmap[c])
    glyphs, widths, k = [], [], 0
    while k < len(order):
        g = order[k]; k += 1
        raw, (advance, bearing) = outline(g), metric(g)
        ends, body = read_glyph(raw) if raw else ([], [])
        n = len(body)+4
        d = deltas(variation(g), shared, coord, n, body, None if raw and ends is None else ends)
        advance = r(advance+d[-3][0]-d[-4][0])
        if not raw: glyphs.append((b"", None)); widths.append((advance, 0)); continue
        if ends is None:
            out = b""
            for i, (flags, gid, dx, dy, scale) in enumerate(body):
                add(gid)
                out += struct.pack(">HHhh", (flags | 1) & ~0x100, index[gid], r(dx+d[i][0]), r(dy+d[i][1]))+scale
            glyphs.append((struct.pack(">h", -1)+raw[2:10]+out, struct.unpack(">4h", raw[2:10])))
        else:
            glyphs.append(write_simple(ends, [[r(x+a), r(y+b), on] for (x, y, on), (a, b) in zip(body, d)]))
        widths.append((advance, glyphs[-1][1][0]))

    glyf, loca = bytearray(), []
    for data, _ in glyphs:
        loca.append(len(glyf)); glyf += data; glyf += b"\0"*(-len(glyf) % 4)
    loca.append(len(glyf))
    boxes = [b for _, b in glyphs if b]
    head = bytearray(t["head"]); struct.pack_into(">I", head, 8, 0)
    struct.pack_into(">4h", head, 36, min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes))
    struct.pack_into(">H", head, 44, 1); struct.pack_into(">h", head, 50, 1)
    # The layout was drawn for Malgun Gothic. Use its line height so nothing shifts.
    em = u16(head, 18); up, down = round(em*1.088), round(em*.242)
    hhea = bytearray(t["hhea"]); struct.pack_into(">hhh", hhea, 4, up, -down, 0)
    struct.pack_into(">H", hhea, 10, max(w for w, _ in widths)); struct.pack_into(">H", hhea, 34, len(widths))
    maxp = bytearray(t["maxp"]); struct.pack_into(">H", maxp, 4, len(glyphs))
    os2 = bytearray(t["OS/2"]); struct.pack_into(">H", os2, 4, WEIGHT)
    struct.pack_into(">H", os2, 62, u16(os2, 62) & ~0x41 | 0x20)
    struct.pack_into(">hhhHH", os2, 68, up, -down, 0, up, down)
    struct.pack_into(">H", head, 44, 1)
    groups = []
    for c in sorted(cmap):
        g = index[cmap[c]]
        if groups and groups[-1][1] == c-1 and groups[-1][2]+c-groups[-1][0] == g: groups[-1][1] = c
        else: groups.append([c, c, g])
    # Format 4 for the basic plane, which every consumer reads.
    seg = [(a, b, g) for a, b, g in groups if b < 0xFFFF]+[(0xFFFF, 0xFFFF, 0)]
    m = len(seg); e = m.bit_length()-1
    f4 = struct.pack(">HHHH", 2*m, 2*2**e, e, 2*m-2*2**e)
    f4 += b"".join(struct.pack(">H", b) for _, b, _ in seg)+b"\0\0"+b"".join(struct.pack(">H", a) for a, _, _ in seg)
    f4 += b"".join(struct.pack(">H", (g-a) & 0xFFFF if a != 0xFFFF else 1) for a, _, g in seg)+b"\0\0"*m
    f4 = struct.pack(">HHH", 4, len(f4)+6, 0)+f4
    cm = struct.pack(">HHHHI", 0, 1, 3, 1, 12)+f4
    old = t["name"]; strings = u16(old, 4); keep = {}
    for i in range(u16(old, 2)):
        p, enc, lang, nid, ln, off = struct.unpack_from(">6H", old, 6+12*i)
        if (p, enc, lang) == (3, 1, 0x409): keep[nid] = old[strings+off:strings+off+ln].decode("utf-16-be")
    assert "Open Font License" in keep.get(13, ""), "source font must be OFL"
    names = {0: keep.get(0, ""), 1: "Hero Sans KR", 2: "Bold", 3: "HeroSansKR-Bold;1.0", 4: "Hero Sans KR Bold", 5: "Version 1.000",
             6: "HeroSansKR-Bold", 10: "Static subset of Noto Sans KR for Fast Forward Hero", 13: keep.get(13, ""), 14: "https://openfontlicense.org"}
    records, blob = b"", b""
    for nid, s in sorted(names.items()):
        s = s.encode("utf-16-be"); records += struct.pack(">6H", 3, 1, 0x409, nid, len(s), len(blob)); blob += s
    name = struct.pack(">HHH", 0, len(names), 6+len(records))+records+blob
    post = struct.pack(">I", 0x30000)+t["post"][4:32]
    out = {"OS/2": bytes(os2), "cmap": cm, "glyf": bytes(glyf), "head": bytes(head), "hhea": bytes(hhea),
           "hmtx": b"".join(struct.pack(">Hh", *w) for w in widths), "loca": b"".join(struct.pack(">I", x) for x in loca),
           "maxp": bytes(maxp), "name": name, "post": post}
    def checksum(b):
        b += b"\0"*(-len(b) % 4); return sum(struct.unpack(f">{len(b)//4}I", b)) & 0xFFFFFFFF
    n = len(out); e = n.bit_length()-1
    top = struct.pack(">IHHHH", 0x10000, n, 16*2**e, e, 16*n-16*2**e); at = 12+16*n; body = b""
    for tag in sorted(out):
        top += tag.encode()+struct.pack(">III", checksum(out[tag]), at+len(body), len(out[tag]))
        if tag == "head": spot = at+len(body)+8
        body += out[tag]+b"\0"*(-len(out[tag]) % 4)
    font = bytearray(top+body); struct.pack_into(">I", font, spot, (0xB1B0AFBA-checksum(bytes(font))) & 0xFFFFFFFF)
    pathlib.Path(target).write_bytes(font)
    missing = [chr(c) for c in sorted(wanted_chars) if c not in cmap and c > 0x9F]
    print(f"{len(glyphs)} glyphs, {len(font)/1e6:.2f} MB, coord {coord:.3f}, missing: {''.join(missing)}")

wanted_chars = wanted()
main(*sys.argv[1:3])
