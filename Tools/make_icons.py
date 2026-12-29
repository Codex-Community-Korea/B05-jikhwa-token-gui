"""Draw the web icons from the same hourglass sprite used on the save screen."""
import pathlib, re, struct, zlib
root = pathlib.Path(__file__).resolve().parent.parent
rows = re.findall(r'"([.#hgbwtc]{13})"', (root / "Assets/Core/Hourglass.cs").read_text(encoding="utf-8"))
assert len(rows) == 15
ink = {"#": "140F20", "h": "FFF0AA", "g": "FFBB51", "b": "A55730", "t": "41657B", "c": "9CD8DB", "w": "F6FFFF", ".": "3A2447"}
def png(size):
    dot = size * 3 // 4 // 15
    left, top = (size - 13 * dot) // 2, (size - 15 * dot) // 2
    data = bytearray()
    for y in range(size):
        data.append(0)
        for x in range(size):
            i, j = (x - left) // dot, (y - top) // dot
            data += bytes.fromhex(ink[rows[j][i] if 0 <= i < 13 and 0 <= j < 15 else "."])
    def chunk(tag, body): return struct.pack(">I", len(body)) + tag + body + struct.pack(">I", zlib.crc32(tag + body))
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(bytes(data), 9)) + chunk(b"IEND", b"")
for size in (192, 512):
    (root / f"Assets/WebGLTemplates/Hero/icon-{size}.png").write_bytes(png(size))
