"""Tapeten, Teppiche, Gemälde und Papier für Haus Waldruh. Alles selbst gezeichnet; die Landschaften
stammen aus den CC0-Panoramen unter Resources/Wallpapers.

Aufruf im Projektordner:  python Tools/waldruh_tex.py
"""
import glob
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project")
OUT = os.path.join(ROOT, "Art", "Waldruh")
RES = os.path.join(ROOT, "Resources", "Waldruh")


def noise(h, w, scale, seed):
    """Nahtlos kachelndes Rauschen (0..1): weißes Rauschen im Frequenzraum weichgezeichnet."""
    rng = np.random.default_rng(seed)
    spectrum = np.fft.fft2(rng.standard_normal((h, w)))
    fy = np.fft.fftfreq(h)[:, None]
    fx = np.fft.fftfreq(w)[None, :]
    spectrum *= np.exp(-((fx ** 2 + fy ** 2) * (scale ** 2) * 8))
    out = np.real(np.fft.ifft2(spectrum))
    out -= out.min()
    return out / max(out.max(), 1e-6)


def rgb(hex_color):
    return np.array([int(hex_color[i:i + 2], 16) for i in (1, 3, 5)], dtype=np.float32)


def save(array, name, folder=OUT, quality=None):
    os.makedirs(folder, exist_ok=True)
    image = Image.fromarray(np.clip(array, 0, 255).astype(np.uint8))
    path = os.path.join(folder, name)
    image.save(path, quality=quality) if quality else image.save(path)
    print(path)


def age(base, seed, stains=0.35, damp=True):
    """Flecken, Wasserränder, vergilbte Stellen und Korn."""
    h, w, _ = base.shape
    big = noise(h, w, 90, seed)[..., None]
    mid = noise(h, w, 24, seed + 1)[..., None]
    fine = noise(h, w, 2, seed + 2)[..., None]
    out = base * (1 - stains * np.clip(big - 0.45, 0, 1))
    out = out * (0.9 + 0.2 * mid)
    if damp:
        edge = np.exp(-((noise(h, w, 60, seed + 3) - 0.62) * 38) ** 2)[..., None]
        part = np.clip((noise(h, w, 110, seed + 4) - 0.55) * 4, 0, 1)[..., None]  # nur stellenweise
        out = out * (1 - 0.14 * edge * part)
    return out + (fine - 0.5) * 26


def damask_motif(size):
    """Ein symmetrisches Ornament: vier gespiegelte Schwünge."""
    s = size * 4
    img = Image.new("L", (s, s), 0)
    d = ImageDraw.Draw(img)
    c = s / 2

    def both(box, fill=255):
        x0, y0, x1, y1 = box
        d.ellipse([x0, y0, x1, y1], fill=fill)
        d.ellipse([s - x1, y0, s - x0, y1], fill=fill)

    d.ellipse([c - s * .06, s * .06, c + s * .06, s * .36], fill=255)
    both([s * .25, s * .16, c - s * .04, s * .30])
    both([s * .12, s * .26, s * .34, s * .44])
    both([s * .18, s * .30, s * .30, s * .40], 0)
    d.polygon([(c, s * .32), (c + s * .15, s * .5), (c, s * .70), (c - s * .15, s * .5)], fill=255)
    d.polygon([(c, s * .40), (c + s * .07, s * .5), (c, s * .60), (c - s * .07, s * .5)], fill=0)
    both([s * .20, s * .56, s * .42, s * .66])
    both([s * .14, s * .64, s * .28, s * .80])
    both([s * .17, s * .66, s * .25, s * .75], 0)
    d.ellipse([c - s * .04, s * .72, c + s * .04, s * .94], fill=255)
    both([s * .33, s * .76, c - s * .02, s * .86])
    return img.resize((size, size), Image.LANCZOS)


def damask(name, ground, ornament, seed, stripes=True):
    size, cell = 1024, 256
    mask = Image.new("L", (size, size), 0)
    motif = damask_motif(int(cell * 0.86))
    for row in range(-1, size // cell + 1):
        for col in range(-1, size // cell + 1):
            x = col * cell + (cell // 2 if row % 2 else 0)
            y = row * cell
            for dx in (0, size):
                for dy in (0, size):
                    mask.paste(255, (x % size - dx + 18, y % size - dy + 18), motif)
    m = np.asarray(mask, np.float32)[..., None] / 255
    base = rgb(ground) * (1 - m) + rgb(ornament) * m
    if stripes:
        xs = np.arange(size) % 128
        band = ((xs < 5) | ((xs > 11) & (xs < 14)))[None, :, None]
        base = np.where(band, base * 0.45 + rgb(ornament) * 0.55, base)
    save(age(base, seed), name)


def flowers(name, ground, seed):
    size = 1024
    rng = np.random.default_rng(seed)
    img = Image.new("RGB", (size, size), tuple(int(v) for v in rgb(ground)))
    d = ImageDraw.Draw(img)
    # Feine Längsstreifen
    for x in range(0, size, 64):
        d.line([(x, 0), (x, size)], fill=tuple(int(v) for v in rgb(ground) * 0.82), width=6)

    def bouquet(cx, cy, turn):
        for dx in (0, size, -size):
            for dy in (0, size, -size):
                x, y = cx + dx, cy + dy
                for leaf in range(5):
                    a = turn + leaf * 1.26
                    lx, ly = x + np.cos(a) * 30, y + np.sin(a) * 30
                    d.ellipse([lx - 14, ly - 7, lx + 14, ly + 7], fill=(92, 101, 78))
                for petal in range(6):
                    a = turn + petal * np.pi / 3
                    px, py = x + np.cos(a) * 13, y + np.sin(a) * 13
                    d.ellipse([px - 11, py - 11, px + 11, py + 11], fill=(142, 82, 78))
                d.ellipse([x - 8, y - 8, x + 8, y + 8], fill=(178, 142, 86))

    step = 128
    for row in range(size // step):
        for col in range(size // step):
            bouquet(col * step + (step // 2 if row % 2 else 0) + 32, row * step + 40,
                    rng.random() * 6.28)
    img = img.filter(ImageFilter.GaussianBlur(1.2))
    save(age(np.asarray(img, np.float32), seed + 10, stains=0.45), name)


def rug(name, w, h, field, border, accent, light, seed):
    s = 2
    img = Image.new("RGB", (w * s, h * s), tuple(int(v) for v in rgb(border)))
    d = ImageDraw.Draw(img)
    col = lambda c: tuple(int(v) for v in rgb(c))
    W, H = w * s, h * s
    unit = min(W, H)

    def frame(inset, color, width):
        d.rectangle([inset, inset, W - inset, H - inset], outline=col(color), width=width)

    frame(int(unit * .02), light, int(unit * .008))
    frame(int(unit * .045), accent, int(unit * .012))
    inner = int(unit * .13)
    # Bordüre aus Rauten
    step = int(unit * .07)
    for x in range(inner // 2, W - inner // 2, step):
        for y in (inner * .72, H - inner * .72):
            r = step * .32
            d.polygon([(x, y - r), (x + r, y), (x, y + r), (x - r, y)], fill=col(light))
    for y in range(inner // 2 + step, H - inner // 2 - step // 2, step):
        for x in (inner * .72, W - inner * .72):
            r = step * .32
            d.polygon([(x, y - r), (x + r, y), (x, y + r), (x - r, y)], fill=col(light))
    d.rectangle([inner, inner, W - inner, H - inner], fill=col(field), outline=col(light), width=int(unit * .007))
    # Medaillons
    count = max(1, round((H - 2 * inner) / (W - 2 * inner)))
    for i in range(count):
        cx = W / 2
        cy = inner + (H - 2 * inner) * (i + .5) / count
        for radius, color in ((.30, border), (.24, accent), (.17, field), (.11, light), (.05, border)):
            rx = unit * radius
            pts = []
            for k in range(16):
                a = k * np.pi / 8
                f = 1.0 if k % 2 == 0 else 0.74
                pts.append((cx + np.cos(a) * rx * f, cy + np.sin(a) * rx * f * 1.15))
            d.polygon(pts, fill=col(color))
    for cx in (inner * 1.5, W - inner * 1.5):
        for cy in (inner * 1.5, H - inner * 1.5):
            for radius, color in ((.09, accent), (.055, light), (.025, field)):
                r = unit * radius
                d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=col(color))
    img = img.resize((w, h), Image.LANCZOS)
    a = np.asarray(img, np.float32)
    weave = noise(h, w, 1.2, seed)[..., None]
    wear = noise(h, w, 70, seed + 1)[..., None]
    grey = a.mean(axis=2, keepdims=True)
    a = a + (grey * 1.1 - a) * np.clip((wear - 0.55) * 1.6, 0, 0.7)  # abgelaufene Stellen
    save(a * (0.82 + 0.36 * weave), name)


def canvas_grain(a, seed):
    h, w, _ = a.shape
    crack = noise(h, w, 7, seed)
    lines = np.exp(-((crack - 0.5) * 60) ** 2)[..., None]
    grain = noise(h, w, 1.4, seed + 1)[..., None]
    return a * (1 - 0.28 * lines) * (0.9 + 0.2 * grain)


def vignette(a, strength=0.55):
    h, w, _ = a.shape
    y, x = np.mgrid[0:h, 0:w]
    r = ((x / w - .5) ** 2 + (y / h - .5) ** 2) * 2
    return a * (1 - strength * r)[..., None]


def landscapes():
    files = sorted(glob.glob(os.path.join(ROOT, "Resources", "Wallpapers", "*.jpg")) +
                   glob.glob(os.path.join(ROOT, "Resources", "Wallpapers", "*.png")))
    for i in range(4):
        img = Image.open(files[i % len(files)]).convert("RGB")
        if i >= len(files):
            img = img.transpose(Image.FLIP_LEFT_RIGHT)
        w, h = img.size
        cw = min(w, int(h * 1.4))
        img = img.crop(((w - cw) // 2, 0, (w - cw) // 2 + cw, h)).resize((720, 512), Image.LANCZOS)
        img = img.filter(ImageFilter.ModeFilter(7)).filter(ImageFilter.SMOOTH_MORE)
        a = np.asarray(img, np.float32)
        grey = a.mean(axis=2, keepdims=True)
        a = (grey + (a - grey) * 0.6) / 255
        a = np.power(np.clip(a / max(np.percentile(a, 98), 0.05), 0, 1), 0.7) * 255  # aufhellen
        a = a * np.array([1.04, 0.92, 0.70]) * 0.86  # vergilbter Firnis
        save(vignette(canvas_grain(a, 200 + i)), f"gemaelde_{i + 1}.png")


def portrait(name, coat, seed, scratched):
    """Brustbild vor dunklem Grund; bei manchen ist das Gesicht zerkratzt."""
    w, h = 1024, 1360
    bg = Image.new("RGB", (w, h), (44, 34, 24))
    d = ImageDraw.Draw(bg)
    d.ellipse([-200, 60, w + 200, h - 100], fill=(72, 56, 38))
    bg = bg.filter(ImageFilter.GaussianBlur(120))
    fig = Image.new("RGB", (w, h), (0, 0, 0))
    mask = Image.new("L", (w, h), 0)
    f, m = ImageDraw.Draw(fig), ImageDraw.Draw(mask)

    def both(kind, box, color):
        getattr(f, kind)(box, fill=color)
        getattr(m, kind)(box, fill=255)

    both("ellipse", [150, 830, 874, 1750], tuple(int(v) for v in rgb(coat)))
    both("rectangle", [440, 620, 584, 900], (150, 114, 90))
    both("ellipse", [352, 240, 672, 700], (44, 30, 22))           # Haar
    both("ellipse", [372, 300, 652, 700], (176, 138, 108))        # Gesicht
    f.polygon([(432, 860), (512, 1010), (592, 860)], fill=(190, 182, 166))
    for x in (447, 577):
        f.ellipse([x - 26, 462, x + 26, 490], fill=(70, 48, 38))
        f.ellipse([x - 8, 468, x + 8, 484], fill=(18, 12, 10))
    f.polygon([(512, 470), (492, 572), (534, 572)], fill=(150, 112, 88))
    f.line([(462, 622), (512, 612), (562, 622)], fill=(112, 62, 54), width=12)
    fig = fig.filter(ImageFilter.GaussianBlur(9))
    mask = mask.filter(ImageFilter.GaussianBlur(7))
    bg.paste(fig, (0, 0), mask)
    a = np.asarray(bg, np.float32)
    yy, xx = np.mgrid[0:h, 0:w]
    light = np.clip(1.25 - np.hypot(xx - 400, yy - 380) / 900, 0.35, 1.1)[..., None]
    a = canvas_grain(a * light, seed)
    if scratched:
        img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
        d = ImageDraw.Draw(img)
        rng = np.random.default_rng(seed)
        for _ in range(140):
            x, y = 512 + rng.normal(0, 70), 500 + rng.normal(0, 90)
            angle = rng.normal(-0.9, 0.35)
            length = rng.uniform(40, 190)
            dx, dy = np.cos(angle) * length / 2, np.sin(angle) * length / 2
            tone = int(rng.uniform(120, 215))
            d.line([(x - dx, y - dy), (x + dx, y + dy)], fill=(tone, tone - 20, tone - 50), width=int(rng.uniform(1, 5)))
        a = np.asarray(img, np.float32)
    save(np.asarray(Image.fromarray(np.clip(vignette(a), 0, 255).astype(np.uint8)).resize((384, 512), Image.LANCZOS),
                    np.float32), name)


def paper():
    w, h = 768, 1024
    base = np.ones((h, w, 3), np.float32) * np.array([222, 208, 176], np.float32)
    big = noise(h, w, 80, 401)[..., None]
    fine = noise(h, w, 2, 402)[..., None]
    a = base * (0.86 + 0.24 * big) + (fine - 0.5) * 22
    y, x = np.mgrid[0:h, 0:w]
    edge = np.minimum(np.minimum(x, w - x), np.minimum(y, h - y)) / 70
    a *= (0.62 + 0.38 * np.clip(edge, 0, 1))[..., None]
    for fold in (h // 3, 2 * h // 3):
        a[fold - 2:fold + 2] *= 0.88
    save(a, "Papier.png", RES)


if __name__ == "__main__":
    damask("tapete_rot.png", "#4e1f1d", "#6e332a", 11)
    damask("tapete_gruen.png", "#243a2f", "#35503c", 23, stripes=False)
    damask("tapete_ocker.png", "#7a5c33", "#8f7140", 37)
    flowers("tapete_blume.png", "#a9a087", 51)
    rug("laeufer.png", 512, 2048, "#5a1d1b", "#1f2538", "#8a6a34", "#b3a27c", 61)
    rug("teppich.png", 1024, 1024, "#1f2d42", "#54201c", "#8c6b33", "#bcaa82", 71)
    rug("teppich_gruen.png", 1024, 768, "#3f1a1c", "#22332a", "#9a7a3e", "#b8a880", 81)
    landscapes()
    portrait("portraet_1.png", "#2a2e3a", 91, False)
    portrait("portraet_2.png", "#3d2020", 92, True)
    portrait("portraet_3.png", "#1f2a22", 93, True)
    paper()
