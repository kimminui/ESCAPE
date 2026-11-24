"""Original art and sound for the Intake forest-to-city chase: backdrops, terrain, camp props and the two friends."""

import math
from random import Random

import Audio
import Characters as C
from Pixel import Image, rgb

W, H = 640, 360
# The camera frames the ground top 69 px below the backdrop centre, so silhouettes stand on this row.
HORIZON = 249

SKY = ("#070b17", "#0b1326", "#111c36", "#1a2747")
STAR = "#c9d6ff"


# ---------------------------------------------------------------- helpers

def lerp_color(a, b, t):
    a, b = rgb(a), rgb(b)
    return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


def wrap_rect(img, x, y, w, h, color):
    for dx in (-W, 0, W):
        img.rect(x + dx, y, w, h, color)


def wrap_poly(img, points, color):
    for dx in (-W, 0, W):
        img.polygon([(px + dx, py) for px, py in points], color)


def wrap_ellipse(img, x, y, w, h, color):
    for dx in (-W, 0, W):
        img.ellipse(x + dx, y, w, h, color)


def ridge(seed, x, base, amplitude, periods=(1, 2, 3, 5)):
    """Height of a horizontally periodic ridge so every backdrop tiles without a seam."""
    rng = Random(seed)
    value = 0.0
    for p in periods:
        phase = rng.uniform(0, math.tau)
        value += math.sin(math.tau * p * x / W + phase) / p
    return base - amplitude * value


def sky(img, seed, glow=None):
    for y in range(H):
        t = min(1.0, y / HORIZON)
        stops = SKY
        k = t * (len(stops) - 1)
        i = min(int(k), len(stops) - 2)
        color = lerp_color(stops[i], stops[i + 1], k - i)
        if glow and y > HORIZON - 70:
            color = lerp_color(color, glow, min(1.0, (y - (HORIZON - 70)) / 90) * 0.55)
        img.rect(0, y, W, 1, color)
    rng = Random(seed)
    for _ in range(70):
        x, y = rng.randrange(W), rng.randrange(150)
        img.pixel(x, y, STAR if rng.random() < 0.3 else "#6f7fae")


def moon(img, x, y):
    for r in (30, 24, 19):
        img.ellipse(x - r, y - r, 2 * r, 2 * r, (233, 230, 207, 14))
    img.ellipse(x - 14, y - 14, 28, 28, "#e9e6cf")
    img.ellipse(x - 6, y - 8, 7, 6, "#cfcab0")
    img.ellipse(x + 3, y + 2, 5, 4, "#cfcab0")


def pine(img, x, base, height, width, color, light=None):
    layers = max(3, height // 22)
    for i in range(layers):
        top = base - height + i * height // (layers + 1)
        bottom = top + height // layers + 18
        half = width * (i + 2) // (layers + 2)
        wrap_poly(img, [(x, top), (x + half, bottom), (x - half, bottom)], color)
        if light:
            wrap_poly(img, [(x, top + 2), (x + half - 3, bottom - 2), (x + 2, bottom - 4)], light)
    wrap_rect(img, x - 2, base - 12, 4, 14, color)


def blend_columns(a, b, centre, spread, seed):
    """Left of the seam keeps a, right keeps b, with a dithered band where props of both zones overlap."""
    def cost(x):
        # Cut where neither layer has a silhouette (transparent layers) or where both skies match (opaque layers).
        total = 0
        for y in range(H):
            i = 4 * (y * W + x)
            pa, pb = a.data[i:i + 4], b.data[i:i + 4]
            if pa[3] == 255 and pb[3] == 255:
                total += sum(abs(p - q) for p, q in zip(pa[:3], pb[:3]))
            else:
                total += (pa[3] + pb[3]) * 3
        return total

    seam = min(range(centre - spread, centre + spread), key=lambda x: (cost(x), abs(x - centre)))
    out = Image(W, H)
    for y in range(H):
        row = 4 * y * W
        out.data[row:row + 4 * seam] = a.data[row:row + 4 * seam]
        out.data[row + 4 * seam:row + 4 * W] = b.data[row + 4 * seam:row + 4 * W]
    return out


# ---------------------------------------------------------------- backdrops

def forest_far(glow=None, seed=3):
    img = Image(W, H)
    sky(img, seed, glow)
    moon(img, 470, 70)
    for x in range(W):
        top = round(ridge(seed, x, HORIZON - 62, 18))
        img.rect(x, top, 1, H - top, "#141f35")
    for x in range(0, W, 9):
        top = round(ridge(seed + 1, x, HORIZON - 40, 14))
        pine(img, x + Random(x).randint(-3, 3), top + 30, 46 + Random(x * 7).randint(0, 20), 12, "#10192d")
    return img


def forest_mid(seed=11):
    img = Image(W, H)
    rng = Random(seed)
    for x in range(10, W, 34):
        x += rng.randint(-8, 8)
        h = rng.randint(110, 170)
        pine(img, x, HORIZON + 6, h, rng.randint(22, 32), "#0d1628", "#152238")
    # Low mist between the tree rows.
    for y in range(HORIZON - 30, HORIZON + 4):
        a = max(0, 60 - abs(y - (HORIZON - 12)) * 4)
        img.rect(0, y, W, 1, (90, 110, 150, a))
    return img


def trunk(img, x, width, color, rim, top=60):
    wrap_rect(img, x, top, width, HORIZON + 4 - top, color)
    wrap_rect(img, x + width - 3, top, 2, HORIZON + 4 - top, rim)
    rng = Random(x)
    for y in range(top + 6, HORIZON, 9):
        wrap_rect(img, x + rng.randint(2, max(2, width - 6)), y, 3, 1, "#060b14")
    wrap_poly(img, [(x - 8, HORIZON + 4), (x + 2, HORIZON - 10), (x + 6, HORIZON + 4)], color)
    wrap_poly(img, [(x + width - 6, HORIZON + 4), (x + width - 2, HORIZON - 12), (x + width + 10, HORIZON + 4)], color)


def bush_row(img, seed, color, light, count=14, y=HORIZON + 2):
    rng = Random(seed)
    for _ in range(count):
        x, w, h = rng.randrange(W), rng.randint(26, 54), rng.randint(14, 26)
        wrap_ellipse(img, x, y - h, w, h + 6, color)
        wrap_ellipse(img, x + 4, y - h + 2, w // 2, h // 2, light)


def forest_near(seed=21):
    img = Image(W, H)
    rng = Random(seed)
    for x in range(30, W - 20, 110):
        trunk(img, x + rng.randint(-20, 20), rng.randint(16, 26), "#080e19", "#1f3038", top=rng.randint(0, 40))
    bush_row(img, seed, "#09121c", "#13222a")
    return img


def outskirts_far(seed=5):
    img = forest_far(glow="#5a3c3a", seed=seed)
    # Faint city glow and a pylon line on the far hills.
    for x in range(40, W, 160):
        top = round(ridge(seed, x, HORIZON - 62, 18)) - 34
        wrap_poly(img, [(x, top), (x + 6, top + 40), (x - 6, top + 40)], "#1a2236")
        wrap_rect(img, x - 10, top + 8, 20, 2, "#1a2236")
    return img


def street_light(img, x, base, height):
    wrap_rect(img, x, base - height, 3, height, "#1a2030")
    wrap_rect(img, x, base - height, 14, 3, "#1a2030")
    wrap_rect(img, x + 10, base - height + 3, 6, 3, "#f3d28c")
    for r in range(18, 0, -3):
        wrap_ellipse(img, x + 13 - r, base - height + 4 - r // 2, 2 * r, r, (243, 210, 140, 10))


def outskirts_mid(seed=13):
    img = Image(W, H)
    rng = Random(seed)
    for x in range(20, W, 70):
        if rng.random() < 0.55:
            pine(img, x + rng.randint(-10, 10), HORIZON + 6, rng.randint(80, 130), 22, "#0d1628", "#152238")
    for x in range(60, W, 160):
        wrap_rect(img, x, HORIZON - 130, 4, 136, "#141a28")
        wrap_rect(img, x - 12, HORIZON - 124, 28, 3, "#141a28")
    # Sagging wires between the poles.
    for x in range(60, W, 160):
        for dx in range(160):
            sag = round(10 * math.sin(math.pi * dx / 160))
            img.pixel((x + dx) % W, HORIZON - 122 + sag, "#202838")
    for x in range(110, W, 160):
        street_light(img, x, HORIZON + 4, 92)
    return img


def outskirts_near(seed=23):
    img = Image(W, H)
    bush_row(img, seed, "#0a131c", "#152430", count=8)
    # Guard rail on short posts.
    wrap_rect(img, 0, HORIZON - 18, W, 4, "#3a4150")
    wrap_rect(img, 0, HORIZON - 18, W, 1, "#6a7488")
    for x in range(8, W, 40):
        wrap_rect(img, x, HORIZON - 16, 4, 20, "#232a36")
    rng = Random(seed)
    for x in range(90, W, 210):
        y = HORIZON - 60
        wrap_rect(img, x + 10, y + 20, 3, 44, "#232a36")
        wrap_rect(img, x, y, 24, 20, "#1e4a3a")
        wrap_rect(img, x + 2, y + 2, 20, 2, "#8fd0b0")
        wrap_rect(img, x + 4, y + 8, 4 + rng.randint(4, 12), 2, "#8fd0b0")
    return img


def skyline(img, seed, base, min_h, max_h, color, window, density):
    rng = Random(seed)
    x = 0
    while x < W:
        w = rng.randint(28, 60)
        h = rng.randint(min_h, max_h)
        wrap_rect(img, x, base - h, w, h + 8, color)
        if rng.random() < 0.3:
            wrap_rect(img, x + w // 2 - 1, base - h - 14, 2, 14, color)
        for wy in range(base - h + 6, base - 6, 9):
            for wx in range(x + 4, x + w - 5, 7):
                if rng.random() < density:
                    wrap_rect(img, wx, wy, 3, 4, window if rng.random() < 0.8 else "#7fc8c8")
        x += w + rng.randint(0, 6)


def city_far(seed=7):
    img = Image(W, H)
    sky(img, seed, glow="#6a4038")
    moon(img, 470, 70)
    skyline(img, seed, HORIZON - 20, 60, 140, "#111a2e", "#c69a5a", 0.18)
    return img


def city_mid(seed=17):
    img = Image(W, H)
    skyline(img, seed, HORIZON + 6, 120, 200, "#0c1322", "#e0b066", 0.28)
    rng = Random(seed)
    for x in range(30, W, 120):
        # Fire escapes zigzag down the nearer buildings.
        top = HORIZON - rng.randint(120, 170)
        for y in range(top, HORIZON - 20, 28):
            wrap_rect(img, x, y, 34, 2, "#26324a")
            img.line(x + 4, y, x + 30, y + 28, "#26324a")
    return img


def city_near(seed=27):
    img = Image(W, H)
    rng = Random(seed)
    for x in range(0, W, 160):
        wrap_rect(img, x + 8, HORIZON - 150, 18, 154, "#0a0f1a")
        wrap_rect(img, x + 22, HORIZON - 150, 2, 154, "#2b3850")
        wrap_rect(img, x + 26, HORIZON - 90, 70, 6, "#1b2433")
        wrap_rect(img, x + 26, HORIZON - 90, 70, 1, "#465670")
    for x in range(60, W, 200):
        wrap_rect(img, x, HORIZON - 26, 52, 30, "#1c3a34")
        wrap_rect(img, x - 2, HORIZON - 30, 56, 5, "#2a5248")
    for x in range(0, W, 3):
        y = HORIZON - 200 + round(6 * math.sin(math.tau * x / W * 2))
        img.pixel(x, y, "#1e2738")
    return img


BACKDROPS = {
    "Forest": (forest_far, forest_mid, forest_near),
    "Outskirts": (outskirts_far, outskirts_mid, outskirts_near),
    "City": (city_far, city_mid, city_near),
}


# ---------------------------------------------------------------- terrain

def ground_top(city):
    img = Image(32, 32)
    rng = Random(91 if city else 90)
    if city:
        img.rect(0, 0, 32, 32, "#2b2f3b")
        img.rect(0, 0, 32, 4, "#5c6374")
        img.rect(0, 0, 32, 1, "#8b93a6")
        img.rect(4, 14, 14, 2, "#c9a64a")
        for _ in range(24):
            img.pixel(rng.randrange(32), rng.randrange(5, 32), "#3a3f4d")
    else:
        img.rect(0, 0, 32, 32, "#3a2b29")
        img.rect(0, 0, 32, 5, "#2b4434")
        img.rect(0, 0, 32, 2, "#46704f")
        for x in range(0, 32, 3):
            img.rect(x, 0, 1, rng.randint(1, 3), "#6f9a6a")
        for _ in range(18):
            img.pixel(rng.randrange(32), rng.randrange(7, 32), "#54413a")
    return img


def ground_fill(city):
    img = Image(32, 32)
    rng = Random(93 if city else 92)
    img.rect(0, 0, 32, 32, "#1f222b" if city else "#2a201e")
    for _ in range(20):
        img.pixel(rng.randrange(32), rng.randrange(32), "#2b2f3a" if city else "#3a2c28")
    if not city:
        img.line(3, 6, 12, 14, "#33261f")
        img.line(20, 20, 29, 25, "#33261f")
    return img


def stump():
    img = Image(32, 32)
    img.polygon([(3, 32), (6, 26), (6, 8), (26, 8), (26, 26), (29, 32)], "#2b1a16")
    img.rect(7, 9, 18, 22, "#5a3a2a")
    img.rect(9, 9, 3, 22, "#77503a")
    img.ellipse(6, 4, 20, 9, "#2b1a16")
    img.ellipse(7, 5, 18, 7, "#b88a5c")
    img.ellipse(11, 6, 10, 4, "#8a6440")
    img.pixel(16, 8, "#5a3a2a")
    img.rect(20, 12, 2, 16, "#3c271d")
    return img


def barrier():
    img = Image(32, 32)
    img.polygon([(2, 32), (8, 10), (8, 4), (24, 4), (24, 10), (30, 32)], "#141824")
    img.polygon([(4, 31), (10, 11), (10, 5), (22, 5), (22, 11), (28, 31)], "#a7a9b2")
    for i, y in enumerate(range(8, 30, 6)):
        img.rect(9 - i, y, 14 + 2 * i, 3, "#c4473f")
    img.rect(10, 5, 12, 1, "#e2e4ea")
    return img


def log_bar():
    img = Image(96, 32)
    img.rect(2, 4, 92, 24, "#1d120f")
    img.rect(4, 6, 88, 20, "#5c3b2a")
    img.rect(4, 6, 88, 4, "#7d553c")
    for x in range(10, 90, 13):
        img.rect(x, 12, 6, 1, "#3c271d")
        img.rect(x + 4, 18, 7, 1, "#3c271d")
    img.ellipse(84, 5, 12, 22, "#1d120f")
    img.ellipse(85, 6, 10, 20, "#b88a5c")
    img.ellipse(88, 11, 4, 10, "#8a6440")
    img.polygon([(30, 4), (36, -2), (40, 4)], "#5c3b2a")
    img.rect(60, 26, 3, 6, "#3c271d")
    return img


def log_cover():
    img = Image(32, 32)
    rng = Random(7)
    img.rect(0, 0, 32, 32, "#0d1410")
    for x in range(0, 32, 6):
        img.rect(x + rng.randint(0, 2), 0, 3, 32, "#1a241c")
    for _ in range(10):
        x, y = rng.randrange(32), rng.randrange(32)
        img.line(x, y, x + rng.randint(-6, 6), y + 5, "#2b3a2a")
    for _ in range(6):
        img.pixel(rng.randrange(32), rng.randrange(32), "#3f5a3a")
    return img


def platform_tile():
    img = Image(32, 32)
    img.rect(0, 0, 32, 32, "#3d3a34")
    img.rect(0, 0, 32, 4, "#4f7a55")
    img.rect(0, 0, 32, 1, "#7fb07a")
    for y, offset in ((8, 0), (18, 8), (28, 3)):
        img.rect(0, y, 32, 1, "#25231f")
        for x in range(offset, 32, 16):
            img.rect(x, y - 9, 1, 9, "#25231f")
    img.rect(2, 5, 12, 1, "#5e5a50")
    return img


def slab_tile():
    img = Image(32, 32)
    img.rect(0, 0, 32, 32, "#545b66")
    img.rect(0, 0, 32, 3, "#8a93a2")
    img.rect(0, 29, 32, 3, "#363b45")
    rng = Random(5)
    for _ in range(14):
        img.pixel(rng.randrange(32), rng.randrange(3, 29), "#666e7a")
    img.rect(30, 3, 1, 26, "#3e444e")
    return img


def drain_tile():
    img = Image(32, 32)
    img.rect(0, 0, 32, 32, "#0b0f16")
    img.rect(0, 24, 32, 8, "#18323a")
    img.rect(0, 24, 32, 1, "#3a7078")
    img.rect(6, 27, 8, 1, "#2c5860")
    return img


def swamp(part):
    # 32x16 with the ground line at row 6; mud sinks below the grass edge and bubbles sit on top.
    img = Image(32, 16)
    left = 6 if part == "left" else 0
    right = 26 if part == "right" else 32
    # Olive mud sits a little above the grass line so its edges match the slowdown area at a glance.
    img.rect(left, 4, right - left, 12, "#3b4a1f")
    img.rect(left, 4, right - left, 2, "#7d8f3a")
    img.rect(left, 6, right - left, 1, "#56662a")
    for x in range(left + 2, right - 3, 7):
        img.rect(x, 9, 4, 1, "#6f8034")
        img.rect(x + 3, 12, 3, 1, "#2c3818")
    if part == "left":
        img.polygon([(0, 16), (0, 5), (7, 5), (5, 9), (7, 16)], "#3a2b29")
        img.rect(0, 4, 7, 2, "#46704f")
        img.rect(6, 4, 1, 12, "#1d240f")
    if part == "right":
        img.polygon([(32, 16), (32, 5), (25, 5), (27, 9), (25, 16)], "#3a2b29")
        img.rect(25, 4, 7, 2, "#46704f")
        img.rect(25, 4, 1, 12, "#1d240f")
    rng = Random(len(part))
    for _ in range(3):
        x = rng.randrange(left + 2, right - 4)
        img.ellipse(x, 1, 4, 4, "#8fa046")
        img.pixel(x + 1, 1, "#d2df8a")
    return img


def lamp(on):
    img = Image(16, 16)
    img.rect(5, 0, 6, 3, "#2a2f3c")
    img.ellipse(3, 3, 10, 10, "#141824")
    img.ellipse(4, 4, 8, 8, "#ff5a3c" if on else "#5a2a28")
    if on:
        img.ellipse(0, 0, 16, 16, (255, 120, 80, 70))
        img.rect(6, 5, 2, 2, "#ffd6b0")
    return img


def street_light_prop():
    img = Image(32, 160)
    img.rect(14, 20, 4, 140, "#1c2230")
    img.rect(15, 20, 1, 140, "#3c4658")
    img.rect(14, 18, 14, 3, "#1c2230")
    img.rect(22, 21, 8, 3, "#f3d28c")
    for r in range(14, 0, -2):
        img.ellipse(26 - r, 22 - r // 3, 2 * r, r, (243, 210, 140, 12))
    img.rect(11, 154, 10, 6, "#151a24")
    return img


def fence_prop():
    img = Image(192, 64)
    for x in (0, 96, 188):
        img.rect(x, 0, 4, 64, "#2a3140")
    img.rect(0, 2, 192, 2, "#3c4558")
    for x in range(-64, 192, 8):
        img.line(x, 4, x + 60, 64, (90, 100, 120, 150))
        img.line(x + 60, 4, x, 64, (90, 100, 120, 150))
    return img


def city_shutter():
    # A roll-up shop shutter: the hazard strip on the bottom edge marks the one-unit slide gap below it.
    img = Image(96, 32)
    img.rect(0, 0, 96, 32, "#1b1f29")
    img.rect(2, 0, 92, 26, "#5b6372")
    for y in range(2, 26, 4):
        img.rect(2, y, 92, 1, "#3c424f")
        img.rect(2, y + 1, 92, 1, "#7c8596")
    img.rect(2, 26, 92, 5, "#1b1f29")
    for x in range(2, 94, 8):
        img.polygon([(x, 31), (x + 4, 26), (x + 8, 26), (x + 4, 31)], "#e2b33c")
    img.rect(44, 20, 8, 3, "#2a2f3a")
    return img


def brick_tile():
    img = Image(32, 32)
    img.rect(0, 0, 32, 32, "#2a1f24")
    for row, y in enumerate(range(0, 32, 8)):
        offset = 0 if row % 2 == 0 else 8
        for x in range(-offset, 32, 16):
            img.rect(x + 1, y + 1, 14, 6, "#5a3434" if (x // 16 + row) % 3 else "#4c2c2e")
            img.rect(x + 1, y + 1, 14, 1, "#73463f")
    return img


def city_checkpoint(active):
    # A crossing signal at the city entrance; the light turns green once the restart point is saved.
    img = Image(64, 96)
    img.rect(30, 20, 4, 76, "#2a2f3a")
    img.rect(31, 20, 1, 76, "#4c5466")
    img.rect(22, 8, 20, 36, "#14171f")
    img.rect(23, 9, 18, 34, "#262b36")
    for i, (y, color_on) in enumerate(((12, "#ff5a3c"), (26, "#57e38a"))):
        lit = (i == 1) == active
        img.ellipse(26, y, 12, 12, "#0b0d12")
        img.ellipse(27, y + 1, 10, 10, color_on if lit else "#33363d")
        if lit:
            img.ellipse(18, y - 7, 28, 26, (*rgb(color_on)[:3], 60))
            img.rect(29, y + 3, 2, 2, "#ffffff")
    img.rect(24, 88, 16, 8, "#1b1f29")
    return img


def gate(opened):
    img = Image(96, 128)
    for x in (0, 80):
        img.rect(x, 0, 16, 128, "#2d2a30")
        img.rect(x + 2, 0, 12, 128, "#4a4450")
        img.rect(x, 0, 16, 6, "#5c5664")
    img.rect(0, 0, 96, 10, "#2d2a30")
    img.rect(2, 2, 92, 6, "#3e3944")
    if opened:
        # The leaf swings inward and lies flat against the right pillar.
        img.rect(72, 12, 8, 116, "#1f2c3a")
        for y in range(16, 124, 12):
            img.rect(72, y, 8, 2, "#5d7f9a")
    else:
        img.rect(16, 12, 64, 116, (20, 28, 38, 150))
        for x in range(18, 80, 8):
            img.rect(x, 12, 3, 116, "#3d5468")
            img.rect(x, 12, 1, 116, "#6f90aa")
        img.rect(16, 40, 64, 3, "#3d5468")
        img.rect(16, 96, 64, 3, "#3d5468")
        img.rect(44, 60, 8, 10, "#c9a64a")
    return img


# ---------------------------------------------------------------- characters

FRIEND_SWAP = {
    "#3e6b78": "#2a4a8a", "#6fa9af": "#3e6cc0", "#9acfc8": "#6d9ae0", "#b8dbcb": "#a8c6f0",
    "#487a7f": "#2f4f90", "#64a2a5": "#4774c4", "#6a9298": "#5f86c8", "#a0d5d0": "#9dbbe8",
    "#d8e9ce": "#cfe0fa", "#d09575": "#284170",
    "#29344c": "#3a2f2a", "#35455d": "#4a3c33", "#414461": "#5a4a3e", "#607087": "#7a6656",
}
HAT = "#2f5fb0"
HAT_LIT = "#6d9ae0"


def swap(img, table):
    lookup = {bytes(rgb(k)[:3]): bytes(rgb(v)[:3]) for k, v in table.items()}
    for i in range(0, len(img.data), 4):
        key = bytes(img.data[i:i + 3])
        if img.data[i + 3] and key in lookup:
            img.data[i:i + 3] = lookup[key]
    return img


def draw_cap(layer, head):
    x, y = head
    layer.polygon([(x - 7, y - 3), (x - 6, y - 8), (x - 2, y - 10), (x + 3, y - 10), (x + 7, y - 7), (x + 8, y - 3)], C.OUTLINE)
    layer.polygon([(x - 6, y - 4), (x - 5, y - 8), (x - 1, y - 9), (x + 3, y - 9), (x + 6, y - 6), (x + 7, y - 4)], HAT)
    layer.rect(x + 3, y - 4, 8, 2, C.OUTLINE)
    layer.rect(x + 4, y - 4, 6, 1, HAT)
    layer.rect(x - 3, y - 8, 5, 1, HAT_LIT)


def draw_hero(pose, layers):
    C.draw_player(pose, layers)


def draw_friend(pose, layers):
    far, leg, outfit, hair, face, near = layers
    C.draw_leg(far, pose.hips, pose.far_leg, True)
    C.draw_arm(far, pose.shoulder, pose.far_arm, True)
    C.draw_leg(leg, pose.hips, pose.near_leg, False)
    C.draw_torso(outfit, pose.shoulder, pose.hips)
    # A long coat hem instead of the hero's backpack keeps the silhouettes apart.
    sx, sy = pose.shoulder
    px, py = pose.hips
    outfit.polygon([(px - 6, py), (px + 5, py), (px + 6, py + 6), (px - 7, py + 6)], "#3e6b78")
    outfit.rect(px - 7, py + 6, 14, 1, C.OUTLINE)
    C.draw_head(face, pose.head, pose.face)
    draw_cap(face, pose.head)
    C.draw_arm(near, (sx - 2, sy + 1), pose.near_arm, False)
    for layer in layers:
        swap(layer, FRIEND_SWAP)


P = C.PlayerPose
SIT = [
    P((19, 46), (22, 37), (24, 28), (-4, 18), (27, 40, 31, 47), (26, 41, 30, 48), (24, 42, 27, 40), (22, 43, 26, 41)),
    P((19, 46), (22, 38), (24, 29), (-4, 18), (27, 40, 31, 47), (26, 41, 30, 48), (24, 43, 27, 40), (22, 44, 26, 41), "blink"),
]
STARTLE = [
    P((19, 46), (20, 37), (21, 28), (-6, 16), (27, 39, 31, 47), (26, 41, 30, 48), (16, 42, 13, 46), (24, 38, 28, 34), "startled"),
    P((19, 46), (19, 36), (20, 27), (-7, 15), (27, 39, 31, 47), (26, 41, 30, 48), (15, 42, 12, 46), (24, 36, 29, 31), "startled"),
]
STAND = [
    P((20, 42), (24, 33), (27, 25), (-8, 14), (26, 44, 27, 48), (22, 45, 21, 48), (26, 38, 29, 42), (22, 39, 26, 43), "startled"),
    P((21, 38), (24, 29), (27, 21), (-10, 13), (25, 43, 26, 48), (19, 43, 17, 48), (27, 34, 30, 37), (22, 35, 26, 39)),
    C.RUN[0],
]
WAVE = [
    P((21, 35), (23, 26), (25, 17), (-2, 22), (25, 42, 25, 47), (21, 42, 20, 47), (27, 33, 29, 36), (27, 20, 31, 13)),
    P((21, 35), (23, 26), (25, 17), (-2, 22), (25, 42, 25, 47), (21, 42, 20, 47), (27, 33, 29, 36), (28, 20, 34, 15)),
    P((21, 35), (23, 26), (25, 17), (-2, 22), (25, 42, 25, 47), (21, 42, 20, 47), (27, 33, 29, 36), (27, 20, 31, 13)),
    P((21, 35), (23, 26), (25, 17), (-2, 22), (25, 42, 25, 47), (21, 42, 20, 47), (27, 33, 29, 36), (26, 21, 27, 14)),
]
CLOSE = [
    P((21, 35), (24, 26), (27, 17), (-4, 20), (19, 42, 16, 47), (26, 42, 28, 47), (30, 28, 35, 27), (31, 29, 37, 28)),
    P((22, 35), (26, 27), (30, 18), (-4, 20), (19, 42, 15, 47), (27, 42, 30, 47), (32, 29, 38, 28), (33, 30, 39, 29)),
    P((21, 35), (23, 26), (25, 17), (-2, 22), (25, 42, 25, 47), (21, 42, 20, 47), (27, 33, 29, 36), (22, 32, 24, 38)),
]
REUNION = [C.IDLE[0], C.IDLE[2]]

LAYER_NAMES = ["Far limbs", "Near leg", "Outfit", "Hair", "Head", "Near arm"]


def sheet(poses, draw):
    w, h = 48, 56
    layers = [Image(w * len(poses), h) for _ in LAYER_NAMES]
    for i, pose in enumerate(poses):
        frame = [Image(w, h) for _ in LAYER_NAMES]
        draw(pose, frame)
        for layer, part in zip(layers, frame):
            layer.blit(part, i * w, 0)
    flat = Image(w * len(poses), h)
    for layer in layers:
        flat.blit(layer)
    return flat, layers


def blue_hat():
    img = Image(16, 16)
    draw_cap(img, (7, 13))
    return img


def monster_eyes():
    pose = C.ANTICIPATE[2]
    layers = [Image(96, 96) for _ in range(5)]
    C.draw_monster(pose, layers)
    flat = Image(96, 96)
    for layer in layers:
        flat.blit(layer)
    eyes = Image(96, 96)
    glow = {bytes(rgb(c)[:3]) for c in ("#ffdc9c", "#eec58a", "#fff1bb", "#f39875", "#ffba80")}
    for y in range(96):
        for x in range(96):
            i = 4 * (y * 96 + x)
            if bytes(flat.data[i:i + 3]) in glow and flat.data[i + 3]:
                eyes.rect(x - 1, y - 1, 3, 3, (255, 200, 120, 90))
                eyes.pixel(x, y, "#fff1bb")
    return eyes


def mud_splash(frame):
    # Same footprint and pivot as StickyFootEffect so it can replace it on the runner's feet.
    img = Image(40, 32)
    img.ellipse(10 - frame, 27, 20 + frame * 2, 4, (43, 52, 22, 230))
    img.polygon([(12 - frame, 29), (16, 24 - frame % 2), (20, 27), (25, 23 + frame % 2), (30 + frame, 29)], (75, 90, 38, 255))
    img.line(15, 29, 26, 29, (125, 143, 58, 255))
    rng = Random(frame * 7 + 3)
    for _ in range(4):
        # Droplets arc backward and fall as the loop advances.
        x = rng.randint(6, 16) - frame * 2
        y = 22 - rng.randint(0, 6) + frame * 2
        img.rect(x, y, 2, 2, (98, 112, 46, 255 - frame * 40))
        img.pixel(x, y, (168, 184, 96, 255 - frame * 40))
    return img


def danger_edge():
    # A red glow that fades toward the screen centre, with claw marks so it still reads in greyscale.
    img = Image(48, 180)
    for x in range(48):
        alpha = round(220 * (1 - x / 48) ** 1.6)
        img.rect(x, 0, 1, 180, (214, 52, 60, alpha))
    for y in (50, 62, 74, 106, 118, 130):
        img.line(2, y, 18, y - 10, (255, 196, 170, 200))
    return img


# ---------------------------------------------------------------- camp props

def campfire(frame):
    img = Image(48, 48)
    rng = Random(frame)
    img.ellipse(2, 26, 44, 22, (255, 150, 70, 40))
    for i, x in enumerate(range(6, 42, 7)):
        img.ellipse(x, 38, 9, 7, "#3b3a40")
        img.ellipse(x + 1, 38, 6, 3, "#6a6874")
    img.line(12, 40, 36, 34, "#4a2c20", 3)
    img.line(12, 34, 36, 40, "#5c3a28", 3)
    sway = [0, 2, -1, 1][frame]
    img.polygon([(14, 38), (18 + sway, 22), (22, 30), (24 + sway, 12), (28, 28), (31 - sway, 20), (34, 38)], "#e0582e")
    img.polygon([(18, 38), (22 + sway, 26), (24 + sway, 18), (27, 28), (30, 38)], "#f6a03c")
    img.polygon([(21, 38), (24 + sway, 28), (27, 38)], "#ffe08a")
    for _ in range(3):
        img.pixel(rng.randint(16, 32), rng.randint(6, 20), "#ffcf70")
    return img


def embers(frame):
    img = Image(64, 64)
    rng = Random(42)
    for _ in range(26):
        angle = rng.uniform(math.pi * 1.05, math.pi * 1.95)
        speed = rng.uniform(5, 9)
        x = 32 + math.cos(angle) * speed * frame
        y = 52 + math.sin(angle) * speed * frame + 0.8 * frame * frame
        color = "#ffd27a" if frame < 3 else "#e0582e" if frame < 5 else "#7a2c20"
        img.rect(x, y, 2 if frame < 3 else 1, 2 if frame < 3 else 1, color)
    return img


def bush():
    img = Image(64, 48)
    for x, y, w, h, c in ((2, 18, 30, 30, "#0e1a16"), (20, 8, 32, 40, "#12221c"), (38, 20, 26, 28, "#0e1a16")):
        img.ellipse(x, y, w, h, c)
    rng = Random(4)
    for _ in range(40):
        img.pixel(rng.randrange(6, 58), rng.randrange(10, 46), "#1f3a2c")
    return img


# ---------------------------------------------------------------- sound

def sounds():
    S = Audio.Score
    camp = S(4.0, loop=True)
    for i in range(10):
        camp.noise(i * 0.4, 0.8, 0.10, low=120, high=900, seed=300 + i)
    rng = Random(9)
    for _ in range(28):
        camp.noise(rng.uniform(0, 4), 0.03, rng.uniform(0.3, 0.6), low=1_500, high=7_000, seed=rng.randrange(10_000))

    rustle = S(0.6)
    for i in range(5):
        rustle.noise(i * 0.09, 0.16, 0.5, low=900, high=6_000, seed=500 + i)

    roar = S(1.3)
    roar.tone(0, 1.2, 140, 0.5, end=62, timbre=Audio.REED, decay=1.5, attack=0.05)
    roar.tone(0.02, 1.1, 96, 0.35, end=48, timbre=(1.0, 0.6, 0.4, 0.3), decay=1.8)
    roar.noise(0, 1.1, 0.55, low=90, high=1_400, seed=611)

    charge = S(0.9)
    charge.noise(0, 0.08, 0.9, low=1_200, high=7_000, seed=701)
    charge.tone(0.05, 0.8, 110, 0.45, end=70, timbre=Audio.REED, decay=2.2, attack=0.04)
    charge.noise(0.05, 0.75, 0.35, low=80, high=900, seed=702)

    clang = S(1.4)
    clang.tone(0, 1.3, 196, 0.35, timbre=Audio.BELL, decay=3, attack=0.002)
    clang.tone(0, 1.2, 311, 0.22, timbre=Audio.BELL, decay=3.5, attack=0.002)
    clang.noise(0, 0.12, 0.8, low=400, high=6_000, seed=801)
    clang.tone(0.2, 0.3, 80, 0.4, end=50, decay=8)

    steps = S(0.9, loop=True)
    for at in (0.0, 0.45):
        steps.tone(at, 0.16, 90, 0.7, end=48, decay=14)
        steps.noise(at, 0.1, 0.5, low=60, high=700, seed=int(at * 100) + 900)

    return {
        "CampAmbience": (camp, True),
        "BushRustle": (rustle, False),
        "MonsterRoar": (roar, False),
        "ChargeCue": (charge, False),
        "GateClose": (clang, False),
        "MonsterFootsteps": (steps, True),
    }


# ---------------------------------------------------------------- build

def build(out):
    for zone, (far, mid, near) in BACKDROPS.items():
        layers = [("Far", far()), ("Mid", mid()), ("Near", near())]
        for layer, art in layers:
            out.sprite("Forest", zone + layer, art)
        out.source("Forest", zone + "Backdrop", layers)

    for previous, zone, seed in (("Forest", "Outskirts", 61), ("Outskirts", "City", 62)):
        for index, layer in enumerate(("Far", "Mid", "Near")):
            a = out.images[previous + layer]
            b = out.images[zone + layer]
            out.sprite("Forest", f"{zone}{layer}In", blend_columns(a, b, W // 2, 70, seed + index))

    terrain = (
        ("ForestGroundTop", ground_top(False)), ("ForestGroundFill", ground_fill(False)),
        ("CityGroundTop", ground_top(True)), ("CityGroundFill", ground_fill(True)),
        ("Stump", stump()), ("RoadBarrier", barrier()), ("LowLog", log_bar()), ("LogCover", log_cover()),
        ("DryPlatform", platform_tile()), ("DrainSlab", slab_tile()), ("DrainCulvert", drain_tile()),
        ("WarningLampOff", lamp(False)), ("WarningLampOn", lamp(True)),
        ("StreetLight", street_light_prop()), ("Fence", fence_prop()),
        ("GateOpen", gate(True)), ("GateClosed", gate(False)),
        ("CampBush", bush()),
        ("CityShutter", city_shutter()), ("BrickWall", brick_tile()),
        ("CityCheckpointOff", city_checkpoint(False)), ("CityCheckpointOn", city_checkpoint(True)),
    )
    for name, art in terrain:
        out.sprite("Forest", name, art, pivot=(.5, 0))
    for part in ("left", "middle", "right"):
        out.sprite("Forest", "Swamp" + part.title(), swamp(part), pivot=(.5, 10 / 16))
    out.sprite("Forest", "BlueHat", blue_hat(), pivot=(.5, 3 / 16))

    hero = (("PlayerSit", SIT, 3, True), ("PlayerStartle", STARTLE, 6, False), ("PlayerStand", STAND, 6, False))
    friend = (("FriendSit", SIT, 3, True), ("FriendStartle", STARTLE, 6, False), ("FriendWave", WAVE, 8, True),
              ("FriendClose", CLOSE, 10, False), ("FriendReunion", REUNION, 3, True))
    for actions, draw in ((hero, draw_hero), (friend, draw_friend)):
        for name, poses, fps, loop in actions:
            flat, layers = sheet(poses, draw)
            out.sprite("Forest", name, flat, frame=(48, 56), pivot=(.5, 5 / 56), fps=fps, loop=loop)
            out.source("Forest", name, list(zip(LAYER_NAMES, layers)))

    out.sprite("Forest", "MonsterEyes", monster_eyes(), pivot=(.5, 7 / 96))
    out.sprite("Forest", "DangerEdge", danger_edge(), pivot=(0, .5))
    mud = Image(40 * 4, 32)
    for i in range(4):
        mud.blit(mud_splash(i), 40 * i, 0)
    out.sprite("Forest", "MudFootEffect", mud, frame=(40, 32), pivot=(.5, 2 / 32), fps=11, loop=True)
    fire = Image(48 * 4, 48)
    for i in range(4):
        fire.blit(campfire(i), 48 * i, 0)
    out.sprite("Forest", "Campfire", fire, frame=(48, 48), pivot=(.5, 8 / 48), fps=8, loop=True)
    burst = Image(64 * 6, 64)
    for i in range(6):
        burst.blit(embers(i), 64 * i, 0)
    out.sprite("Forest", "EmberBurst", burst, frame=(64, 64), pivot=(.5, 10 / 64), fps=12, loop=False)

    for name, (score, loop) in sounds().items():
        out.audio(name, score.wav(), loop=loop)
