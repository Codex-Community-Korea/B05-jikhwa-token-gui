"""Draw the heirloom hourglass and its clock ring.
    python Tools/make_relic.py
RelicSheet holds eleven frames, from all sand above to all sand below. Every dot is three texels wide,
so the game can turn and resize the picture without uneven dots.
"""
import math, pathlib, random, struct, zlib
root = pathlib.Path(__file__).resolve().parent.parent / "Assets/Core/Resources/HeroUI"
W, H, FRAMES, DOT = 55, 59, 11, 3
CX, CY = W // 2, H // 2
INK, GOLD = "1B1326", ["5A2B2C", "93482D", "CB7A33", "F2B048", "FFDB7C", "FFF7CF"]
GLASS, SAND = ["14233F", "1D3B5C", "2C6480", "5CB9C2", "B4F4EC", "FFFFFF"], ["B4552C", "E58A2E", "FFBE45", "FFE48A", "FFFBD8"]
GEM, RUBY = ["123B6B", "1E7FB0", "46D3E6", "B9FBFF", "FFFFFF"], ["6B1735", "C9304F", "FF7D78"]
def save(name, w, h, cells):
    def chunk(tag, body): return struct.pack(">I", len(body)) + tag + body + struct.pack(">I", zlib.crc32(tag + body))
    raw = b""
    for y in range(h):
        line = b"".join((bytes.fromhex(c if len(c) == 8 else c + "FF") if (c := cells.get((x, y))) else b"\0\0\0\0") * DOT for x in range(w))
        raw += (b"\0" + line) * DOT
    (root / name).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w * DOT, h * DOT, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))
def bulb(d):
    """Half width of the inner glass at d rows from the neck."""
    if d < 1: return 1
    if d <= 15: return round(1 + 9.4 * math.sin(min(1, d / 11.5) * math.pi / 2) ** 1.15)
    return 0
def rows_below(step):
    """How high the lower sand stands, for the falling stream in PrologueFilm.cs."""
    cells = frame(step)
    return sum(cells.get((CX - 5, CY + 16 - d)) in SAND for d in range(1, 16))
def frame(step):
    out = {}
    def put(x, y, c): out[CX + x, CY + y] = c
    def both(x, y, c):
        put(x, y, c); put(-x, y, c)
    # Glass, sand and the small stars in the empty half.
    full = [bulb(d) * 2 - 1 for d in range(1, 16)]
    share = step / (FRAMES - 1)
    def rows(part):
        """Rows from the wide end that hold this much sand."""
        goal, n, used = sum(full) * part * .86, 0, 0
        for d in range(15, 0, -1):
            if used >= goal - 1e-6: break
            used += full[d - 1]; n += 1
        return n
    low = rows(share)
    goal, high, used = sum(full) * (1 - share) * .86, 0, 0
    for d in range(1, 16):
        if used >= goal - 1e-6: break
        used += full[d - 1]; high = d
    rng = random.Random(5)
    stars = {(rng.randint(-7, 7), rng.choice((-1, 1)) * rng.randint(5, 14)) for _ in range(13)}
    for y in range(-15, 16):
        d = abs(y); r = bulb(d) if d else 1
        for x in range(-r - 1, r + 2):
            if abs(x) == r + 1: put(x, y, INK); continue
            if abs(x) == r and d: put(x, y, GLASS[4] if x < 0 else GLASS[3]); continue
            sand = y < 0 and d <= high or y > 0 and 16 - d <= low
            if y > 0 and low and low < 15 and 16 - d == low + 1 and abs(x) <= max(1, r // 3): sand = True   # small heap
            if y < 0 and high > 3 and d == high and abs(x) <= max(1, r // 3): sand = False                  # hollow on top
            if sand:
                surface = y < 0 and d >= high - 1 or y > 0 and 16 - d >= low
                tone = 3 if surface else 2 if x < r // 3 else 1
                if (x * 7 + y * 5) % 11 == 0: tone = 4 if tone > 1 else 2
                if x > r - 3: tone = min(tone, 1)
                put(x, y, SAND[tone])
            else:
                put(x, y, GLASS[4] if (x, y) in stars and abs(x) < r - 1 else GLASS[1] if x < r // 2 else GLASS[0])
    # Reflections follow the left wall of each bulb.
    for y in list(range(-13, -5)) + list(range(6, 13)):
        r = bulb(abs(y))
        if r > 4: put(-r + 2, y, GLASS[5] if y in (-12, -11, -10, 8, 9) else GLASS[4])
        if r > 6 and y in (-13, -12, 11, 12): put(-r + 3, y, GLASS[4])
        if r > 5 and y % 3: put(r - 1, y, GLASS[2])
    # Caps: a domed plate with rubies, then a crown that holds a blue stone.
    for s in (-1, 1):
        up = s < 0
        def row(y, half, tones):
            for x in range(-half, half + 1):
                k = tones[0] if x < -half // 3 else tones[1] if x < half // 2 else tones[2]
                put(x, s * y, INK if abs(x) == half else GOLD[k])
        for y in range(15, 23):
            for x in range(-17, 18):
                if y in (15, 22) and abs(x) > (15 if y == 15 else 13): continue
                put(x, s * y, INK)
        row(16, 16, (2, 2, 1)); row(17, 17, (5, 4, 3) if up else (3, 3, 2)); row(18, 17, (4, 3, 2)); row(19, 17, (3, 2, 1))
        row(20, 16, (4, 4, 3) if not up else (2, 2, 1)); row(21, 14, (5, 4, 3) if up else (2, 2, 1))
        for x in (-12, -6, 6, 12):
            put(x - 1, s * 18, RUBY[0]); put(x + 1, s * 18, RUBY[0]); put(x, s * 17, RUBY[2] if up else RUBY[0]); put(x, s * 18, RUBY[1]); put(x, s * 19, RUBY[0] if up else RUBY[2])
        # Crown points between the plate and the stone.
        crest = {5: 2, 6: 3, 7: 5, 8: 3, 9: 1, 10: 2, 11: 4, 12: 2, 13: 1}
        for x, tall in crest.items():
            for side in (-1, 1):
                for i in range(tall):
                    k = 5 if i == tall - 1 and up else 4 if side < 0 or i == tall - 1 else 3
                    put(side * x, s * (22 + i), GOLD[k if up else k - 1])
                put(side * x, s * (22 + tall), INK)
        both(14, s * 22, INK)
        # Stone in its setting.
        shape = {17: 2, 18: 3, 19: 4, 20: 4, 21: 4, 22: 4, 23: 4, 24: 3, 25: 3, 26: 2, 27: 1}
        for y, r in shape.items():
            for x in range(-r - 1, r + 2): put(x, s * y, INK if abs(x) == r + 1 else GOLD[4] if x < 0 else GOLD[2])
        put(0, s * 28, INK); put(-1, s * 28, INK); put(1, s * 28, INK); put(0, s * 27, GOLD[5])
        for y, r in {18: 1, 19: 2, 20: 3, 21: 3, 22: 3, 23: 2, 24: 2, 25: 1}.items():
            for x in range(-r, r + 1):
                k = 2 if x < 1 else 1
                if x == r or y == 18: k = 0 if x == r else 1
                put(x, s * y, GEM[k])
        a = 23 if up else 20
        put(-1, s * a, GEM[4]); put(-1, s * (a - 1), GEM[3]); put(0, s * a, GEM[3]); put(-2, s * 21, GEM[3])
    # Pillars: turned columns with a collar in the middle.
    for y in range(-14, 15):
        d = abs(y)
        wide = 2 if d in (13, 14, 9) or d <= 1 else 1
        for side in (-1, 1):
            c = side * 14
            for x in range(-wide - 1, wide + 2):
                k = 4 if x < 0 else 3 if x == 0 else 1
                if wide == 1 and (y + x) % 4 == 0: k = max(1, k - 2)      # twist
                if wide == 2 and x == -1: k = 5
                put(c + x, y, INK if abs(x) == wide + 1 else GOLD[k])
    # Wings on the pillars. Dots in the pattern are the dark lines between feathers.
    wing = ["......##", "....####", "..#####.", ".####..#", "####.###", "###.###.", "##.###..", "#.####.#", ".###.##.", "###.##..", "##.##...", "#.#....."]
    for side in (-1, 1):
        solid = {(17 + i, j - 9): c for j, row in enumerate(wing) for i, c in enumerate(row)}
        lit = {p for p, c in solid.items() if c == "#"}
        for x, y in lit:
            for dx, dy in ((0, 1), (1, 0), (0, -1), (-1, 0)):
                if (x + dx, y + dy) not in lit and x + dx > 16: put(side * (x + dx), y + dy, INK)
        for x, y in lit:
            top, tip = (x, y - 1) not in lit, (x + 1, y) not in lit
            k = 5 if top and tip else 4 if top else 3 if (x, y + 1) in lit else 2
            put(side * x, y, GOLD[k if side < 0 else max(1, k - (k < 5))])
    # Neck ring with a ruby.
    for x in range(-4, 5):
        put(x, -2, INK); put(x, 2, INK)
        put(x, -1, GOLD[5 if x < 1 else 4]); put(x, 0, GOLD[3 if x < 2 else 2]); put(x, 1, GOLD[2 if x < 1 else 1])
    both(5, -1, INK); both(5, 0, INK); both(5, 1, INK)
    for x, y, c in ((0, -1, RUBY[2]), (-1, 0, RUBY[1]), (0, 0, RUBY[2]), (1, 0, RUBY[0]), (0, 1, RUBY[1])): put(x, y, c)
    return out
def ring():
    """Clock face: two thin circles, twelve marks and four small stones."""
    n = 81; c = n // 2; out = {}
    for y in range(n):
        for x in range(n):
            r = math.hypot(x - c, y - c)
            if abs(r - 38) < .55: out[x, y] = "F2B048E0"
            elif abs(r - 34) < .5: out[x, y] = "CB7A3390"
            elif 34 < r < 38: out[x, y] = "1B132660"
            elif r < 34:
                # Halo in dithered steps, brightest behind the glass.
                k = int((34 - r + ((x + y) % 2) * 3) / 7)
                if k: out[x, y] = "8EE9E8" + ("00", "12", "22", "36", "4A", "5A")[min(k, 5)]
    for k in range(60):
        a = k * math.pi / 30
        for r in ((35, 36, 37) if k % 5 == 0 else (36,)):
            out[round(c + math.cos(a) * r), round(c + math.sin(a) * r)] = "FFDB7CFF" if k % 5 == 0 else "CB7A33C0"
    for k in range(4):
        x0, y0 = round(c + math.cos(k * math.pi / 2) * 36), round(c + math.sin(k * math.pi / 2) * 36)
        for dx in range(-3, 4):
            for dy in range(-3, 4):
                m = abs(dx) + abs(dy)
                if m <= 3 and 0 <= x0 + dx < n and 0 <= y0 + dy < n:
                    out[x0 + dx, y0 + dy] = INK if m == 3 else "FFDB7C" if m == 2 else GEM[2] if m else GEM[4]
    return n, out
if __name__ == "__main__":
    sheet = {}
    for i in range(FRAMES):
        for (x, y), c in frame(i).items():
            assert 0 <= x < W and 0 <= y < H, (x, y)
            sheet[x + i * W, y] = c
    save("RelicSheet.png", W * FRAMES, H, sheet)
    print("rows of sand below:", [rows_below(i) for i in range(FRAMES)])
    n, cells = ring(); save("RelicRing.png", n, n, cells)
