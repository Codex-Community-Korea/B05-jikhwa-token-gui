"""Build the hero animation sheet from the four standing sprites plus hand-drawn front and back views.

One cell is 40x40 dots. Rows are age x (side, front, back); columns are listed in COLUMNS.
    python Tools/make_hero.py
"""
import math, pathlib, struct, zlib
root = pathlib.Path(__file__).resolve().parent.parent
art = root / "Assets/World/Art"
N, COLUMNS = 40, ["idle"] * 4 + ["blink"] + ["walk"] * 6 + ["windup", "strike"]
INK = "211621"

def load(path):
    b = path.read_bytes(); i = 8; data = b""
    while i < len(b):
        n, = struct.unpack(">I", b[i:i + 4]); tag, body = b[i + 4:i + 8], b[i + 8:i + 8 + n]; i += 12 + n
        if tag == b"IHDR": w, h, depth, kind = struct.unpack(">IIBB", body[:10])
        elif tag == b"IDAT": data += body
    assert depth == 8 and kind == 6, path
    raw = zlib.decompress(data); stride = w * 4; prev = bytearray(stride); rows = []
    for y in range(h):
        f = raw[y * (stride + 1)]; line = bytearray(raw[y * (stride + 1) + 1:(y + 1) * (stride + 1)])
        for x in range(stride):
            a = line[x - 4] if x >= 4 else 0; u = prev[x]; q = prev[x - 4] if x >= 4 else 0
            if f == 4:
                p = a + u - q; near = min((abs(p - a), 0, a), (abs(p - u), 1, u), (abs(p - q), 2, q))[2]
            line[x] = (line[x] + (0, a, u, (a + u) // 2, near if f == 4 else 0)[f]) & 255
        prev = line; rows.append(line)
    # Source art stores each dot as 2x2 pixels.
    grid = {}
    for y in range(N):
        for x in range(N):
            c = rows[y * 2][x * 8:x * 8 + 4]
            if c[3]: grid[x, y] = c[:3].hex().upper()
    return grid

def shifted(cells, dx=0, dy=0): return {(x + dx, y + dy): c for (x, y), c in cells.items()}
def pick(cells, test): return {p: c for p, c in cells.items() if test(*p)}
def stack(*layers):
    out = {}
    for layer in layers: out.update(layer)
    return out

# ---- side view: cut the standing sprite into parts and move them ----------------------------
def side(base, unarmed=False):
    sword = pick(base, lambda x, y: x >= 27 and 13 <= y < 22 or x >= 25 and 22 <= y < 30)
    if unarmed: sword = {}
    rest = {p: c for p, c in base.items() if p not in sword}
    head = pick(rest, lambda x, y: y < 18 and not (x < 14 and y > 15))
    boots = pick(rest, lambda x, y: y >= 33)
    left, right = pick(boots, lambda x, y: x < 21), pick(boots, lambda x, y: x >= 21)
    body = {p: c for p, c in rest.items() if p not in head and p not in boots}
    cape = {} if unarmed else pick(body, lambda x, y: x < 12)
    body = {p: c for p, c in body.items() if p not in cape}
    def flutter(phase, power):
        out = {}
        for x in range(12):
            lift = round(math.sin(phase + x * .62) * power * (12 - x) / 7)
            for (a, y), c in cape.items():
                if a == x: out[x, y + lift] = c
        return out
    def pose(h=0, t=0, l=(0, 0), r=(0, 0), wave=0., power=.8, arm=(0, 0), lean=0, blink=False, blade=None):
        top = shifted(head, lean * 2, h)
        if h < t:  # fill the neck when the head is still up
            top = stack({(x + lean, 17 + h + 1): c for (x, y), c in head.items() if y == 17}, top)
        torso = shifted(body, lean, t)
        if t < 0: torso = stack({(x + lean, 32): c for (x, y), c in body.items() if y == 32}, torso)
        if blink:
            skin = base[21, 14]
            for (x, y), c in list(top.items()):
                if 18 <= x - lean * 2 <= 24 and 13 <= y - h <= 14 and c == INK and x - lean * 2 in (20, 24): top[x, y] = skin
        return stack(shifted(flutter(wave, power), lean, t), shifted(left, *l), shifted(right, *r), torso, top, shifted(blade or sword, arm[0] + lean, arm[1] + t))
    walk = [((-2, 0), (3, -1), 0), ((-1, 0), (1, 0), 1), ((2, -2), (-1, 0), -1), ((3, -1), (-2, 0), 0), ((1, 0), (-1, 0), 1), ((-1, 0), (2, -2), -1)]
    bob = [w[2] for w in walk]
    frames = [pose(h, t, wave=i * 1.57) for i, (h, t) in enumerate([(0, 0), (1, 0), (1, 1), (1, 0)])]
    frames.append(pose(blink=True))
    frames += [pose(bob[i - 1] if bob[i - 1] >= bob[i] else bob[i], bob[i], l, r, i * 1.05, 1.7, (0, (0, 1, 1, 0, -1, -1)[i])) for i, (l, r, _) in enumerate(walk)]
    down = {(x, 50 - y): c for (x, y), c in sword.items()}
    frames.append(pose(0, 1, (-1, 0), (1, 0), 2, 1.2, (-3, -4)))
    frames.append(pose(1, 1, (-2, 0), (3, 0), 4, 2.2, (2, 0), 1, blade=down))
    # The strike reaches forward: join the hand to the shoulder.
    for x in range(24, 30):
        for y, c in ((23, INK), (24, SKIN["g"]), (25, SKIN["g"]), (26, INK)): frames[-1].setdefault((x, y), c)
    return frames

# ---- front and back views: left halves, mirrored around the middle ---------------------------
# # outline  b c d e hair  g h skin  j m cape  k n l tunic  a leather  i cream  q temples  r beard
HAIR = {3: (18, "##"), 4: (15, "##bb#"), 5: (13, "##bbbbb"), 6: (12, "#bbbbbbb"), 7: (11, "#bbbbbbbc"), 8: (10, "#cbbbbbbcc"), 9: (10, "#ccbbbcccc"), 10: (9, "#dccccccccc")}
# Loose locks break the round outline. Not mirrored, so the parting leans to one side.
TUFTS = {1: [(23, '##')], 2: [(21, '##b#')], 3: [(16, '#####bbb#')], 4: [(12, '##'), (24, 'b#')], 5: [(11, '#bbb')], 6: [(11, '#b'), (27, 'c##')],
    7: [(28, 'cc#')], 8: [(29, 'c#')], 12: [(30, 'c#')], 13: [(8, '#c'), (30, 'd#')], 14: [(8, '#d'), (30, '#')], 15: [(8, '##')]}
BOOT = {33: (13, "###### "), 34: (13, "#aaaa# "), 35: (13, "#aaaa# "), 36: (12, "#aaaaa# "), 37: (12, "####### ")}
FRONT = {**HAIR, 11: (9, "#dcccdccccc"), 12: (9, "#ddc#dcc#cc"), 13: (9, "#qd#g#d#gdd"), 14: (10, "#q#gg##ggg"), 15: (10, "#e#gg##ggg"), 16: (11, "##hg##ggg"),
    17: (12, "#hrrgggg"), 18: (13, "##rrrrh"), 19: (11, "##jj##rrr"), 20: (9, "##jjjjj####"), 21: (8, "#jjjjjjjjjjj"), 22: (8, "#jj###jjjjjj"), 23: (7, "#jj#kkk##jjjj"),
    24: (7, "#jm#kkk#n####"), 25: (7, "#jm#kkk#nnnnn"), 26: (7, "#mm#kkl#nnnnn"), 27: (7, "#mm#ggg#nnnnn"), 28: (8, "###ggg#nnnnn"), 29: (11, "#g#aaaaaa"),
    30: (12, "##nnnnnn"), 31: (13, "#nnnnnn"), 32: (13, "#kkkk##")}
BACK = {**HAIR, 11: (9, "#dccccccccc"), 12: (9, "#ddcccccccc"), 13: (9, "#qdcccccccc"), 14: (10, "#qdccdcccc"), 15: (10, "#qddcdccdc"), 16: (11, "#eddeddcd"),
    17: (12, "#eeeddde"), 18: (13, "###eede"), 19: (11, "##jj#####"), 20: (9, "##jjjjjjjjj"), 21: (8, "#jjjjjjjjjjj"), 22: (8, "#jjjjjjjjjjj"), 23: (7, "#jjjjjjjjjjjj"),
    24: (7, "#jjjmjjjjjjjj"), 25: (7, "#jjjmjjjjmjjj"), 26: (7, "#jjjmjjjjmjjj"), 27: (6, "#jjjjmjjjjmjjj"), 28: (6, "#jjjmjjjjjmjjj"), 29: (6, "#jjmmjjjjmmjjj"),
    30: (6, "#jmmmjjjmmmmjj"), 31: (6, "#mmmmmmmmmmmmm"), 32: (7, "#############")}
# Torn hem of an old cape: dots to leave open.
TORN = {58: {(8, 31), (8, 32), (14, 32), (30, 31), (31, 32), (25, 32), (30, 32)},
        75: {(7, 31), (8, 31), (8, 32), (9, 32), (13, 31), (13, 32), (14, 32), (24, 32), (25, 31), (25, 32), (30, 30), (30, 31), (31, 31), (31, 32), (30, 32)}}
AGES = {
    0: dict(b="B46A44", c="985035", d="75402F", e="49232A", q="49232A", r="FFBE88", j="D54B38", m="8E292E", k="504880", l="514452", n="7870B4"),
    38: dict(b="B46A44", c="985035", d="75402F", e="49232A", q="938692", r="FFBE88", j="BF4939", m="843036", k="605380", l="514452", n="8174A6"),
    58: dict(b="A99DA8", c="938692", d="7A6C79", e="645764", q="645764", r="7A6C79", j="B05341", m="783739", k="6B5B75", l="514452", n="90819B"),
    75: dict(b="FFF1D2", c="F6DFB9", d="C4AFB0", e="988794", q="C4AFB0", r="F0DCC4", j="AE6850", m="814639", k="766779", l="514452", n="A596A2")}
SKIN = dict(g="FFBE88", h="D98D64", a="703C2E", i="F6DFB9")
SKIN["#"] = INK

def upright(rows, base, age, back, unarmed=False):
    palette = {**SKIN, **AGES[age]}
    grid = {}
    for y, (x0, half) in {**rows, **BOOT}.items():
        assert x0 + len(half) in (20,), (y, x0, half, x0 + len(half))
        for i, ch in enumerate(half):
            if ch == " ": continue
            grid[x0 + i, y] = grid[39 - x0 - i, y] = palette[ch]
    for y, runs in TUFTS.items():
        for x0, run in runs:
            for i, ch in enumerate(run): grid[x0 + i, y] = palette[ch]
    if not back:
        for x in (15, 23):  # large eyes with one light dot, both lit from the same side
            for y in (13, 14, 15): grid[x, y] = grid[x + 1, y] = INK
            grid[x, 13] = "FFF8E8"
        if age == 38: grid[18, 18] = grid[21, 18] = palette["d"]
    for p in TORN.get(age, ()):
        if back: grid.pop(p, None)
    # The sword is always in his right hand.
    blade = pick(base, lambda x, y: x >= 27 and 13 <= y < 22 or x >= 25 and 22 <= y < 30)
    sword = shifted(blade, 1, 1) if back else shifted({(39 - x, y): c for (x, y), c in blade.items()}, -1, 1)
    if unarmed: sword = {}
    head = pick(grid, lambda x, y: y < 19)
    boots = pick(grid, lambda x, y: y >= 33)
    left, right = pick(boots, lambda x, y: x < 20), pick(boots, lambda x, y: x >= 20)
    body = {p: c for p, c in grid.items() if p not in head and p not in boots}
    def pose(h=0, t=0, l=0, r=0, sway=0, arm=0, blink=False, thrust=0, blade=None):
        torso = {}
        for (x, y), c in body.items():
            hem = back and y >= 27
            torso[x + (sway if hem else 0), y + t] = c
        if t < 0: torso = stack({(x, 32): c for (x, y), c in body.items() if y == 32}, torso)
        top = shifted(head, 0, h)
        if h < t: top = stack({(x, 19 + h): c for (x, y), c in head.items() if y == 18}, top)
        if blink and not back:
            for x in (15, 16, 23, 24):
                for y in (13, 14): top[x, y] = SKIN["g"]
        steel = shifted(blade or sword, 0, arm + t + thrust)
        legs = stack(shifted(left, 0, l), shifted(right, 0, r))
        # Seen from behind the cape hides the hand, so the sword goes underneath.
        return stack(steel, legs, torso, top) if back else stack(legs, torso, top, steel)
    walk = [(-1, 0, 0), (-3, 0, -1), (-1, 0, 0), (0, -1, 0), (0, -3, -1), (0, -1, 0)]
    frames = [pose(h, t, sway=s) for h, t, s in [(0, 0, 0), (1, 0, 0), (1, 1, 1), (1, 0, 1)]]
    frames.append(pose(blink=True))
    frames += [pose(b, b, l, r, (1, 1, 0, -1, -1, 0)[i], (0, 1, 0, 0, -1, 0)[i]) for i, (l, r, b) in enumerate(walk)]
    if unarmed: return frames
    low = max(y for x, y in sword) + min(y for x, y in sword)
    flipped = {(x, low - y + 7): c for (x, y), c in sword.items()}
    frames.append(pose(0, 1, 0, 0, 0, -4))
    frames.append(pose(1, 1, -1, 0, 1, 0, thrust=0 if back else 2, blade=None if back else flipped))
    return frames

# ---- villagers: the same body without sword and cape, in other clothes ------------------------
FOLK = [dict(hair=("E8BE72", "D09C52", "A87440", "7A4E30"), shirt=("8FA9C4", "6D86A6"), legs=("F1E3C1", "D8C4A0"), extra=None),
        dict(hair=("B4583C", "94402F", "6E2E27", "4A2023"), shirt=("4FA08C", "3A7D74"), legs=("4FA08C", "3A7D74"), extra="long"),
        dict(hair=("EFCF7E", "D9AE5A", "B98743", "8A5E34"), shirt=("7D9A52", "5E7A42"), legs=("8A6A4C", "6E523E"), extra="hat"),
        dict(hair=("DAD4DC", "BDB4C2", "978D9F", "736A7E"), shirt=("A0708C", "7F5674"), legs=("6C6480", "565069"), extra=None),
        # The people of Bonds.cs, dressed like their portraits: traveller, clockmaker, dragon scholar, pupil.
        dict(hair=("B24A54", "963845", "722838", "471A2A"), shirt=("7C3A48", "5F2B3A"), legs=("8A6A4C", "6E523E"), extra="long"),
        dict(hair=("DAD4DC", "BDB4C2", "978D9F", "736A7E"), shirt=("3B8286", "2C666E"), legs=("6E523E", "553E32"), extra=None),
        dict(hair=("F2914A", "DB7230", "B05428", "71341D"), shirt=("A23A4A", "7D2A3C"), legs=("7D2A3C", "602031"), extra="long"),
        dict(hair=("66516A", "4C3B53", "392C42", "221A2B"), shirt=("5068AC", "3C4F88"), legs=("3C4F88", "2F3E6C"), extra=None)]
def villagers(base, look):
    b, c, d, e = look["hair"]; j, m = look["shirt"]; n, k = look["legs"]
    swap = {"B46A44": b, "985035": c, "75402F": d, "49232A": e, "D54B38": j, "8E292E": m, "7870B4": n, "504880": m, "514452": k, "876E64": SKIN["h"]}
    sword = lambda x, y: x >= 27 and 13 <= y < 22 or x >= 25 and 22 <= y < 30
    bare = {(x, y): v for (x, y), v in base.items() if not sword(x, y) and (x >= 12 or y < 16)}
    for y in range(19, 28):  # close the outline where the cape and the sword arm were
        for step, xs in ((1, range(9, 20)), (-1, range(27, 18, -1))):
            for x in xs:
                if (x, y) in bare:
                    if bare[x, y] != INK: bare[x - step, y] = INK
                    break
    def dress(frames, view):
        out = []
        for i, frame in enumerate(frames[:11]):
            cells = {p: swap.get(v, v) for p, v in frame.items()}
            top = min(y for x, y in cells)
            drop = top - min(y for x, y in frames[0])
            if look["extra"] == "long":
                rows = range(12, 23)
                for y in rows:
                    for x in ([8, 9, 10, 29, 30, 31] if view else [11, 12, 13]):
                        edge = y == 22 or x in (8, 31, 11)
                        if view == 2 or view == 1 or y > 13: cells[x, y + drop] = INK if edge else (c if x % 2 else d)
                if view == 2:
                    for y in range(17, 23):
                        for x in range(11, 29): cells[x, y + drop] = INK if y == 22 else (d if x % 3 == 0 else c)
            if look["extra"] == "hat":
                y0 = 10 + drop
                for x in range(6, 34):
                    cells[x, y0 - 1] = INK if x in (6, 33) else b
                    cells[x, y0] = INK if x in (6, 33) else c
                    cells[x, y0 + 1] = INK
                    if 10 < x < 29: cells[x, y0 - 2] = m
                for x in range(7, 33): cells.setdefault((x, y0 - 2), INK)
            out.append(cells)
        return out
    FRONT_BODY = {y: v for y, v in FRONT.items() if y >= 19}
    return [dress(side(bare, True), 0), dress(upright(FRONT, base, 0, False, True), 1), dress(upright({**BACK, **FRONT_BODY}, base, 0, True, True), 2)]

def build(groups, columns):
    sheet = [[b"\0\0\0\0"] * (N * columns) for _ in range(N * len(groups))]
    for row, frames in enumerate(groups):
        assert len(frames) == columns
        for i, frame in enumerate(frames):
            for (x, y), c in frame.items():
                if 0 <= x < N and 0 <= y < N: sheet[row * N + y][i * N + x] = bytes.fromhex(c) + b"\xff"
    def chunk(tag, body): return struct.pack(">I", len(body)) + tag + body + struct.pack(">I", zlib.crc32(tag + body))
    raw = b"".join(b"\0" + b"".join(row) for row in sheet)
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", N * columns, N * len(groups), 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")

if __name__ == "__main__":
    out = root / "Assets/Core/Resources/HeroUI"
    hero = []
    for age in AGES:
        base = load(art / ("Hero.png" if age == 0 else f"HeroAge{age}.png"))
        hero += [side(base), upright(FRONT, base, age, False), upright(BACK, base, age, True)]
    (out / "HeroSheet.png").write_bytes(build(hero, len(COLUMNS)))
    base = load(art / "Hero.png")
    (out / "FolkSheet.png").write_bytes(build(sum((villagers(base, look) for look in FOLK), []), 11))
    print("hero", len(hero), "rows, folk", len(FOLK) * 3, "rows")
