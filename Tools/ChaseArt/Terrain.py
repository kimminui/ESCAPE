"""Pixel art sources for the shared collision tiles and the three industrial sets."""

from random import Random

from Pixel import Image


INK = "#151727"
DARK = "#24283e"
RECESS = "#32364e"
STEEL = "#424861"
MID = "#555d77"
EDGE = "#717d96"
LIT = "#9cafc4"

MINT_DARK = "#287f76"
MINT = "#4bd2af"
MINT_LIT = "#b9ffda"

RUST = "#744756"
AMBER = "#e8834c"
AMBER_LIT = "#ffd388"

SLICK_DARK = "#3e2958"
SLICK = "#745086"
SLICK_LIGHT = "#ae84c1"
SLICK_GLINT = "#e1b4d7"


def _tile():
    return Image(32, 32)


def _clear(a, x, y, w, h):
    for row in range(y, y + h):
        i = 4 * (row * a.w + x)
        a.data[i:i + 4 * w] = bytes(4 * w)


def _bolt(a, x, y):
    a.rect(x, y, 3, 3, INK)
    a.pixel(x, y, EDGE)
    a.pixel(x + 1, y + 1, MID)


def _floor(cap):
    a = _tile()
    left, right = cap == "left", cap == "right"
    lo, hi = (1 if left else 0), (31 if right else 32)
    a.rect(lo, 2, hi - lo, 30, INK)
    a.rect(lo + int(left), 3, hi - lo - int(left) - int(right), 28, DARK)
    a.rect(lo + int(left), 7, hi - lo - int(left) - int(right), 12, RECESS)
    a.rect(lo + 4, 12, hi - lo - 8, 12, DARK)
    a.rect(lo + 5, 13, hi - lo - 10, 9, STEEL)
    a.rect(lo + 6, 13, hi - lo - 12, 1, MID)
    a.rect(lo + 8, 16, hi - lo - 16, 2, RECESS)
    a.rect(lo + 8, 19, hi - lo - 16, 1, RECESS)
    a.rect(0, 6, 32, 2, STEEL)
    a.rect(0, 4, 32, 2, EDGE)
    a.rect(0, 2, 32, 2, LIT)
    a.rect(0, 0, 32, 2, INK)
    if left:
        _clear(a, 0, 0, 2, 8)
        _clear(a, 2, 0, 3, 2)
        a.pixel(2, 2, INK)
        a.rect(2, 7, 2, 11, MID)
    if right:
        _clear(a, 30, 0, 2, 8)
        _clear(a, 27, 0, 3, 2)
        a.pixel(29, 2, INK)
        a.rect(28, 7, 2, 11, MID)
    _bolt(a, 6, 6)
    _bolt(a, 23, 6)
    a.rect(7, 27, 6, 1, RECESS)
    a.rect(17, 27, 9, 1, RECESS)
    return a


def _floor_fill():
    a = _tile()
    a.rect(0, 0, 32, 32, DARK)
    a.rect(1, 0, 1, 32, INK)
    a.rect(30, 0, 1, 32, INK)
    a.rect(0, 31, 32, 1, INK)
    a.rect(2, 1, 28, 1, RECESS)
    a.rect(3, 2, 1, 28, RECESS)
    a.rect(5, 6, 22, 20, INK)
    a.rect(6, 7, 20, 18, RECESS)
    a.rect(7, 8, 18, 1, STEEL)
    for y in (12, 15, 18, 21):
        a.rect(9, y, 14, 1, DARK)
    return a


def _wall(corner=None):
    a = _tile()
    a.rect(0, 0, 32, 32, INK)
    a.rect(2, 0, 28, 32, RECESS)
    a.rect(4, 0, 2, 32, STEEL)
    a.rect(26, 0, 2, 32, STEEL)
    a.rect(7, 3, 18, 25, DARK)
    a.polygon([(9, 4), (22, 4), (24, 6), (24, 23), (20, 27), (9, 27)], MID)
    a.polygon([(11, 6), (21, 6), (22, 7), (22, 22), (18, 25), (11, 25)], STEEL)
    a.rect(13, 9, 1, 12, RECESS)
    a.rect(17, 9, 1, 12, RECESS)
    a.rect(21, 9, 1, 10, RECESS)
    _bolt(a, 5, 1)
    _bolt(a, 24, 27)
    if corner:
        x = 0 if corner == "left" else 28
        a.rect(0, 0, 32, 7, INK)
        a.rect(1, 1, 30, 3, EDGE)
        a.rect(1, 4, 30, 2, MID)
        _clear(a, x, 0, 4, 6)
        # Third pixel joins the vertical line under the bevel.
        a.pixel(3 if corner == "left" else 28, 5, EDGE)
    return a


def _jump(block):
    a = _tile()
    a.polygon([(3, 0), (28, 0), (31, 3), (32, 32), (0, 32), (0, 3)], INK)
    a.rect(2, 6, 28, 24, STEEL)
    a.rect(3, 7, 26, 1, EDGE)
    a.rect(3, 9, 2, 20, RECESS)
    a.rect(27, 9, 2, 20, RECESS)
    if block:
        a.rect(6, 9, 20, 18, RECESS)
        a.rect(7, 10, 18, 16, DARK)
        a.line(8, 11, 23, 24, MID, 2)
        a.line(23, 11, 8, 24, MID, 2)
        a.line(8, 11, 20, 21, EDGE)
        a.line(23, 11, 11, 21, EDGE)
        a.rect(13, 15, 6, 5, INK)
        a.rect(14, 16, 4, 3, EDGE)
        a.rect(15, 17, 2, 1, RECESS)
        for x in (3, 26):
            _bolt(a, x, 8)
            _bolt(a, x, 25)
    else:
        a.rect(8, 10, 16, 17, RECESS)
        a.polygon([(9, 11), (15, 11), (15, 16), (19, 16), (19, 21),
                   (23, 21), (23, 25), (9, 25)], MID)
        a.rect(9, 11, 6, 1, EDGE)
        a.rect(15, 16, 4, 1, EDGE)
        a.rect(19, 21, 4, 1, EDGE)
        _bolt(a, 3, 17)
        _bolt(a, 26, 17)
    a.rect(2, 3, 28, 4, MINT_DARK)
    a.rect(2, 2, 28, 3, MINT)
    a.rect(3, 1, 26, 2, MINT_LIT)
    for x in (7, 14, 21):
        a.rect(x, 5, 4, 1, MINT)
    return a


def _shutter():
    a = Image(96, 32)
    a.polygon([(6, 0), (89, 0), (95, 6), (95, 27), (91, 32),
               (4, 32), (0, 27), (0, 6)], INK)
    a.rect(2, 7, 92, 19, RECESS)
    a.rect(4, 8, 88, 17, STEEL)
    a.rect(6, 3, 84, 3, EDGE)
    a.rect(6, 6, 84, 1, MID)
    for i, y in enumerate((8, 13, 18)):
        a.rect(7, y, 82, 3, MID)
        a.rect(7, y + 3, 82, 1, DARK)
        for x in (11 + i * 3, 25 + i * 4, 60 + i * 3, 80 - i * 4):
            a.rect(x, y, 7, 1, EDGE)
    for x in (3, 89):
        a.rect(x, 7, 4, 18, RECESS)
        _bolt(a, x, 10)
        _bolt(a, x, 21)
    a.rect(4, 24, 88, 5, RUST)
    a.rect(5, 25, 86, 3, AMBER)
    a.rect(5, 28, 86, 1, AMBER_LIT)
    for x in range(9, 88, 12):
        a.polygon([(x, 24), (x + 3, 24), (x + 6, 28), (x + 3, 28)], RUST)
    # Split chevrons point from the lower edge into the empty space.
    for x in (26, 46, 66):
        a.line(x, 26, x + 2, 29, AMBER_LIT)
        a.line(x + 2, 29, x + 4, 26, AMBER_LIT)
    return a


def _sticky(part):
    a = _tile()
    lo = 1 if part == "left" else 0
    hi = 31 if part == "right" else 32
    start_y = 31 if part == "left" else 26
    end_y = 31 if part == "right" else 26
    outline = [(lo, start_y), (4, 27), (7, 25), (11, 25), (14, 22),
               (21, 22), (23, 25), (27, 24), (hi - 1, end_y),
               (hi, 32), (lo, 32)]
    a.polygon(outline, SLICK_DARK)
    a.polygon([(lo + (4 if lo else 0), 30), (8, 27), (12, 27),
               (16, 24), (20, 24), (23, 27), (27, 26),
               (hi - (5 if hi < 32 else 1), 28), (hi - (5 if hi < 32 else 1), 30)], SLICK)
    a.rect(14, 24, 6, 1, SLICK_GLINT)
    a.rect(11, 26, 3, 1, SLICK_LIGHT)
    a.rect(20, 28, 5, 1, SLICK_LIGHT)
    a.rect(7, 29, 4, 1, SLICK_LIGHT)
    a.pixel(23, 26, SLICK_GLINT)
    if part != "left":
        a.rect(0, 26, 2, 6, SLICK_DARK)
        a.rect(0, 28, 3, 3, SLICK)
    if part != "right":
        a.rect(30, 26, 2, 6, SLICK_DARK)
        a.rect(29, 28, 3, 3, SLICK)
    if part == "left":
        a.pixel(1, 28, SLICK_LIGHT)
        a.rect(3, 25, 2, 1, SLICK)
    elif part == "right":
        a.pixel(30, 28, SLICK_LIGHT)
        a.pixel(28, 24, SLICK)
    else:
        a.rect(6, 24, 2, 1, SLICK)
        a.pixel(4, 22, SLICK)
    return a


def _checkpoint(active):
    a = Image(64, 96)
    light = "#bbc8ff" if active else "#686c88"
    tone = "#7c8cf3" if active else "#525368"
    shade = "#414d91" if active else "#383952"
    # Floor bracket with frame centered at the same pivot in both states.
    a.polygon([(8, 88), (15, 84), (49, 84), (55, 89), (55, 95), (8, 95)], INK)
    a.rect(12, 90, 40, 4, RECESS)
    a.rect(16, 86, 32, 3, MID)
    a.rect(14, 89, 35, 1, EDGE)
    a.rect(21, 54, 22, 35, INK)
    a.rect(24, 55, 16, 31, STEEL)
    a.rect(26, 55, 3, 31, MID)
    a.rect(30, 57, 6, 27, RECESS)
    a.rect(31, 61, 3, 20, shade)
    a.rect(32, 62, 1, 15, tone)
    a.polygon([(17, 30), (22, 25), (43, 25), (47, 29), (47, 55),
               (42, 60), (22, 60), (17, 55)], INK)
    a.polygon([(19, 31), (23, 27), (42, 27), (45, 30), (45, 54),
               (41, 58), (23, 58), (19, 54)], STEEL)
    a.rect(24, 31, 17, 21, RECESS)
    a.polygon([(32, 31), (41, 41), (32, 51), (23, 41)], INK)
    a.polygon([(32, 34), (39, 41), (32, 48), (25, 41)], shade)
    if active:
        a.line(28, 40, 31, 43, light, 2)
        a.line(31, 43, 36, 37, light, 2)
        a.rect(28, 12, 9, 4, tone)
        a.rect(30, 12, 5, 1, light)
        a.line(14, 23, 19, 19, shade)
        a.line(45, 19, 50, 23, shade)
    else:
        a.rect(28, 40, 9, 2, tone)
    a.rect(27, 53, 11, 2, tone)
    a.rect(29, 53, 7, 1, light)
    _bolt(a, 20, 30)
    _bolt(a, 42, 52)
    return a


def _exit(opened):
    a = Image(64, 96)
    a.polygon([(4, 95), (4, 20), (9, 11), (18, 5), (46, 5), (55, 11),
               (60, 20), (60, 95), (49, 95), (49, 27), (42, 21),
               (22, 21), (15, 27), (15, 95)], INK)
    a.polygon([(6, 93), (6, 21), (11, 13), (19, 8), (45, 8), (53, 13),
               (58, 21), (58, 93), (51, 93), (51, 26), (43, 19),
               (21, 19), (13, 26), (13, 93)], STEEL)
    a.line(8, 72, 8, 22, MID)
    a.line(8, 22, 13, 15, MID)
    a.line(13, 15, 20, 10, EDGE)
    a.rect(21, 10, 22, 2, EDGE)
    a.line(43, 10, 51, 15, EDGE)
    a.line(51, 15, 55, 22, MID)
    a.line(56, 22, 56, 72, MID)
    if opened:
        a.rect(15, 29, 2, 57, "#6571bf")
        a.rect(47, 29, 2, 57, "#6571bf")
        a.rect(15, 34, 1, 31, "#c4c7ff")
        a.rect(48, 34, 1, 31, "#c4c7ff")
        a.rect(20, 84, 24, 1, "#58609f")
        a.rect(17, 88, 30, 1, "#898fe2")
    else:
        a.polygon([(15, 26), (22, 21), (42, 21), (49, 26),
                   (49, 92), (15, 92)], DARK)
        a.rect(17, 27, 30, 64, RECESS)
        a.rect(18, 28, 13, 62, STEEL)
        a.rect(33, 28, 13, 62, STEEL)
        a.rect(31, 26, 2, 67, INK)
        for y in range(31, 88, 14):
            a.rect(19, y, 10, 1, MID)
            a.rect(35, y, 10, 1, MID)
            a.rect(19, y + 7, 10, 5, RECESS)
            a.rect(35, y + 7, 10, 5, RECESS)
        a.rect(27, 53, 10, 7, INK)
        a.rect(29, 54, 6, 4, "#706584")
    a.rect(24, 13, 16, 7, INK)
    a.rect(26, 15, 12, 3, "#9aa6ff" if opened else "#706584")
    a.rect(28, 15, 8, 1, "#dedaff" if opened else MID)
    for x in (8, 53):
        _bolt(a, x, 30)
        _bolt(a, x, 79)
    a.rect(3, 92, 58, 4, INK)
    a.rect(5, 92, 54, 2, MID)
    return a


BACKGROUNDS = {
    # Ceiling, haze, distant silhouettes, shadows, frames, accents, low light.
    "Intake": ("#111222", "#242638", "#1c1e30", "#16172a", "#24283b", "#353853", "#48496b"),
    "Shaft": ("#101224", "#25243d", "#1b1b31", "#16162b", "#24233b", "#373553", "#514b68"),
    "Filters": ("#130f1d", "#302338", "#221a2b", "#191323", "#2d2237", "#403048", "#533b58"),
}


def _mix(c1, c2, weight):
    a = bytes.fromhex(c1[1:])
    b = bytes.fromhex(c2[1:])
    return tuple(round(x + (y - x) * weight) for x, y in zip(a, b))


def _atmosphere(name):
    a = Image(640, 360)
    ceiling, haze, silhouette, shadow, frame, accent, light = BACKGROUNDS[name]
    for y in range(0, a.h, 3):
        weight = max(0, 1 - abs(y - 154) / 168)
        a.rect(0, y, a.w, 3, _mix(ceiling, haze, weight * .88))
    # A narrow belt of barely visible flecks softens the bands without
    # introducing texture where the action is read.
    rand = Random(101 + list(BACKGROUNDS).index(name))
    for _ in range(580):
        y = rand.randrange(27, 300)
        x = rand.randrange(a.w)
        if rand.randrange(3) == 0:
            color = _mix(ceiling, accent, .37)
            a.rect(x, y, rand.choice((1, 1, 2, 3)), 1, color)
        else:
            a.pixel(x, y, _mix(ceiling, silhouette, .72))
    for y, thickness in ((189, 2), (195, 1), (275, 1), (283, 3)):
        a.rect(0, y, a.w, thickness, silhouette)
    return a


def _angle_panel(a, x, y, w, h, base, lip, inset):
    a.polygon([(x + 8, y), (x + w - 8, y), (x + w, y + 8), (x + w, y + h),
               (x, y + h), (x, y + 8)], base)
    a.line(x, y + 9, x + 8, y + 1, lip)
    a.rect(x + 8, y + 1, w - 16, 1, lip)
    a.line(x + w - 8, y + 1, x + w, y + 9, lip)
    a.rect(x + 3, y + 12, w - 6, h - 15, inset)


def _far(name):
    a = _atmosphere(name)
    ceiling, haze, silhouette, shadow, frame, accent, light = BACKGROUNDS[name]
    if name == "Intake":
        for x in range(-46, 650, 122):
            a.rect(x, 64, 17, 199, silhouette)
            a.rect(x + 1, 65, 1, 185, frame)
            a.polygon([(x + 11, 76), (x + 70, 64), (x + 106, 64),
                       (x + 106, 71), (x + 70, 71), (x + 11, 87)], silhouette)
        a.polygon([(0, 242), (62, 222), (111, 222), (111, 234), (189, 234), (189, 215),
                   (278, 215), (278, 227), (354, 227), (354, 239), (440, 239),
                   (440, 222), (552, 222), (552, 235), (640, 239), (640, 360),
                   (0, 360)], silhouette)
        for x, y in ((81, 228), (227, 222), (253, 222), (401, 238), (496, 229)):
            a.rect(x, y, 10, 2, frame)
    elif name == "Shaft":
        for x in range(4, 637, 79):
            a.rect(x, 0, 8, 288, silhouette)
            a.rect(x + 2, 0, 1, 288, frame)
            a.rect(x + 8, 88 + x % 28, 71, 3, silhouette)
            a.line(x + 8, 134 + x % 20, x + 78, 155 + x % 20, silhouette, 3)
            a.rect(x + 8, 183 + x % 29, 71, 3, silhouette)
            a.line(x + 8, 212 + x % 20, x + 78, 232 + x % 20, silhouette, 3)
        for x in (73, 489):
            for y in range(116, 278, 37):
                a.rect(x, y, 78, 2, frame)
                for notch in range(x + 1, x + 70, 9):
                    a.rect(notch, y + 2, 1, 3, silhouette)
    else:
        for x in range(-21, 650, 85):
            a.rect(x, 40, 13, 233, silhouette)
            a.rect(x + 1, 42, 1, 220, frame)
            a.ellipse(x + 14, 92 + x % 14, 66, 135, silhouette)
            a.rect(x + 14, 154 + x % 14, 66, 120, silhouette)
            a.ellipse(x + 20, 93 + x % 14, 55, 9, frame)
        for y in (126, 157, 184):
            a.rect(0, y, 640, 2, shadow)
    return a


def _beam_grid(a, positions, shadow, frame):
    a.rect(0, 17, 640, 5, shadow)
    a.rect(0, 22, 640, 1, frame)
    a.rect(0, 43, 640, 5, shadow)
    a.rect(0, 47, 640, 1, frame)
    for x in positions:
        a.line(x, 23, x + 31, 44, shadow, 3)
        a.line(x + 32, 43, x + 62, 23, shadow, 3)


def _window(a, x, y, w, h, shadow, frame, accent, light):
    _angle_panel(a, x, y, w, h, shadow, accent, frame)
    a.rect(x + 5, y + 13, w - 10, 1, accent)
    a.rect(x + 5, y + h - 6, w - 10, 1, accent)
    a.rect(x + 1, y + h, w - 2, 3, shadow)
    pane = (w - 12) // 3
    for i in range(3):
        xx = x + 6 + i * pane
        a.line(xx + 1, y + 33, xx + 13, y + 17, accent)
        a.line(xx + 1, y + 42, xx + 12, y + 27, accent)
        a.rect(xx + pane - 2, y + 13, 2, h - 18, shadow)
    a.rect(x + 17, y + 5, min(17, w - 32), 2, light)


def _pipe(a, points, shadow, frame, accent):
    for (x, y), (xx, yy) in zip(points, points[1:]):
        a.line(x, y, xx, yy, shadow, 13)
        a.line(x, y, xx, yy, frame, 9)
        if x == xx:
            a.line(x - 2, y, xx - 2, yy, accent)
        elif y == yy:
            a.line(x, y - 2, xx, yy - 2, accent)
        else:
            a.line(x, y - 2, xx, yy - 2, accent)
    for x, y in points[1:-1]:
        a.rect(x - 4, y - 4, 8, 8, frame)
        a.pixel(x - 2, y - 2, accent)


def _panel(a, x, y, w, h, shadow, frame, accent, light):
    a.rect(x, y, w, h, shadow)
    a.rect(x + 2, y + 2, w - 4, h - 4, frame)
    a.rect(x + 3, y + 3, w - 6, 1, accent)
    for i in range(x + 5, x + w - 4, 6):
        a.rect(i, y + 7, 3, 2, light if (i + y) % 7 < 2 else accent)
    a.rect(x + 6, y + h - 9, w - 12, 5, shadow)
    a.rect(x + 8, y + h - 7, (w - 16) // 2, 1, accent)


def _mid(name):
    a = Image(640, 360)
    _, _, silhouette, shadow, frame, accent, light = BACKGROUNDS[name]
    _beam_grid(a, range(-16, 654, 63), shadow, frame)
    if name == "Intake":
        _pipe(a, [(-13, 76), (118, 76), (132, 89), (132, 161), (141, 170), (193, 170)],
              shadow, frame, accent)
        _pipe(a, [(368, 209), (527, 209), (542, 194), (542, 87), (550, 79), (660, 79)],
              shadow, frame, accent)
        for x, y, w in ((42, 110, 76), (175, 93, 129), (329, 96, 127), (558, 112, 64)):
            _window(a, x, y, w, 64, shadow, frame, accent, light)
            a.rect(x + 4, y + 67, 3, 27, shadow)
            a.rect(x + w - 7, y + 67, 3, 25, shadow)
        _panel(a, 102, 203, 40, 27, shadow, frame, accent, light)
        _panel(a, 486, 191, 31, 24, shadow, frame, accent, light)
        for x, y in ((152, 67), (472, 70)):
            a.rect(x, 46, 1, y - 46, shadow)
            a.rect(x - 14, y, 29, 6, shadow)
            a.rect(x - 10, y + 4, 21, 2, light)
    elif name == "Shaft":
        # Hoist rails run past the preview so the shaft reads vertically.
        for x in (128, 159, 275, 361, 478, 509):
            a.rect(x - 4, 17, 12, 343, shadow)
            a.rect(x, 18, 3, 342, frame)
            a.rect(x + 1, 19, 1, 341, accent)
        for x in (293, 306, 336, 349):
            a.rect(x, 6, 2, 218, shadow)
            a.rect(x, 8, 1, 215, frame)
        for y in (70, 129, 192, 253):
            a.rect(114, y, 64, 5, shadow)
            a.rect(116, y + 1, 60, 1, frame)
            a.rect(465, y + 15, 58, 5, shadow)
            a.rect(467, y + 16, 54, 1, frame)
        _angle_panel(a, 283, 105, 74, 88, shadow, accent, frame)
        a.rect(289, 122, 62, 64, silhouette)
        for x in range(291, 350, 9):
            a.rect(x, 122, 2, 63, frame)
        a.rect(282, 184, 78, 4, accent)
        _panel(a, 367, 179, 28, 26, shadow, frame, accent, light)
        for x in (177, 453):
            a.rect(x, 95, 11, 10, shadow)
            a.rect(x + 3, 98, 5, 2, light)
    else:
        _pipe(a, [(-8, 92), (66, 92), (80, 112), (80, 197)],
              shadow, frame, accent)
        _pipe(a, [(212, 126), (212, 94), (225, 78), (453, 78), (471, 94), (471, 198)],
              shadow, frame, accent)
        for x, y, w, h in ((69, 132, 88, 134), (171, 111, 114, 161),
                            (358, 121, 104, 140), (479, 145, 103, 116)):
            a.ellipse(x, y, w, 31, shadow)
            a.rect(x, y + 14, w, h - 29, shadow)
            a.ellipse(x, y + h - 30, w, 30, shadow)
            a.rect(x + 3, y + 16, w - 6, h - 33, frame)
            a.ellipse(x + 3, y + 3, w - 6, 25, frame)
            a.rect(x + 7, y + 23, 3, h - 45, accent)
            a.rect(x + w - 15, y + 23, 8, h - 45, silhouette)
            a.ellipse(x + 17, y + 6, w - 34, 4, accent)
            a.rect(x + 4, y + 32, w - 8, 2, accent)
            a.rect(x + 4, y + h - 36, w - 8, 2, accent)
            _panel(a, x + w // 2 - 15, y + 51, 30, 25, shadow, frame, accent, light)
        _pipe(a, [(145, 220), (292, 220), (307, 239), (368, 239)],
              shadow, frame, accent)
        _pipe(a, [(552, 207), (600, 207), (613, 196), (613, 127), (651, 127)],
              shadow, frame, accent)
    return a


def _near(name):
    a = Image(640, 360)
    ceiling, _, _, shadow, frame, accent, _ = BACKGROUNDS[name]
    # Framing stays close to the top and outer edges of the playfield.
    a.rect(0, 0, 640, 8, shadow)
    a.rect(0, 7, 640, 1, frame)
    if name == "Intake":
        columns = [(-14, 34), (610, 34)]
    elif name == "Shaft":
        columns = [(-10, 36), (593, 45)]
    else:
        columns = [(-10, 30), (596, 41)]
    for x, w in columns:
        a.polygon([(x, 0), (x + w + 22, 0), (x + w + 22, 10), (x + w, 33),
                   (x + w, 289), (x + w - 5, 297), (x, 297)], shadow)
        a.rect(x + 4, 0, 4, 291, ceiling)
        a.rect(x + w - 9, 34, 2, 248, frame)
        a.line(x + w - 8, 34, x + w + 15, 13, frame, 2)
        for y in range(68, 271, 53):
            a.rect(x + w - 13, y, 8, 3, ceiling)
            a.rect(x + w - 12, y, 5, 1, accent)
    a.rect(0, 313, 640, 47, ceiling)
    a.rect(0, 314, 640, 1, shadow)
    for x in range(18, 620, 31):
        a.rect(x, 321 + x % 4, 17, 1, shadow)
    return a


def build(out):
    sprites = (
        ("GroundTop", _floor("center")),
        ("GroundLeft", _floor("left")),
        ("GroundRight", _floor("right")),
        ("GroundFill", _floor_fill()),
        ("Wall", _wall()),
        ("WallCornerLeft", _wall("left")),
        ("WallCornerRight", _wall("right")),
        ("JumpCrate", _jump(True)),
        ("JumpStep", _jump(False)),
        ("SlideShutter", _shutter()),
        ("StickyLeft", _sticky("left")),
        ("StickyMiddle", _sticky("middle")),
        ("StickyRight", _sticky("right")),
        ("CheckpointInactive", _checkpoint(False)),
        ("CheckpointActive", _checkpoint(True)),
        ("ExitClosed", _exit(False)),
        ("ExitOpen", _exit(True)),
    )
    layers = []
    for i, (name, art) in enumerate(sprites):
        out.sprite("Terrain", name, art, pivot=(.5, 0))
        # Give each terrain sprite its own editable layer on one transparent
        # atlas, with no overlap between cells or label art to remove.
        if i < 13:
            x, y = (i % 8) * 48, (i // 8) * 48
            if i >= 10:
                x += 48  # Leave SlideShutter's extra 48 pixels in its row.
        else:
            x, y = (i - 13) * 80, 100
        layers.append((name, Image(400, 196).blit(art, x, y)))
    out.source("Terrain", "CommonTerrain", layers)

    for name in BACKGROUNDS:
        layers = [("Far", _far(name)), ("Mid", _mid(name)), ("Near", _near(name))]
        for layer, art in layers:
            out.sprite("Backgrounds", name + layer, art)
        out.source("Backgrounds", name, layers)
