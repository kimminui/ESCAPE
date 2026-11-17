"""Editable pixel contours for pickups, HUD, buttons, and action cues."""

from Pixel import Image

INK = "#080d16"
PAPER = "#e1edf0"
MUTED = "#8a9daa"
STEEL = "#334857"
RIM = "#516978"
GOLD = "#f6c652"
MINT = "#9cf8d1"
DARK_MINT = "#3d9582"
ORANGE = "#ffc07b"
DARK_ORANGE = "#a8683c"
SPEED = "#71e7ff"
SPRING = "#ebaffc"
DANGER = "#ff8b91"


def publish(out, category, name, layers, **options):
    width, height = layers[0][1].w, layers[0][1].h
    rendered = Image(width, height)
    for _, layer in layers:
        rendered.blit(layer)
    out.sprite(category, name, rendered, **options)
    if len(layers) > 1:
        out.source(category, name, layers)


def facets(image, x, y, width, height, cut, color):
    right, bottom = x + width, y + height
    image.polygon(
        [(x + cut, y), (right - cut, y), (right, y + cut), (right, bottom - cut),
         (right - cut, bottom), (x + cut, bottom), (x, bottom - cut), (x, y + cut)],
        color,
    )


def coin(size):
    metal, stamp = Image(size, size), Image(size, size)
    if size == 16:
        metal.ellipse(1, 1, 14, 14, INK)
        metal.ellipse(2, 2, 12, 12, "#a9642d")
        metal.ellipse(2, 2, 11, 11, GOLD)
        metal.ellipse(4, 4, 8, 8, "#c98838")
        stamp.rect(5, 3, 5, 1, "#fff4b1")
        stamp.polygon([(8, 4), (11, 7), (8, 11), (5, 8)], "#fff4b1")
        stamp.pixel(8, 8, "#eeb74d")
        stamp.pixel(11, 11, "#eaa84b")
    else:
        metal.ellipse(1, 1, 10, 10, INK)
        metal.ellipse(2, 2, 8, 8, GOLD)
        metal.ellipse(3, 3, 6, 6, "#a9642d")
        stamp.polygon([(6, 3), (9, 6), (6, 9), (3, 6)], "#fff1a6")
    return [("Metal rim", metal), ("Diamond stamp", stamp)]


def speed_shoe():
    upper, markings, tread = [Image(24, 24) for _ in range(3)]
    upper.polygon([(4, 5), (8, 5), (11, 9), (14, 9), (17, 13), (21, 13),
                   (23, 16), (22, 20), (3, 20), (2, 17), (3, 11)], INK)
    upper.polygon([(5, 6), (8, 6), (11, 10), (13, 10), (17, 14), (21, 14),
                   (22, 16), (21, 18), (4, 18), (3, 16)], "#2585ad")
    upper.polygon([(5, 7), (9, 8), (11, 11), (15, 12), (17, 15), (21, 15),
                   (21, 16), (4, 16)], SPEED)
    upper.rect(5, 7, 4, 2, "#235074")
    markings.polygon([(8, 11), (12, 11), (16, 14), (11, 16), (8, 15),
                      (12, 14), (7, 13)], "#f4fbff")
    markings.line(0, 11, 3, 11, "#7fdbe7")
    markings.line(0, 14, 2, 14, "#d3f6fb")
    tread.rect(5, 18, 16, 1, "#67b3cb")
    tread.rect(12, 18, 6, 1, PAPER)
    return [("Low running shoe", upper), ("Speed marking", markings), ("Flat sole", tread)]


def spring_shoe():
    upper, markings, tread = [Image(24, 24) for _ in range(3)]
    upper.polygon([(5, 2), (12, 2), (14, 9), (16, 11), (20, 11), (22, 13),
                   (22, 17), (4, 17), (3, 14), (4, 7)], INK)
    upper.polygon([(6, 3), (11, 3), (13, 10), (16, 12), (20, 12), (21, 14),
                   (21, 15), (4, 15)], "#9657b5")
    upper.polygon([(6, 3), (10, 3), (12, 9), (15, 12), (20, 12), (21, 14),
                   (5, 14)], SPRING)
    upper.rect(6, 4, 5, 2, "#693c8c")
    markings.line(9, 8, 12, 8, PAPER)
    markings.line(10, 10, 13, 10, PAPER)
    tread.line(8, 16, 16, 16, INK, 2)
    tread.line(7, 21, 17, 21, INK, 3)
    route = [(8, 16), (15, 17), (10, 19), (16, 20)]
    for start, end in zip(route, route[1:]):
        tread.line(*start, *end, "#4b2964", 3)
        tread.line(*start, *end, "#f7d9ff")
    tread.line(7, 21, 17, 21, "#ac77cd")
    return [("High-top shoe", upper), ("Laces", markings), ("Spring sole", tread)]


def shoe_icon(spring):
    image = Image(16, 16)
    if spring:
        image.polygon([(4, 2), (8, 2), (9, 7), (11, 9), (13, 9), (15, 12),
                       (3, 12)], SPRING)
        image.line(5, 12, 11, 12, INK)
        image.line(5, 13, 10, 14, PAPER)
        image.line(6, 15, 10, 14, PAPER)
        image.line(5, 15, 11, 15, SPRING)
        image.rect(5, 3, 3, 1, INK)
    else:
        image.polygon([(5, 3), (8, 4), (10, 7), (12, 9), (14, 9), (15, 12),
                       (14, 13), (3, 13), (3, 10)], SPEED)
        image.line(7, 8, 10, 10, INK)
        image.line(10, 10, 7, 11, INK)
        image.rect(0, 6, 3, 1, SPEED)
        image.rect(0, 8, 2, 1, PAPER)
    return image


def control_button(accent, edge, pressed):
    housing, face, markers = [Image(72, 56) for _ in range(3)]
    facets(housing, 1, 3, 70, 52, 8, "#03070cbb")
    facets(housing, 1, 1, 70, 52, 8, INK)
    facets(housing, 3, 3, 66, 48, 7, accent if pressed else RIM)
    facets(face, 5, 5, 62, 44, 6, "#294553" if pressed else "#112331")
    face.polygon([(10, 5), (62, 5), (67, 10), (67, 34), (5, 34), (5, 11)],
                 "#375765" if pressed else "#203849")
    face.line(11, 6, 60, 6, "#5b8592" if pressed else "#365668")
    face.line(8, 42, 63, 42, "#2d4c59" if pressed else "#1a3342")
    markers.rect(26, 4, 20, 2, accent)
    markers.rect(9, 42, 5, 2, edge)
    markers.rect(58, 42, 5, 2, edge)
    markers.rect(28, 45, 16, 2, accent if pressed else edge)
    markers.pixel(16, 43, "#c8d4dc")
    markers.pixel(55, 43, "#c8d4dc")
    return [("Housing", housing), ("Button face", face), ("Status light", markers)]


def action_glyph(jump):
    image = Image(24, 24)
    color = MINT if jump else ORANGE
    if jump:
        image.polygon([(12, 2), (22, 12), (17, 12), (17, 18), (7, 18),
                       (7, 12), (2, 12)], color)
        image.line(12, 3, 20, 11, PAPER)
        image.rect(7, 20, 10, 2, color)
    else:
        image.polygon([(4, 4), (14, 14), (14, 9), (20, 9), (20, 20),
                       (9, 20), (9, 15), (1, 7)], color)
        image.line(4, 5, 13, 14, PAPER)
        image.rect(12, 22, 10, 1, color)
    return image


def small_panel(width, height, accent, *, pressed=False):
    shell, trim = [Image(width, height) for _ in range(2)]
    facets(shell, 0, 0, width, height, 6, "#040a12d9")
    facets(shell, 1, 1, width - 2, height - 2, 5, accent if pressed else STEEL)
    facets(shell, 2, 2, width - 4, height - 4, 4, "#29414c" if pressed else "#0e1825")
    trim.rect(8, 3, 13, 1, accent)
    trim.rect(width - 14, height - 5, 6, 1, accent)
    trim.pixel(width - 6, height - 5, accent)
    return [("Panel", shell), ("Edge markings", trim)]


def pause_glyph():
    image = Image(16, 16)
    for x in (3, 9):
        image.rect(x, 3, 4, 10, PAPER)
        image.rect(x, 12, 4, 1, MUTED)
    return image


def timer(fill=None):
    image = Image(64, 8)
    if fill is None:
        facets(image, 0, 0, 64, 8, 2, STEEL)
        image.rect(2, 2, 60, 4, "#050c15")
    else:
        image.rect(2, 2, 60, 4, fill)
        for x in (16, 31, 46):
            image.rect(x, 2, 1, 4, "#183040")
    return image


def modal():
    shell, metal, inlay = [Image(320, 166) for _ in range(3)]
    facets(shell, 0, 2, 320, 164, 12, "#03070de8")
    facets(shell, 0, 0, 320, 162, 12, INK)
    facets(metal, 2, 2, 316, 158, 10, STEEL)
    facets(metal, 4, 4, 312, 154, 8, "#152331")
    inlay.rect(15, 7, 288, 1, "#4f6777")
    inlay.rect(17, 33, 286, 1, "#2c3f50")
    inlay.rect(17, 148, 286, 1, "#2c3f50")
    for x in (10, 306):
        inlay.rect(x, 21, 4, 9, "#354d60")
        inlay.pixel(x + 1, 23, MUTED)
        inlay.rect(x, 135, 4, 9, "#354d60")
        inlay.pixel(x + 1, 141, MUTED)
    return [("Shadow and housing", shell), ("Panel frame", metal), ("Inset markings", inlay)]


def modal_glyph(kind):
    image = Image(32, 32)
    if kind == "Upgrade":
        image.polygon([(16, 3), (27, 14), (23, 18), (16, 11), (9, 18), (5, 14)], MINT)
        image.polygon([(16, 14), (27, 25), (23, 29), (16, 22), (9, 29), (5, 25)], DARK_MINT)
    elif kind == "Capture":
        image.polygon([(8, 3), (24, 3), (30, 9), (30, 23), (24, 29), (8, 29),
                       (2, 23), (2, 9)], DANGER)
        image.polygon([(9, 6), (23, 6), (27, 10), (27, 22), (23, 26), (9, 26),
                       (5, 22), (5, 10)], INK)
        image.line(11, 11, 21, 21, DANGER, 3)
        image.line(11, 21, 21, 11, DANGER, 3)
    elif kind == "Clear":
        image.line(7, 16, 13, 23, DARK_MINT, 5)
        image.line(13, 23, 25, 10, DARK_MINT, 5)
        image.line(7, 14, 13, 21, MINT, 4)
        image.line(13, 21, 25, 8, MINT, 4)
    elif kind == "Ending":
        image.polygon([(16, 1), (19, 10), (29, 13), (20, 18), (22, 28),
                       (16, 22), (9, 28), (11, 18), (3, 13), (13, 10)], GOLD)
        image.polygon([(16, 8), (19, 14), (24, 14), (18, 17), (16, 22),
                       (14, 17), (8, 14), (14, 13)], "#fff2bc")
    return image


def speed_fx(frame):
    image = Image(40, 32)
    for row, (y, initial, length) in enumerate(((9, 15, 14), (17, 9, 22), (24, 20, 10))):
        x = initial - frame * 2 - row
        tint = ((113, 231, 255, 255), (98, 222, 250, 230),
                (87, 184, 217, 170), (70, 140, 175, 120))[frame]
        image.line(x, y, x + length - frame * 2, y, tint, 2)
        image.line(x + 3, y - 1, x + 5, y - 1, tint)
        image.pixel(x - 2, y, tint)
    return image


def spring_fx(frame):
    image = Image(40, 32)
    width = 15 + frame * 6
    x, y = (40 - width) // 2, 24 - frame * 2
    color = (235, 175, 252, 255 - 42 * frame)
    path = [(x, y + 2), (x + width // 4, y), (x + width // 2, y + 3),
            (x + (3 * width) // 4, y), (x + width, y + 2)]
    for start, end in zip(path, path[1:]):
        image.line(*start, *end, color, 2 if frame < 2 else 1)
    for dx, dy in ((9, 4), (21, 10), (29, 6)):
        image.pixel(dx + (frame if dx > 16 else -frame), y - dy, color)
    return image


def sticky_fx(frame):
    image = Image(40, 32)
    color = (180, 124, 206, 255 - 37 * frame)
    gloss = (249, 194, 235, 255 - 46 * frame)
    image.ellipse(11 - frame * 2, 27, 18 + frame * 4, 3, (71, 44, 95, 255 - 30 * frame))
    image.polygon([(13 - frame * 2, 28), (18, 23 - frame), (22, 26),
                   (27 + frame, 21 - frame), (31 + frame * 2, 29)], color)
    image.pixel(10 - frame, 22 + frame, gloss)
    image.pixel(29 + frame, 16 + frame, gloss)
    image.line(16, 28, 23, 28, gloss)
    return image


def dust_fx(frame):
    image = Image(40, 32)
    for i in range(5):
        size = max(1, 6 - i // 2 - frame)
        x, y = 28 - i * 5 - frame * 2, 26 - i - frame * 2
        image.ellipse(x, y, size, size, (207, 180, 160, 170 - frame * 31))
        image.pixel(x + max(0, size // 2), y, (250, 224, 192, 200 - frame * 40))
    return image


def warning_fx(frame):
    image = Image(32, 32)
    brightness = (125, 205, 255, 183)[frame]
    color = (255, 114, 124, brightness)
    path = [(16, 2), (29, 16), (16, 29), (2, 16), (16, 2)]
    for start, end in zip(path, path[1:]):
        image.line(*start, *end, color, 2)
    image.rect(15, 9, 3, 10, color)
    image.rect(15, 21, 3, 3, color)
    return image


def effect_sheet(out, name, draw, dimensions, *, pivot, fps, loop):
    width, height = dimensions
    sheet = Image(width * 4, height)
    for frame in range(4):
        sheet.blit(draw(frame), frame * width, 0)
    out.sprite("Effects", name, sheet, frame=dimensions, pivot=pivot, fps=fps, loop=loop)


def build(out):
    publish(out, "Pickups", "Coin", coin(16))
    publish(out, "Pickups", "SpeedShoe", speed_shoe())
    publish(out, "Pickups", "SpringShoe", spring_shoe())
    publish(out, "HUD", "CoinIcon", coin(12))
    out.sprite("HUD", "SpeedShoeIcon", shoe_icon(False))
    out.sprite("HUD", "SpringShoeIcon", shoe_icon(True))

    for name, accent, edge in (("Jump", MINT, DARK_MINT), ("Slide", ORANGE, DARK_ORANGE)):
        publish(out, "HUD", name + "Button", control_button(accent, edge, False))
        publish(out, "HUD", name + "ButtonPressed", control_button(accent, edge, True))
        out.sprite("HUD", name + "Glyph", action_glyph(name == "Jump"))

    publish(out, "HUD", "PauseButton", small_panel(36, 32, PAPER))
    publish(out, "HUD", "PauseButtonPressed", small_panel(36, 32, PAPER, pressed=True))
    out.sprite("HUD", "PauseGlyph", pause_glyph())
    publish(out, "HUD", "StagePanel", small_panel(88, 30, MUTED))
    publish(out, "HUD", "CoinPanel", small_panel(68, 30, GOLD))
    publish(out, "HUD", "EffectPanel", small_panel(124, 32, SPEED))
    out.sprite("HUD", "TimerTrack", timer())
    out.sprite("HUD", "SpeedTimerFill", timer(SPEED))
    out.sprite("HUD", "SpringTimerFill", timer(SPRING))
    publish(out, "HUD", "ModalPanel", modal())
    publish(out, "HUD", "ModalButton", small_panel(128, 56, MUTED))
    publish(out, "HUD", "ModalButtonSelected", small_panel(128, 56, MINT, pressed=True))
    for name in ("Upgrade", "Capture", "Clear", "Ending"):
        out.sprite("HUD", name + "Glyph", modal_glyph(name))

    effects = (
        ("SpeedShoeEffect", speed_fx, (40, 32), (0.65, 0.0625), 13, False),
        ("SpringShoeEffect", spring_fx, (40, 32), (0.5, 0.0625), 12, False),
        ("StickyFootEffect", sticky_fx, (40, 32), (0.5, 0.0625), 11, False),
        ("SlideDustEffect", dust_fx, (40, 32), (0.7, 0.0625), 14, False),
        ("PursuitWarningEffect", warning_fx, (32, 32), (0.5, 0.5), 6, True),
    )
    for name, draw, dimensions, pivot, fps, loop in effects:
        effect_sheet(out, name, draw, dimensions, pivot=pivot, fps=fps, loop=loop)
