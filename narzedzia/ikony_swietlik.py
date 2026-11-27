"""Generuje ikony Świetlika (klawisz z ciepłym światełkiem) jako pliki .ico.

Użycie: python3 ikony_swietlik.py <katalog_wyjściowy>
Tworzy swietlik.ico (aktywny) i swietlik-pauza.ico (wstrzymany).
Małe rozmiary zapisuje jako 32-bitowe DIB (najpewniejsze dla System.Drawing.Icon),
256 px jako PNG.
"""
import io
import struct
import sys

from PIL import Image, ImageDraw, ImageFilter

SIZES = [16, 20, 24, 32, 40, 48, 64, 256]
SS = 8  # nadpróbkowanie


def draw(size: int, active: bool) -> Image.Image:
    s = size * SS
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    small = size <= 20
    m = s * (0.04 if small else 0.06)
    r = s * 0.22
    cap = (34, 42, 56, 255) if active else (78, 82, 90, 255)
    edge = (92, 108, 132, 255) if active else (120, 124, 132, 255)
    face = (46, 56, 74, 255) if active else (92, 96, 104, 255)

    d.rounded_rectangle([m, m, s - m, s - m], radius=r, fill=cap, outline=edge, width=max(1, int(s * 0.035)))
    if not small:
        inset = s * 0.15
        d.rounded_rectangle([inset, inset * 0.85, s - inset, s - inset * 1.15], radius=r * 0.7, fill=face)

    # poświata
    glow = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    g = ImageDraw.Draw(glow)
    cx, cy = s * 0.5, s * 0.5
    gr = s * (0.34 if small else 0.30)
    glow_col = (255, 184, 28, 235) if active else (168, 172, 178, 150)
    g.ellipse([cx - gr, cy - gr, cx + gr, cy + gr], fill=glow_col)
    glow = glow.filter(ImageFilter.GaussianBlur(s * (0.07 if small else 0.08)))
    img = Image.alpha_composite(img, glow)

    d = ImageDraw.Draw(img)
    core = s * (0.17 if small else 0.13)
    core_col = (255, 232, 140, 255) if active else (196, 198, 202, 255)
    d.ellipse([cx - core, cy - core, cx + core, cy + core], fill=core_col)
    hot = core * 0.5
    hot_col = (255, 253, 228, 255) if active else (226, 228, 230, 255)
    d.ellipse([cx - hot, cy - hot, cx + hot, cy + hot], fill=hot_col)

    return img.resize((size, size), Image.LANCZOS)


def dib_entry(img: Image.Image) -> bytes:
    w, h = img.size
    header = struct.pack("<IiiHHIIiiII", 40, w, h * 2, 1, 32, 0, 0, 0, 0, 0, 0)
    px = img.convert("RGBA").load()
    rows = []
    for y in range(h - 1, -1, -1):  # od dołu
        row = bytearray()
        for x in range(w):
            r, g, b, a = px[x, y]
            row += bytes((b, g, r, a))
        rows.append(bytes(row))
    mask_row = ((w + 31) // 32) * 4
    mask = b"\x00" * (mask_row * h)
    return header + b"".join(rows) + mask


def png_entry(img: Image.Image) -> bytes:
    buf = io.BytesIO()
    img.save(buf, format="PNG")
    return buf.getvalue()


def write_ico(path: str, active: bool) -> None:
    images = [(sz, draw(sz, active)) for sz in SIZES]
    blobs = [png_entry(im) if sz >= 256 else dib_entry(im) for sz, im in images]
    out = struct.pack("<HHH", 0, 1, len(images))
    offset = 6 + 16 * len(images)
    for (sz, _), blob in zip(images, blobs):
        dim = 0 if sz >= 256 else sz
        out += struct.pack("<BBBBHHII", dim, dim, 0, 0, 1, 32, len(blob), offset)
        offset += len(blob)
    out += b"".join(blobs)
    with open(path, "wb") as f:
        f.write(out)


if __name__ == "__main__":
    target = sys.argv[1] if len(sys.argv) > 1 else "."
    write_ico(f"{target}/swietlik.ico", True)
    write_ico(f"{target}/swietlik-pauza.ico", False)
    # podgląd do sprawdzenia wzrokiem
    preview = Image.new("RGBA", (40 + sum(SIZES[:-1]) + 20 * len(SIZES), 2 * 80), (240, 240, 240, 255))
    x = 10
    for sz in SIZES[:-1]:
        preview.alpha_composite(draw(sz, True), (x, 10))
        preview.alpha_composite(draw(sz, False), (x, 90))
        x += sz + 20
    preview.save(f"{target}/podglad-ikon.png")
    print("OK")
