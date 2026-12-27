"""Kapseln, Bibliotheksbilder, Logo und Icon für die Steam-Seite.

Vorlagen kommen aus dem Editor (Nachtschicht/Steam/Bildvorlagen rendern), Ergebnis in
Marketing/Steam/Grafiken. Aufruf aus dem Projektordner:  python Tools/steam_grafik.py
"""
import os
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Marketing", "Steam", "Grafiken")
SRC = os.path.join(OUT, "Vorlagen")
FONTS = os.path.join(ROOT, "Assets", "_Project", "ThirdParty", "Fonts")
MARKER = os.path.join(FONTS, "PermanentMarker-Regular.ttf")
TYPE = os.path.join(FONTS, "SpecialElite-Regular.ttf")

PALE = (238, 233, 222)
RED = (214, 46, 36)

# Retusche je Vorlage: Augenpunkte der Spielfigur (x, y, Radius) und der Lichtfleck auf dem Kopf dahinter.
EYES = {"quer": [(2257, 1043, 17), (2381, 1036, 17)], "hoch": [(928, 1219, 15), (1069, 1214, 15)],
        "breit": [(2149, 700, 12), (2235, 696, 12)]}
PATCH = {"quer": (1940, 320, 2100, 490), "hoch": (815, 470, 940, 610), "breit": (1900, 190, 2030, 310)}


def master(name):
    image = Image.open(os.path.join(SRC, name + ".png")).convert("RGB")
    px = image.load()
    for cx, cy, r in EYES[name]:
        for y in range(cy - r, cy + r + 1):
            for x in range(cx - r, cx + r + 1):
                d = ((x - cx) ** 2 + (y - cy) ** 2) ** 0.5
                c = px[x, y]
                if d <= r and sum(c) > 300:
                    keep = 0.45 if d < r * 0.2 else 0.08
                    px[x, y] = tuple(int(v * keep + base * (1 - keep)) for v, base in zip(c, (22, 18, 30)))
    x0, y0, x1, y1 = PATCH[name]
    for y in range(y0, y1):
        for x in range(x0, x1):
            r, g, b = px[x, y]
            # Die Haut dort ist bläulich; alles Warme ist der Fleck.
            if r > 45 and r > b * 1.02:
                lum = 0.3 * r + 0.55 * g + 0.15 * b
                px[x, y] = (int(lum * 0.36), int(lum * 0.42), int(lum * 0.9))
    return image


def crop(image, box, size):
    return image.crop(box).resize(size, Image.LANCZOS)


def shade(image, side, strength, reach):
    """Dunkelt von einer Seite her ab, damit die Schrift steht."""
    w, h = image.size
    along = w if side == "left" else h
    ramp = Image.new("L", (along, 1))
    for i in range(along):
        k = i / along if side == "left" else 1 - i / along
        ramp.putpixel((i, 0), int(255 * strength * max(0.0, 1 - k / reach) ** 1.2))
    if side == "left":
        mask = ramp.resize((w, h))
    else:
        mask = ramp.transpose(Image.ROTATE_90).resize((w, h))
        mask = mask.transpose(Image.FLIP_TOP_BOTTOM) if mask.getpixel((0, 0)) > mask.getpixel((0, h - 1)) else mask
    return Image.composite(Image.new("RGB", (w, h), (3, 3, 7)), image, mask)


def fit(path, text, width):
    size = 20
    while ImageFont.truetype(path, size + 2).getlength(text) <= width:
        size += 2
    return ImageFont.truetype(path, size)


def title(width):
    """Der Schriftzug allein, freigestellt, so breit wie angegeben."""
    big = fit(MARKER, "NIGHTSHIFT", width)
    small = fit(TYPE, "ARCHIVE 4", width * 0.66)
    pad = int(width * 0.08)
    top = big.getbbox("NIGHTSHIFT")
    low = small.getbbox("ARCHIVE 4")
    big_h, small_h = top[3] - top[1], low[3] - low[1]
    gap = int(width * 0.035)
    size = (width + pad * 2, big_h + gap + small_h + pad * 2)

    def layer(font, text, y, box, color, dx=0, dy=0, alpha=255):
        out = Image.new("RGBA", size, (0, 0, 0, 0))
        x = (size[0] - font.getlength(text)) / 2
        ImageDraw.Draw(out).text((x + dx, y - box[1] + dy), text, font=font, fill=color + (alpha,))
        return out

    shift = max(1, width // 150)
    result = Image.new("RGBA", size, (0, 0, 0, 0))
    mask = layer(big, "NIGHTSHIFT", pad, top, (255, 255, 255)).split()[3]
    mask = ImageChops.lighter(mask, layer(small, "ARCHIVE 4", pad + big_h + gap, low, (255, 255, 255)).split()[3])
    glow = mask.filter(ImageFilter.GaussianBlur(width / 45)).point(lambda v: min(255, int(v * 2.2)))
    result.paste((0, 0, 0, 255), (0, 0), glow)
    # Versetzte Farben wie beim verrutschten Band im Hauptmenü.
    result.alpha_composite(layer(big, "NIGHTSHIFT", pad, top, RED, -shift, shift // 2, 210))
    result.alpha_composite(layer(big, "NIGHTSHIFT", pad, top, (60, 150, 170), shift, -shift // 2, 130))
    result.alpha_composite(layer(big, "NIGHTSHIFT", pad, top, PALE))
    result.alpha_composite(layer(small, "ARCHIVE 4", pad + big_h + gap, low, RED))
    return result, pad


def put(image, width, center):
    logo, _ = title(width)
    out = image.convert("RGBA")
    out.alpha_composite(logo, (int(center[0] - logo.width / 2), int(center[1] - logo.height / 2)))
    return out.convert("RGB")


def grain(image, amount=0.05):
    noise = Image.effect_noise(image.size, 38).convert("RGB")
    return Image.blend(image, ImageChops.overlay(image, noise), amount * 4)


def save(image, name):
    image.save(os.path.join(OUT, name), optimize=True)
    print(name, image.size)


def main():
    os.makedirs(OUT, exist_ok=True)
    wide, tall, hero = master("quer"), master("hoch"), master("breit")

    header = shade(crop(wide, (0, 150, 3200, 1646), (920, 430)), "left", 0.75, 0.6)
    header = put(grain(header), 390, (232, 215))
    save(header, "header_capsule_920x430.png")
    save(header, "library_header_920x430.png")

    main_cap = shade(crop(wide, (0, 100, 3300, 1991), (1232, 706)), "left", 0.7, 0.6)
    save(put(grain(main_cap), 520, (312, 353)), "main_capsule_1232x706.png")

    small = crop(wide, (900, 230, 3300, 1134), (462, 174))
    small = Image.blend(small, Image.new("RGB", small.size, (2, 2, 6)), 0.55)
    save(put(small, 372, (231, 87)), "small_capsule_462x174.png")

    vertical = shade(crop(tall, (0, 260, 1600, 2176), (748, 896)), "bottom", 0.85, 0.45)
    save(put(grain(vertical), 600, (374, 735)), "vertical_capsule_748x896.png")

    library = shade(crop(tall, (0, 0, 1600, 2400), (600, 900)), "bottom", 0.85, 0.45)
    save(put(grain(library), 500, (300, 735)), "library_capsule_600x900.png")

    save(hero, "library_hero_3840x1240.png")

    logo, _ = title(1100)
    box = Image.new("RGBA", (1280, 720), (0, 0, 0, 0))
    box.alpha_composite(logo, ((1280 - logo.width) // 2, (720 - logo.height) // 2))
    save(box, "library_logo_1280x720.png")

    icon = crop(tall, (772, 440, 1092, 760), (184, 184))
    icon = icon.point(lambda v: min(255, int(v * 1.35)))
    save(icon, "community_icon_184x184.jpg")

    back = crop(wide, (0, 0, 3840, 2160), (1438, 810)).filter(ImageFilter.GaussianBlur(2))
    save(Image.blend(back, Image.new("RGB", back.size, (5, 6, 12)), 0.6), "page_background_1438x810.png")

    save(crop(wide, (0, 0, 3840, 2160), (1920, 1080)), "trailer_vorschaubild_1920x1080.png")


if __name__ == "__main__":
    main()
