# Texturen für die Tatortfotos: Wunden auf den Rocketbox-Originalen (2048 -> 1024) und Blut-Abziehbilder.
import random, math, os, sys
from PIL import Image, ImageDraw, ImageFilter, ImageChops, ImageFont

scratch = sys.argv[1]
# Aufruf: python -I Tools/tatort_tex.py <Ordner mit den Rocketbox-Originalen: dl_neu/rb/<Figur>/ und rocketbox_dl/>
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', '_Project', 'Art', 'Tatort') + os.sep
os.makedirs(out, exist_ok=True)
N = 1024

def noise(size, cell, rng):
    w, h = max(2, size[0] // cell), max(2, size[1] // cell)
    img = Image.new('L', (w, h))
    img.putdata([rng.randrange(256) for _ in range(w * h)])
    return img.resize(size, Image.BICUBIC)

def fractal(size, rng):
    a = noise(size, 96, rng); b = noise(size, 32, rng); c = noise(size, 8, rng)
    return Image.blend(Image.blend(a, b, 0.4), c, 0.22)

def soft(size, rng):
    """Weiche, große Flecken ohne sichtbares Raster."""
    a = noise(size, 110, rng); b = noise(size, 44, rng)
    return Image.blend(a, b, 0.38).filter(ImageFilter.GaussianBlur(size[0] / 120))

def layer(size=(N, N)):
    return Image.new('RGBA', size, (0, 0, 0, 0))

def over(base, lay, blur=0):
    if blur: lay = lay.filter(ImageFilter.GaussianBlur(blur))
    return Image.alpha_composite(base, lay)

def blob(d, rng, x, y, r, colour, n=14):
    """Unregelmäßiger Fleck."""
    pts = []
    k1, k2, p1, p2 = rng.randrange(2, 4), rng.randrange(5, 8), rng.uniform(0, 6), rng.uniform(0, 6)
    n = 72
    for i in range(n):
        a = i / n * math.tau
        k = r * (1 + 0.2 * math.sin(a * k1 + p1) + 0.1 * math.sin(a * k2 + p2) + rng.uniform(-0.03, 0.03))
        pts.append((x + math.cos(a) * k, y + math.sin(a) * k))
    d.polygon(pts, fill=colour)

def drip(d, rng, x, y, length, width, colour=(84, 4, 6, 238)):
    """Ein Rinnsal nach unten mit Tropfen am Ende."""
    for i in range(int(length)):
        k = i / max(1, length)
        x += rng.uniform(-0.6, 0.6)
        w = max(0.8, width * (1 - k * 0.55) + rng.uniform(-0.4, 0.4))
        d.ellipse([x - w, y - w, x + w, y + w], fill=colour)
        y += 1
    d.ellipse([x - width, y - width, x + width, y + width * 1.6], fill=colour)

def spray(d, rng, x, y, spread, count, size=4, colour=(92, 5, 7, 230)):
    for i in range(count):
        a, r = rng.uniform(0, math.tau), abs(rng.gauss(0, spread))
        s = max(0.6, rng.expovariate(1.6) * size)
        px, py = x + math.cos(a) * r, y + math.sin(a) * r
        d.ellipse([px - s, py - s, px + s, py + s], fill=colour)

# ---------------------------------------------------------------- Gesichter

EYES, MOUTH = ((440, 288), (584, 288)), (512, 416)

def load(path):
    return Image.open(path).convert('RGB').resize((N, N), Image.LANCZOS).convert('RGBA')

def pallor(img, amount, rng):
    """Fahl und fleckig; wirkt nur auf Hautfarben, nicht auf Haare oder Schwarz."""
    rgb = img.convert('RGB')
    r, g, b = rgb.split()
    skin = ImageChops.subtract(r, b).point(lambda v: 255 if v > 18 else 0)
    bright = r.point(lambda v: 255 if v > 90 else 0)
    mask = ImageChops.multiply(skin, bright).filter(ImageFilter.GaussianBlur(3)).point(lambda v: int(v * amount))
    grey = rgb.convert('L')
    dead = Image.merge('RGB', (grey.point(lambda v: int(v * 0.93)), grey.point(lambda v: int(v * 0.94)), grey.point(lambda v: int(v * 0.90))))
    blot = soft(rgb.size, rng).point(lambda v: max(0, min(190, int((v - 120) * 2.4))))
    dead = Image.composite(ImageChops.multiply(dead, Image.new('RGB', rgb.size, (182, 150, 178))), dead, blot)
    return Image.composite(dead, rgb, mask).convert('RGBA')

def bruise(img, rng, x, y, r, strength=190):
    for colour, scale, alpha in (((132, 92, 40), 1.45, strength // 3), ((86, 30, 74), 1.0, strength // 2), ((48, 8, 34), 0.55, strength // 2)):
        l = layer(); d = ImageDraw.Draw(l)
        for i in range(5):
            blob(d, rng, x + rng.gauss(0, r * 0.25), y + rng.gauss(0, r * 0.2), r * scale * rng.uniform(0.5, 0.85), colour + (alpha,))
        img = over(img, l, r * 0.28)
    return img

def gash(img, rng, x0, y0, x1, y1, width):
    """Offene Platzwunde: gerötete Ränder, dunkler Spalt, Blut läuft heraus."""
    steps = 24
    pts = [(x0 + (x1 - x0) * i / steps + rng.uniform(-2, 2), y0 + (y1 - y0) * i / steps + rng.uniform(-2.5, 2.5)) for i in range(steps + 1)]
    for colour, w, blur in (((150, 45, 45, 190), width * 3.0, 5), ((126, 8, 10, 245), width * 1.7, 1.2), ((34, 0, 2, 255), width * 0.8, 0.6)):
        l = layer(); d = ImageDraw.Draw(l)
        for i in range(steps):
            k = math.sin((i + 0.5) / steps * math.pi)
            d.line([pts[i], pts[i + 1]], fill=colour, width=max(1, int(w * (0.3 + k))))
        img = over(img, l, blur)
    l = layer(); d = ImageDraw.Draw(l)
    for i in range(2, steps - 1, 5):
        drip(d, rng, pts[i][0], pts[i][1], rng.randrange(30, 190), rng.uniform(2.2, width * 0.75))
    return over(img, l, 0.8)

def nose_and_mouth(img, rng, heavy):
    l = layer(); d = ImageDraw.Draw(l)
    for dx in (-13, 13):
        drip(d, rng, MOUTH[0] + dx, MOUTH[1] - 52, rng.randrange(40, 60), 5.5)
    blob(d, rng, MOUTH[0] + 14, MOUTH[1] + 10, 17, (96, 4, 8, 235))
    for i in range(5 if heavy else 2):
        drip(d, rng, MOUTH[0] + rng.randrange(-34, 34), MOUTH[1] + rng.randrange(6, 18), rng.randrange(40, 180 if heavy else 90), rng.uniform(3, 7))
    spray(d, rng, MOUTH[0], MOUTH[1] + 40, 52, 180 if heavy else 60, 2.2)
    return over(img, l, 0.8)

def swollen_eye(img, rng, i):
    ex, ey = EYES[i]
    img = bruise(img, rng, ex, ey + 4, 46, 250)
    return img

def dirt(img, rng, strength=110):
    l = layer()
    m = soft((N, N), rng).point(lambda v: max(0, min(255, int((v - 124) * 2.6))) * strength // 255)
    l.paste((48, 36, 26, 255), (0, 0, N, N), m)
    return over(img, l)

def face_dead(path, seed):
    rng = random.Random(seed)
    img = pallor(load(path), 0.92, rng)
    img = swollen_eye(img, rng, 0)
    img = bruise(img, rng, EYES[1][0], EYES[1][1] + 14, 26, 170)
    img = bruise(img, rng, 424, 372, 34, 190)
    img = gash(img, rng, 548, 205, 600, 248, 9)
    img = gash(img, rng, 404, 330, 452, 366, 6)
    img = nose_and_mouth(img, rng, True)
    l = layer(); d = ImageDraw.Draw(l)
    spray(d, rng, 560, 240, 70, 260, 2.4)
    return over(img, l, 0.6)

def face_beaten(path, seed):
    rng = random.Random(seed)
    img = pallor(load(path), 0.35, rng)
    img = swollen_eye(img, rng, 0)
    img = bruise(img, rng, 604, 368, 36, 200)
    img = gash(img, rng, 422, 232, 462, 214, 5)
    img = nose_and_mouth(img, rng, False)
    l = layer(); d = ImageDraw.Draw(l)
    for ex, ey in EYES:  # verlaufene Schminke, Tränenspuren
        drip(d, rng, ex + rng.randrange(-8, 8), ey + 12, rng.randrange(70, 120), 3.5, (26, 20, 24, 130))
    img = over(img, l, 2.2)
    return dirt(img, rng, 90)

def clothes(path, seed, amount, chest=(512, 420)):
    """Kleidung mit großem durchgebluteten Fleck, Spritzern und Dreck."""
    rng = random.Random(seed)
    img = load(path)
    img = dirt(img, rng, 120)
    if amount > 0:
        cx, cy = chest
        for colour, r, blur, a in (((74, 4, 6), 150, 26, 200), ((62, 2, 4), 100, 9, 240), ((38, 0, 2), 55, 6, 235)):
            l = layer(); d = ImageDraw.Draw(l)
            for i in range(9):
                blob(d, rng, cx + rng.gauss(0, r * 0.45), cy + rng.gauss(30, r * 0.6), r * amount * rng.uniform(0.35, 0.8), colour + (a,))
            for i in range(8):
                drip(d, rng, cx + rng.gauss(0, r * 0.6), cy + rng.uniform(0, r), rng.uniform(60, 260) * amount, rng.uniform(3, 10), colour + (a,))
            img = over(img, l, blur * 0.35)
    l = layer(); d = ImageDraw.Draw(l)
    for i in range(int(34 * amount) + 6):
        x, y = rng.randrange(N), rng.randrange(N)
        spray(d, rng, x, y, 26, rng.randrange(20, 90), 2.8, (70, 3, 5, 220))
    return over(img, l, 0.7)

# ---------------------------------------------------------------- Abziehbilder

def paint_blood(mask, rng):
    """Aus einer Maske wird Blut: in der Mitte dick und fast schwarz, am Rand heller und durchscheinend."""
    deep = mask.filter(ImageFilter.GaussianBlur(mask.width / 40))
    var = fractal(mask.size, rng)
    r = Image.new('L', mask.size); g = Image.new('L', mask.size); b = Image.new('L', mask.size)
    thick = ImageChops.multiply(deep, var.point(lambda v: 150 + v * 105 // 255))
    r = thick.point(lambda v: 128 - v * 86 // 255)
    g = thick.point(lambda v: 9 - v * 8 // 255)
    b = thick.point(lambda v: 10 - v * 8 // 255)
    a = ImageChops.multiply(mask, var.point(lambda v: 215 + v * 40 // 255))
    return Image.merge('RGBA', (r, g, b, a))

def save(img, name):
    img.save(out + name + '.png')
    print(name)

def decals():
    rng = random.Random(5)
    # Lache
    m = Image.new('L', (N, N), 0); d = ImageDraw.Draw(m)
    blob(d, rng, 512, 512, 250, 255, 22)
    for i in range(16):
        a = rng.uniform(0, math.tau); r = rng.uniform(170, 290)
        blob(d, rng, 512 + math.cos(a) * r, 512 + math.sin(a) * r, rng.uniform(40, 110), 255)
    spray(d, rng, 512, 512, 230, 420, 6, 255)
    save(paint_blood(m.filter(ImageFilter.GaussianBlur(5)).point(lambda v: 255 if v > 90 else v * 2), rng), 'blut_lache')
    # Spritzer
    m = Image.new('L', (N, N), 0); d = ImageDraw.Draw(m)
    for i in range(3):
        x, y = rng.randrange(300, 720), rng.randrange(300, 600)
        spray(d, rng, x, y, 150, 420, 5, 255)
        for j in range(14):
            px, py = x + rng.gauss(0, 120), y + rng.gauss(0, 90)
            blob(d, rng, px, py, rng.uniform(8, 26), 255, 10)
            drip(d, rng, px, py, rng.uniform(40, 300), rng.uniform(3, 8), 255)
    save(paint_blood(m.filter(ImageFilter.GaussianBlur(1.2)), rng), 'blut_spritzer')
    # Handabdruck, nach unten weggerutscht
    m = Image.new('L', (N, N), 0); d = ImageDraw.Draw(m)
    d.ellipse([370, 430, 650, 720], fill=255)
    for (x0, y0, x1, y1, w) in ((400, 470, 290, 230, 72), (460, 450, 420, 130, 76), (530, 445, 545, 110, 76), (600, 460, 660, 160, 68), (640, 620, 790, 500, 74)):
        d.line([x0, y0, x1, y1], fill=255, width=w)
        d.ellipse([x1 - w / 2, y1 - w / 2, x1 + w / 2, y1 + w / 2], fill=255)
    holes = soft((N, N), rng).point(lambda v: max(165, min(255, 255 - (v - 122) * 4)))
    m = ImageChops.multiply(m, holes)
    d = ImageDraw.Draw(m)
    for i in range(16):
        x = rng.randrange(390, 630)
        drip(d, rng, x, 660 + rng.randrange(-30, 40), rng.uniform(80, 320), rng.uniform(5, 17), 200)
    save(paint_blood(m.filter(ImageFilter.GaussianBlur(3)), rng), 'blut_hand')
    # Schleifspur
    m = Image.new('L', (N, N), 0); d = ImageDraw.Draw(m)
    for i in range(130):
        x = 512 + rng.gauss(0, 95); y = rng.uniform(0, 500); length = rng.uniform(200, 700)
        d.line([x, y, x + rng.uniform(-30, 30), min(N, y + length)], fill=rng.randrange(90, 255), width=rng.randrange(3, 22))
    blob(d, rng, 512, 900, 130, 255, 20)
    spray(d, rng, 512, 800, 200, 260, 5, 255)
    save(paint_blood(m.filter(ImageFilter.GaussianBlur(4)), rng), 'blut_schleif')
    # Schrift an der Wand
    for name, text, size in (('blut_platz4', 'PLATZ 4', 205), ('blut_schau', 'SCHAU HIN', 165)):
        m = Image.new('L', (N, 512), 0); d = ImageDraw.Draw(m)
        font = ImageFont.truetype('C:/Windows/Fonts/segoepr.ttf', size)
        x = (N - d.textlength(text, font=font)) / 2
        for ch in text:
            y = 90 + rng.randrange(-26, 26)
            for k in range(3):
                d.text((x + rng.randrange(-5, 5), y + rng.randrange(-5, 5)), ch, font=font, fill=255, stroke_width=7, stroke_fill=255)
            if ch != ' ':
                drip(d, rng, x + d.textlength(ch, font=font) * rng.uniform(0.25, 0.75), y + size * 0.85, rng.uniform(40, 190), rng.uniform(5, 11), 255)
            x += d.textlength(ch, font=font)
        save(paint_blood(m.filter(ImageFilter.GaussianBlur(1.5)), rng), name)
    # Pappschild
    card = Image.new('RGB', (768, 480), (158, 124, 84))
    card = ImageChops.multiply(card, Image.merge('RGB', [noise((768, 480), 6, rng).point(lambda v: 200 + v * 55 // 255)] * 3))
    d = ImageDraw.Draw(card)
    big = ImageFont.truetype('C:/Windows/Fonts/segoeprb.ttf', 150)
    small = ImageFont.truetype('C:/Windows/Fonts/segoepr.ttf', 84)
    d.text((384, 150), 'PLATZ 4', font=big, fill=(20, 14, 12), anchor='mm')
    d.text((384, 340), 'ich lebe noch', font=small, fill=(20, 14, 12), anchor='mm')
    l = layer((768, 480)); ld = ImageDraw.Draw(l)
    spray(ld, rng, 640, 400, 70, 190, 4)
    blob(ld, rng, 90, 420, 60, (80, 4, 6, 215))
    save(over(card.convert('RGBA'), l, 0.8), 'schild')

raw = scratch + '/dl_neu/rb/'
old = scratch + '/rocketbox_dl/'
save(face_dead(raw + 'Male_Adult_08/m014_head_color.tga', 11), 'm014_head_tot')
save(clothes(raw + 'Male_Adult_08/m014_body_color.tga', 12, 1.15), 'm014_body_tot')
save(face_dead(raw + 'Female_Adult_01/f001_head_color.tga', 21), 'f001_head_tot')
save(clothes(raw + 'Female_Adult_01/f001_body_color.tga', 22, 1.0), 'f001_body_tot')
save(face_beaten(old + 'f007_head_color.tga', 31), 'f007_head_verletzt')
save(clothes(old + 'f007_body_color.tga', 32, 0.4), 'f007_body_verletzt')
save(face_dead(raw + 'Female_Adult_12/f012_head_color.tga', 51), 'f012_head_tot')
save(clothes(raw + 'Female_Adult_12/f012_body_color.tga', 52, 0.8), 'f012_body_tot')
# Unversehrte Fassungen für die Aufnahmen von Ahnungslosen
for src, name in ((raw + 'Male_Adult_08/m014', 'm014'), (raw + 'Female_Adult_01/f001', 'f001'),
                  (raw + 'Female_Adult_12/f012', 'f012')):
    for part in ('head', 'body'):
        save(load(f'{src}_{part}_color.tga').convert('RGB'), f'{name}_{part}_heil')
# Haare und Wimpern (mit Alphakanal)
for src, name in ((raw + 'Male_Adult_08/m014', 'm014'), (raw + 'Female_Adult_01/f001', 'f001'),
                  (raw + 'Female_Adult_12/f012', 'f012'), (old + 'f007', 'f007')):
    hair = Image.open(f'{src}_opacity_color.tga').convert('RGBA').resize((N, N), Image.LANCZOS)
    if name == 'f012':  # der Pony liegt im Blitzlicht wie ein schwarzer Balken über den Augen
        alpha = hair.getchannel('A'); ImageDraw.Draw(alpha).rectangle([0, 535, 500, 670], fill=0); hair.putalpha(alpha)
    save(hair, f'{name}_opacity')
decals()
