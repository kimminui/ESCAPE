"""Original forest, roadside, and alley art for the continuous Intake course."""

from random import Random

from Pixel import Image


BACKGROUND_SIZE = (640, 360)
PALETTE_INK = "#141b28"


def _night_sky():
    canvas = Image(*BACKGROUND_SIZE)
    for y in range(0, canvas.h, 4):
        weight = min(1, y / 320) ** 1.5
        color = tuple(round(dark + weight * light) for dark, light in zip((14, 25, 44), (36, 43, 42)))
        canvas.rect(0, y, canvas.w, 4, color)
    rng = Random(88)
    for _ in range(84):
        x, y = rng.randrange(4, 636), rng.randrange(24, 228)
        canvas.pixel(x, y, rng.choice(("#7e96ad", "#526f87", "#a0aab7", "#405a74")))
        if y < 135 and rng.random() < .12:
            canvas.pixel(x - 1, y, "#435c74")
            canvas.pixel(x + 1, y, "#435c74")
    for x, y, width in ((20, 149, 140), (214, 107, 99), (435, 193, 166), (492, 76, 104)):
        canvas.polygon([(x, y + 7), (x + 21, y + 3), (x + 48, y), (x + width - 19, y + 4),
                        (x + width, y + 7), (x + 53, y + 10)], "#6c86a02d")
        canvas.rect(x + 18, y + 6, width - 30, 1, "#7b93aa28")
    return canvas


def _moon():
    canvas = Image(64, 64)
    canvas.ellipse(0, 0, 64, 64, "#a8c7dc13")
    canvas.ellipse(6, 6, 52, 52, "#a8c7dc20")
    canvas.ellipse(13, 13, 38, 38, "#abc5d0")
    canvas.ellipse(14, 15, 35, 34, "#ced9d6")
    for x, y, w, h in ((21, 25, 11, 7), (33, 36, 9, 6), (36, 20, 6, 4), (19, 35, 5, 6)):
        canvas.ellipse(x, y, w, h, "#b1c7ca")
    return canvas


def _pine(canvas, x, y, height, width, color, bark=None):
    canvas.rect(x - 2, y - height // 3, 5, height // 3, bark or color)
    for level in range(5):
        crown = y - height + level * height // 7
        half = width * (level + 3) // 14
        bottom = crown + 3 * height // 7
        canvas.polygon([(x, crown), (x + half, bottom - 4), (x + half // 4, bottom - 8),
                        (x + 2, bottom), (x - half // 3, bottom - 6), (x - half, bottom - 2)], color)


def _forest_far():
    canvas = Image(*BACKGROUND_SIZE)
    rng = Random(74)
    ridge = [(x, 245 + rng.randrange(-20, 21)) for x in range(0, 641, 40)]
    ridge[-1] = (640, ridge[0][1])
    canvas.polygon(ridge + [(640, 360), (0, 360)], "#334e5d")
    for step, baseline, shade, heights in ((15, 312, "#304958", (38, 116)), (21, 340, "#253c4b", (41, 127))):
        for x in range(0, 640, step):
            offset, height, width = rng.randrange(-6, 7), rng.randrange(*heights), rng.randrange(17, 45)
            for wrap in (-640, 0, 640):
                _pine(canvas, x + offset + wrap, baseline, height, width, shade)
    return canvas


def _forest_mid():
    canvas = Image(*BACKGROUND_SIZE)
    rng = Random(312)
    for x in (23, 76, 144, 229, 301, 333, 401, 475, 552, 605):
        height = rng.randrange(134, 245)
        _pine(canvas, x, 317, height, rng.randrange(54, 93), "#233c43", "#263b41")
    for x, lean, height in ((11, -10, 278), (181, 8, 255), (350, -14, 294), (525, 9, 258), (626, 13, 282)):
        for wrap in (-640, 0, 640):
            trunk = x + wrap
            top = 321 - height
            canvas.polygon([(trunk - 12, 321), (trunk - 3, 244), (trunk + lean - 3, top),
                            (trunk + lean + 6, top), (trunk + 10, 259), (trunk + 17, 321)], "#1a2b34")
            canvas.line(trunk - 3, 301, trunk + lean - 1, top + 14, "#294047", 2)
            for branch, direction in ((210, -1), (155, 1), (99, -1)):
                branch_x = trunk + direction * rng.randrange(31, 60)
                canvas.line(trunk + lean // 2, branch + 26, branch_x, branch - 13, "#1a2b34", 4)
                canvas.ellipse(branch_x - 25, branch - 22, 68, 27, "#1c3039")
    for x in range(4, 644, 10):
        height = rng.randrange(5, 24)
        canvas.ellipse(x - 8, 319 - height, 26, height + 8, "#1a3037")
    canvas.rect(0, 322, 640, 38, "#1a3037")
    return canvas


def _city_far():
    canvas = Image(*BACKGROUND_SIZE)
    rng = Random(523)
    x = 0
    while x < 640:
        width = min(rng.randrange(18, 68), 640 - x)
        top = rng.randrange(151, 274)
        color = rng.choice(("#2c4355", "#334b5c", "#3b5361"))
        canvas.rect(x, top, width, 360 - top, color)
        canvas.rect(x, top, width, 2, "#405968")
        if width >= 28 and rng.random() < .65:
            canvas.rect(x + 7, top - 10, width - 15, 10, color)
            if rng.random() < .44:
                canvas.rect(x + width // 2, top - 26, 1, 16, "#536a77")
                canvas.pixel(x + width // 2, top - 27, "#ba7773")
        for row in range(top + 12, 293, 10):
            for window in range(x + 6, x + width - 4, 8):
                if rng.random() < .30:
                    canvas.rect(window, row, 2, 3, rng.choice(("#677f86", "#8b8781", "#536f82")))
        x += width + rng.randrange(1, 4)
    return canvas


def _city_mid():
    canvas = Image(*BACKGROUND_SIZE)
    rng = Random(952)
    buildings = ((16, 90, 105, "#293144"), (130, 140, 64, "#283847"), (218, 116, 121, "#383442"),
                 (339, 174, 62, "#303d47"), (412, 73, 98, "#2a3948"), (530, 128, 95, "#393542"))
    for x, top, width, shade in buildings:
        canvas.rect(x, top + 12, width, 299 - top, shade)
        canvas.rect(x, top + 11, width, 6, "#46515d")
        canvas.rect(x + 4, top + 16, 4, 299 - top, "#43515d")
        canvas.rect(x + width - 8, top + 17, 8, 292 - top, "#202c38")
        canvas.rect(x + 11, top, width - 22, 11, "#24323f")
        for row in range(top + 36, 278, 31):
            canvas.rect(x + 8, row + 19, width - 16, 1, "#4f515857")
            for window in range(x + 15, x + width - 17, 23):
                canvas.rect(window, row, 11, 15, "#182936")
                lit = rng.random() < .22
                glass = "#ab8d68" if lit else "#415a68"
                canvas.rect(window + 2, row + 2, 7, 10, glass)
                canvas.rect(window + 5, row + 2, 1, 10, "#283542")
                canvas.rect(window + 2, row + 7, 7, 1, "#283542")
                canvas.rect(window - 1, row + 15, 13, 2, "#59606b")
        for door in range(x + 16, x + width - 28, 37):
            canvas.rect(door, 268, 25, 57, "#202b38")
            canvas.rect(door + 2, 271, 21, 43, "#364452")
            for slat in range(277, 314, 5):
                canvas.rect(door + 2, slat, 21, 1, "#53616c")
    return canvas


def _ground(road=False, fill=False):
    canvas = Image(32, 32)
    colors = ("#17222b", "#222c35", "#2f3c43", "#44535a") if road else (
        "#202328", "#322d2c", "#443735", "#5c4b43")
    canvas.rect(0, 0, 32, 32, colors[0] if fill else colors[1])
    rng = Random(642 if road else 87)
    for _ in range(52 if not fill else 25):
        x, y = rng.randrange(32), rng.randrange(32)
        line = rng.randrange(1, 5)
        shade = rng.choice(colors[0:3]) if fill else rng.choice(colors)
        for wrap in (-32, 0):
            canvas.rect(x + wrap, y, line, 1, shade)
    if not fill:
        canvas.rect(0, 0, 32, 2, colors[3])
        canvas.rect(0, 2, 32, 2, colors[2])
        for x, y in ((1, 2), (7, 4), (12, 2), (22, 4), (30, 2)):
            canvas.rect(x, y, 2, 1, colors[3])
        if road:
            canvas.rect(0, 7, 32, 1, "#596257")
        else:
            canvas.line(2, 10, 10, 14, "#695348")
            canvas.line(10, 14, 20, 10, "#695348")
            canvas.line(13, 13, 15, 19, "#695348")
    return canvas


def _stump():
    canvas = Image(32, 32)
    canvas.polygon([(4, 32), (7, 17), (4, 10), (8, 5), (25, 5), (28, 10), (24, 25), (30, 32)], PALETTE_INK)
    canvas.polygon([(6, 31), (10, 17), (7, 9), (25, 9), (22, 25), (27, 31)], "#5e4336")
    canvas.ellipse(5, 5, 23, 10, "#a88159")
    canvas.ellipse(8, 7, 16, 6, "#775542")
    canvas.ellipse(11, 8, 10, 3, "#ac8057")
    canvas.line(9, 16, 13, 27, "#785541", 2)
    canvas.line(19, 15, 16, 29, "#3e3331", 2)
    canvas.line(22, 19, 21, 27, "#8b6549")
    canvas.rect(5, 30, 6, 2, "#526346")
    canvas.rect(19, 30, 8, 2, "#465640")
    return canvas


def _stone():
    canvas = Image(48, 16)
    canvas.polygon([(1, 15), (4, 6), (11, 1), (37, 1), (45, 6), (48, 15)], PALETTE_INK)
    canvas.polygon([(4, 14), (6, 7), (14, 2), (35, 2), (44, 8), (46, 14)], "#626b64")
    canvas.polygon([(4, 14), (20, 9), (40, 9), (46, 14)], "#424c4e")
    canvas.line(12, 2, 35, 2, "#adc0a1")
    canvas.line(10, 4, 27, 4, "#86977e")
    canvas.line(28, 4, 33, 8, "#93a08f")
    canvas.rect(8, 11, 8, 2, "#526851")
    return canvas


def _log():
    canvas = Image(96, 32)
    canvas.polygon([(4, 4), (24, 0), (54, 2), (78, 0), (92, 8), (96, 19), (88, 30),
                    (63, 31), (44, 28), (12, 32), (3, 27), (0, 15)], PALETTE_INK)
    canvas.polygon([(8, 6), (26, 3), (80, 3), (91, 10), (90, 24), (84, 29), (19, 27),
                    (10, 29), (3, 23)], "#53392f")
    canvas.ellipse(75, 5, 20, 25, "#ac8052")
    canvas.ellipse(79, 9, 12, 17, "#6b4b36")
    canvas.ellipse(82, 12, 7, 11, "#b88b58")
    canvas.line(83, 17, 94, 19, "#6b4b36")
    for x, y in ((10, 12), (28, 17), (49, 9), (55, 23), (22, 26)):
        canvas.line(x, y, x + 16, y - 2, "#806046", 2)
        canvas.line(x + 4, y + 2, x + 17, y, "#332c2f")
    canvas.polygon([(4, 6), (17, 2), (36, 2), (45, 3), (61, 2), (67, 7), (46, 8), (28, 5), (23, 10),
                    (16, 8), (11, 11)], "#536b4c")
    canvas.line(11, 6, 22, 4, "#75866a")
    return canvas


def _culvert():
    canvas = Image(32, 18)
    canvas.rect(0, 0, 32, 18, "#202c3a")
    canvas.rect(0, 1, 32, 4, "#76808a")
    canvas.rect(0, 6, 32, 11, "#4b5865")
    canvas.rect(0, 7, 32, 1, "#66747b")
    canvas.rect(0, 15, 32, 2, "#b08555")
    for x in (4, 21):
        canvas.rect(x, 9, 7, 3, "#283140")
        canvas.pixel(x + 1, 9, "#a0a8ac")
    return canvas


def _streetlight():
    canvas = Image(144, 156)
    for x, y, w, h, shade in ((12, 6, 111, 103, "#f1ac4f0c"), (23, 12, 91, 78, "#efaa5713"),
                               (37, 16, 66, 56, "#f5b6651c"), (47, 19, 47, 40, "#ffc87326")):
        canvas.ellipse(x, y, w, h, shade)
    canvas.polygon([(57, 26), (82, 26), (119, 151), (10, 151)], "#f9b7580e")
    canvas.polygon([(62, 27), (78, 27), (97, 147), (32, 147)], "#ffc9810b")
    canvas.rect(92, 22, 5, 131, "#232939")
    canvas.rect(93, 24, 1, 128, "#5a6266")
    canvas.rect(89, 148, 12, 8, "#2e3741")
    canvas.line(95, 43, 95, 24, "#4f5561", 3)
    canvas.line(95, 24, 84, 16, "#4f5561", 3)
    canvas.rect(59, 15, 27, 7, "#232939")
    canvas.rect(61, 21, 23, 4, "#ffe0a0")
    canvas.rect(64, 22, 17, 2, "#fff2bc")
    return canvas


def _fence():
    canvas = Image(128, 72)
    for x in range(-64, 128, 10):
        canvas.line(x, 10, x + 52, 62, "#41515a")
        canvas.line(x + 52, 10, x, 62, "#41515a")
    canvas.rect(0, 6, 128, 3, "#485b62")
    canvas.rect(0, 9, 128, 2, "#25353e")
    canvas.rect(0, 61, 128, 3, "#485b62")
    for x in (2, 63, 125):
        canvas.rect(x, 3, 3, 69, "#2b3a45")
        canvas.rect(x, 3, 1, 69, "#516167")
    return canvas


def _road_marks():
    canvas = Image(64, 32)
    for x in (10, 36):
        canvas.polygon([(x, 10), (x + 15, 10), (x + 18, 14), (x - 2, 14)], "#c5aa70")
        canvas.rect(x + 2, 12, 4, 1, "#9d916b")
    return canvas


def _brush():
    canvas = Image(128, 33)
    rng = Random(124)
    for _ in range(33):
        x, top = rng.randrange(1, 127), rng.randrange(4, 24)
        color = rng.choice(("#293d39", "#324a3e", "#3d5543", "#243936"))
        canvas.line(x, 32, x + rng.randrange(-6, 7), top, color)
        canvas.ellipse(x - 3, top, rng.randrange(4, 10), rng.randrange(3, 7), color)
    return canvas


def _alarm(active):
    canvas = Image(32, 32)
    if active:
        canvas.ellipse(0, 0, 32, 32, "#ff764523")
        canvas.ellipse(4, 4, 24, 24, "#ff9d6370")
    canvas.rect(7, 20, 18, 5, PALETTE_INK)
    canvas.polygon([(9, 21), (10, 12), (14, 8), (19, 8), (23, 12), (24, 21)], "#704245")
    canvas.rect(12, 13, 9, 7, "#ff7b4d" if active else "#9e534f")
    canvas.rect(14, 12, 4, 3, "#ffdab2" if active else "#b5796e")
    return canvas


def _route_sign():
    canvas = Image(64, 68)
    canvas.rect(30, 29, 4, 39, "#344651")
    canvas.rect(31, 29, 1, 39, "#778186")
    for top, color in ((1, "#b5c6ae"), (19, "#ebad71")):
        canvas.rect(8, top, 49, 16, "#1e2d39")
        canvas.rect(10, top + 2, 45, 12, "#3a4e5b")
        canvas.line(27, top + 8, 42, top + 8, color, 2)
        canvas.line(42, top + 8, 37, top + 4, color, 2)
        canvas.line(42, top + 8, 37, top + 12, color, 2)
    canvas.polygon([(14, 12), (18, 5), (22, 12)], "#b5c6ae")
    canvas.polygon([(14, 24), (22, 24), (18, 31)], "#ebad71")
    return canvas


def build(out):
    backgrounds = [
        ("IntakeNightSky", _night_sky()), ("IntakeForestFar", _forest_far()), ("IntakeForestMid", _forest_mid()),
        ("IntakeCityFar", _city_far()), ("IntakeCityMid", _city_mid()),
    ]
    for name, image in backgrounds:
        out.sprite("IntakeEnvironment", name, image, pivot=(.5, 0))
    out.source("IntakeEnvironment", "IntakeLandscapes", backgrounds)

    props = [
        ("IntakeMoon", _moon(), (.5, .5)),
        ("IntakeDirtTile", _ground(), (.5, 1)), ("IntakeDirtFill", _ground(fill=True), (.5, 1)),
        ("IntakeAsphaltTile", _ground(road=True), (.5, 1)), ("IntakeAsphaltFill", _ground(road=True, fill=True), (.5, 1)),
        ("IntakeStump", _stump(), (.5, 0)), ("IntakeStone", _stone(), (.5, 0)),
        ("IntakeLog", _log(), (.5, 0)), ("IntakeCulvert", _culvert(), (.5, 0)),
        ("IntakeStreetlight", _streetlight(), (.5, 0)), ("IntakeFence", _fence(), (.5, 0)),
        ("IntakeRoadMarks", _road_marks(), (.5, 1)), ("IntakeBrush", _brush(), (.5, 0)),
        ("IntakeAlarmIdle", _alarm(False), (.5, .5)), ("IntakeAlarmActive", _alarm(True), (.5, .5)),
        ("IntakeRouteSign", _route_sign(), (.5, 0)),
    ]
    layers = []
    for index, (name, image, pivot) in enumerate(props):
        out.sprite("IntakeEnvironment", name, image, pivot=pivot)
        layer = Image(768, 640)
        layer.blit(image, index % 4 * 192, index // 4 * 160)
        layers.append((name, layer))
    out.source("IntakeEnvironment", "IntakeProps", layers)
