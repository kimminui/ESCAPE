"""Layered pixel art and original audio for the Intake camp and reunion."""

from dataclasses import replace

from Audio import PLUCK, Score
from Characters import (
    ANTICIPATE, CATCH, IDLE, OUTLINE, RUN, PlayerPose, beam, draw_leg,
    draw_monster, draw_player, line, piece, pix, poly, rect,
)
from Pixel import Image


CATEGORY = "IntakeCinematics"
PLAYER_LAYERS = ("Far limbs", "Near leg", "Coat and backpack", "Hair", "Face", "Near arm")
MONSTER_LAYERS = ("Far limbs", "Near leg", "Cloak", "Hood and eye", "Near claw")
FRIEND_LAYERS = ("Far limbs", "Near leg", "Blue coat", "Short hair", "Face and cap", "Near arm")

# The player stays on the same foot anchor as PlayerRun as she gets to her feet.
SEATED = (
    PlayerPose((18, 45), (20, 34), (22, 26), (-4, 17), (27, 42, 30, 47), (29, 43, 33, 47),
               (25, 39, 30, 40), (24, 40, 29, 42)),
    PlayerPose((18, 45), (20, 35), (22, 27), (-4, 16), (27, 42, 30, 47), (29, 43, 33, 47),
               (25, 40, 30, 41), (24, 41, 29, 42)),
)
STARTLED = (
    replace(SEATED[0], shoulder=(19, 33), head=(21, 23), face="startled"),
    replace(SEATED[0], shoulder=(18, 32), head=(21, 22), near_arm=(25, 40, 28, 30), face="startled"),
)
GET_UP = (
    replace(STARTLED[1], shoulder=(25, 35), head=(31, 28), near_arm=(24, 41, 22, 47)),
    PlayerPose((21, 40), (25, 32), (29, 25), (-8, 13), (17, 43, 12, 47), (29, 42, 30, 47),
               (28, 37, 32, 37), (25, 38, 18, 41), "startled"),
    PlayerPose((21, 37), (25, 28), (28, 20), (-9, 13), (17, 42, 12, 47), (29, 42, 30, 47),
               (28, 33, 34, 32), (24, 35, 18, 38)),
    replace(RUN[0], far_arm=(22, 32, 18, 33), near_arm=(28, 30, 32, 29)),
)


def export(out, name, size, layers, frames, draw, pivot, fps=0, loop=False):
    width, height = size
    sheets = [Image(width * len(frames), height) for _ in layers]
    for index, frame in enumerate(frames):
        parts = [Image(width, height) for _ in layers]
        draw(frame, parts)
        for sheet, part in zip(sheets, parts):
            sheet.blit(part, index * width, 0)
    flat = Image(width * len(frames), height)
    for sheet in sheets:
        flat.blit(sheet)
    out.sprite(CATEGORY, name, flat, frame=size if fps else None, pivot=pivot, fps=fps, loop=loop)
    out.source(CATEGORY, name, zip(layers, sheets))


def draw_cap(layer, x, y):
    piece(layer, OUTLINE, (x, y), [(-8, 1), (-8, -3), (-5, -7), (1, -8), (6, -6), (8, -2),
                                  (13, 0), (13, 2), (8, 3), (-7, 3)])
    piece(layer, "#294770", (x, y), [(-7, 1), (-7, -3), (-4, -6), (1, -7), (5, -5), (7, -1),
                                   (12, 0), (12, 1), (7, 2), (-7, 2)])
    piece(layer, "#558dc5", (x, y), [(-6, -2), (-3, -5), (1, -6), (5, -4), (6, -1), (-6, 0)])
    line(layer, "#8bbee0", (x - 5, y - 4), (x - 2, y - 6), (x + 2, y - 6))
    rect(layer, "#b4cfda", x + 4, y - 3, x + 6, y - 1)
    line(layer, "#6a92ba", (x - 6, y + 1), (x + 5, y + 1), (x + 10, y))


def friend_arm(layer, shoulder, elbow, hand, far=False):
    beam(layer, shoulder, elbow, 3.5, OUTLINE)
    beam(layer, elbow, hand, 2.5, OUTLINE)
    beam(layer, shoulder, elbow, 2.4, "#304e79" if far else "#467eb4")
    beam(layer, elbow, hand, 1.6, "#44658c" if far else "#5f94c4")
    line(layer, "#85acd2", (shoulder[0] + 1, shoulder[1]), (elbow[0] + 1, elbow[1] - 1))
    x, y = hand
    rect(layer, "#754750", x - 2, y - 2, x + 2, y + 2)
    rect(layer, "#e5ad8d", x - 1, y - 1, x + 2, y + 1)
    pix(layer, "#ffd4a7", x + 1, y - 1)


def draw_friend(frame, layers):
    pose, cap = frame
    far, leg, coat, hair, face, near = layers
    draw_leg(far, pose.hips, pose.far_leg, True)
    draw_leg(leg, pose.hips, pose.near_leg, False)
    friend_arm(far, pose.shoulder, pose.far_arm[:2], pose.far_arm[2:], True)
    sx, sy = pose.shoulder
    hx, hy = pose.hips
    outline = [(sx - 6, sy - 3), (sx - 3, sy - 7), (sx + 5, sy - 6), (sx + 7, sy),
               (hx + 6, hy + 5), (hx + 2, hy + 6), (hx - 7, hy + 5), (sx - 7, sy + 2)]
    coat.polygon(outline, OUTLINE)
    poly(coat, "#355b8b", (sx - 5, sy - 3), (sx - 2, sy - 6), (sx + 4, sy - 5), (sx + 6, sy),
         (hx + 5, hy + 4), (hx + 1, hy + 5), (hx - 6, hy + 4), (sx - 6, sy + 2))
    poly(coat, "#4e8abc", (sx - 4, sy - 2), (sx, sy - 5), (sx + 4, sy - 4), (sx + 5, sy - 1),
         (hx + 3, hy + 1), (hx - 4, hy + 2), (sx - 5, sy + 2))
    line(coat, "#88b5ce", (sx - 4, sy - 3), (sx - 1, sy - 5), (sx + 4, sy - 4))
    line(coat, "#203d64", (sx + 4, sy - 1), (hx + 2, hy + 3))
    line(coat, "#1f385c", (hx - 5, hy + 2), (hx + 1, hy + 3))
    pix(coat, "#bad4d4", sx + 3, sy)
    x, y = pose.head
    piece(hair, OUTLINE, (x, y), [(-8, -4), (-5, -8), (2, -8), (6, -5), (7, 3),
                                 (5, 8), (-2, 9), (-6, 6), (-8, 2)])
    piece(hair, "#433345", (x, y), [(-7, -4), (-4, -7), (1, -7), (5, -4), (4, 4),
                                   (-1, 7), (-5, 5), (-7, 1)])
    piece(face, "#8f5957", (x, y), [(-3, -3), (3, -5), (6, -3), (6, 0), (8, 1), (7, 3),
                                   (6, 6), (3, 7), (-3, 5), (-4, 1)])
    piece(face, "#dda482", (x, y), [(-2, -3), (3, -4), (5, -3), (5, 0), (7, 1), (6, 2),
                                   (5, 5), (2, 6), (-2, 4), (-3, 1)])
    rect(face, "#30273c", x + 4, y - 1, x + 5, y)
    pix(face, "#fcdeb3", x + 4, y + 1)
    line(face, "#844e52", (x + 4, y + 4), (x + 5, y + (3 if pose.face == "smile" else 4)))
    if cap:
        draw_cap(face, x, y - 4)
    else:
        line(hair, "#775661", (x - 6, y - 4), (x - 4, y - 6), (x + 1, y - 7), (x + 4, y - 5))
    friend_arm(near, (sx - 2, sy + 1), pose.near_arm[:2], pose.near_arm[2:])


def draw_monster_reveal(frame, layers):
    pose, light = frame
    draw_monster(pose, layers)
    for layer in layers:
        for offset in range(0, len(layer.data), 4):
            r, g, b, a = layer.data[offset:offset + 4]
            if a and not (r > 220 and g > 170 and b > 100):
                layer.data[offset:offset + 3] = bytes((round(r * light), round(g * light), round(b * .65)))


def draw_fire(frame, layers):
    glow, stone, logs, flame = layers
    glow.ellipse(8, 50, 80, 13, (241, 121, 53, 39))
    glow.ellipse(15, 53, 64, 7, (250, 148, 60, 46))
    stone.ellipse(16, 51, 64, 12, "#191625")
    for x, y, w in ((20, 54, 9), (28, 51, 8), (37, 50, 8), (49, 50, 8), (60, 51, 8),
                    (69, 54, 8), (62, 57, 8), (34, 57, 8), (24, 56, 8)):
        stone.ellipse(x, y, w, 6, "#774b47")
        line(stone, "#b17763", (x + 2, y + 1), (x + w - 3, y + 1))
        pix(stone, "#d69571", x + 3, y + 1)
    for x, y, end in ((31, 47, (65, 55)), (67, 46, (31, 55)), (34, 54, (63, 52))):
        logs.line(x, y, *end, "#33232c", 5)
        logs.line(x, y - 1, end[0], end[1] - 1, "#885140", 2)
        logs.ellipse(end[0] - 2, end[1] - 2, 5, 5, "#c28159")
        pix(logs, "#f4b477", end[0], end[1])
    tip_x, tip_y = ((46, 18), (50, 14), (53, 17), (49, 20))[frame]
    poly(flame, "#a64246", (31, 52), (32, 42), (40, 31), (41, 36), (tip_x, tip_y),
         (55, 28), (55, 35), (63, 29), (65, 42), (64, 51), (53, 56), (40, 55))
    poly(flame, "#ed7447", (34, 51), (37, 42), (42, 38), (tip_x + 2, tip_y + 7),
         (52, 38), (60, 35), (62, 44), (58, 52), (50, 55), (41, 53))
    poly(flame, "#ffaf54", (39, 52), (41, 46), (46, 35), (48, 41), (54, 33),
         (57, 43), (55, 51), (49, 54))
    poly(flame, "#ffe691", (44, 52), (46, 45), (50, 37), (51, 45), (54, 47), (51, 53))
    pix(flame, "#ffd17c", 44 - frame * 2, 29 - frame * 4)
    pix(flame, "#e68e57", 61 + frame, 23 - frame * 3)


def draw_embers(frame, layers):
    trail, sparks = layers
    for index in range(18):
        spread = (index * 71 % 77) - 38
        phase = (frame + index % 4) / 8
        x = 72 + round(spread * phase * 1.8)
        y = 70 - round((14 + index * 19 % 45) * phase) + int(24 * phase ** 2)
        if 0 < phase < 1:
            pix(trail, (238, 78, 48, 100), x - 1, y + 2)
            rect(sparks, "#ffcd75" if phase < .55 else "#df7043", x, y, x + (index % 3 == 0), y)


def draw_bush(frame, layers):
    base, leaves, edges = layers
    base.ellipse(2, 35, 117, 14, (13, 17, 32, 170))
    for index, (x, y, w, h) in enumerate(((12, 22, 34, 26), (33, 16, 38, 30), (49, 9, 41, 39),
                                          (72, 21, 35, 27), (6, 32, 31, 15), (88, 31, 29, 16))):
        x += (-2, 0, 2, 0)[frame] * (1 + index % 2)
        base.ellipse(x, y, w, h, "#161f30")
        leaves.ellipse(x + 2, y + 2, w - 5, h - 5, "#23383c")
        poly(leaves, "#30484b", (x + 4, y + h // 2), (x + w // 3, y + 3),
             (x + w // 2 + 4, y + 2), (x + w - 6, y + h // 3), (x + w // 3, y + h // 2 + 4))
        for leaf in range(6):
            lx = x + 5 + (leaf * 7 + index * 3) % (w - 10)
            ly = y + h // 3 + (leaf * 5 + index) % max(1, h // 3)
            line(edges, "#537064" if leaf % 3 == 0 else "#3a5253", (lx, ly), (lx + 3, ly - 2))


def draw_gate(frame, layers):
    frame_art, raised_gate, fittings = layers
    # The drawn opening and its moving ironwork share an exact floor anchor.
    for x in (20, 69):
        rect(frame_art, OUTLINE, x, 15, x + 8, 118)
        rect(frame_art, "#32414e", x + 2, 15, x + 6, 117)
        rect(frame_art, "#73848d", x + 2, 20, x + 3, 115)
        rect(frame_art, "#566575", x - 3, 114, x + 11, 118)
        rect(frame_art, "#333940", x - 4, 118, x + 12, 119)
    rect(frame_art, OUTLINE, 16, 9, 81, 22)
    rect(frame_art, "#536373", 18, 10, 79, 19)
    rect(frame_art, "#80909e", 19, 11, 78, 12)
    rect(frame_art, "#344653", 18, 16, 79, 19)
    bottom = 33 + 17 * frame
    for x in range(28, 69, 6):
        rect(raised_gate, "#202a36", x, 18, x + 3, bottom)
        rect(raised_gate, "#71848a", x + 1, 19, x + 1, bottom - 1)
    for y in range(bottom, 21, -23):
        rect(raised_gate, "#222b35", 27, y - 2, 71, y + 2)
        rect(raised_gate, "#626f7b", 28, y - 2, 70, y - 1)
    rect(fittings, OUTLINE, 72, 75, 82, 93)
    rect(fittings, "#506673", 74, 77, 80, 91)
    rect(fittings, "#a1aeb1", 74, 78, 80, 79)
    rect(fittings, "#f59169" if frame == 5 else "#75cfab", 75, 81, 79, 84)
    for x in (24, 74):
        pix(fittings, "#acb3a7", x, 14)
        pix(fittings, "#acb3a7", x, 110)


def build(out):
    anchor = (0.5, 5 / 56)
    export(out, "IntakePlayerSeated", (48, 56), PLAYER_LAYERS, SEATED, draw_player, anchor, 2, True)
    export(out, "IntakePlayerStartled", (48, 56), PLAYER_LAYERS, STARTLED, draw_player, anchor, 5)
    export(out, "IntakePlayerFirstStep", (48, 56), PLAYER_LAYERS, GET_UP, draw_player, anchor, 6)
    export(out, "IntakeFriendCamp", (48, 56), FRIEND_LAYERS,
           [(pose, True) for pose in (*SEATED, *STARTLED)], draw_friend, anchor, 4)
    reunion = [replace(IDLE[0], near_arm=arm, face="smile") for arm in
               ((25, 32, 28, 38), (27, 24, 32, 18), (29, 25, 36, 20), (27, 24, 32, 18),
                (30, 30, 37, 34), (30, 29, 37, 33), (28, 29, 34, 29))]
    export(out, "IntakeFriendReunion", (48, 56), FRIEND_LAYERS,
           [(pose, False) for pose in reunion], draw_friend, anchor, 8)
    reveal = [
        (replace(ANTICIPATE[2], head=(56, 46), shoulder=(47, 52), haunch=(33, 66)), .18),
        (replace(ANTICIPATE[1], head=(59, 37)), .39),
        (replace(ANTICIPATE[0], head=(64, 32)), .68),
        (replace(CATCH[1], near_leg=(55, 68, 56, 78)), .87),
        (CATCH[3], 1.0),
    ]
    export(out, "IntakeMonsterReveal", (96, 96), MONSTER_LAYERS, reveal, draw_monster_reveal,
           (.5, 7 / 96), 8)
    export(out, "IntakeCampfire", (96, 64), ("Glow", "Stone ring", "Logs", "Flame"),
           range(4), draw_fire, (.5, 1 / 64), 8, True)
    export(out, "IntakeCampEmbers", (144, 80), ("Trails", "Sparks"), range(8), draw_embers,
           (.5, 1 / 80), 12)
    export(out, "IntakeCampBush", (120, 48), ("Shadow", "Leaves", "Leaf edges"), range(4),
           draw_bush, (.5, 1 / 48), 8, True)
    export(out, "IntakeFriendHat", (24, 16), ("Blue cap",), (0,),
           lambda _, layers: draw_cap(layers[0], 8, 10), (.5, 2 / 16))
    export(out, "IntakeIronGate", (96, 120), ("Posts and lintel", "Moving ironwork", "Control box"),
           range(6), draw_gate, (.5, 0), 12)
    build_audio(out)


def build_audio(out):
    wind = Score(7, loop=True)
    for i in range(14):
        wind.noise(i * .5, 2, .058, low=140, high=440 + i * 23, seed=400 + i)
    for i in (1, 4, 8, 11):
        wind.tone(.5 * i, .2, 1280 + 21 * i, .014, end=1090 + 21 * i, attack=.015)
    out.audio("IntakeForestWind", wind.wav(), loop=True)

    fire = Score(4, loop=True)
    for i in range(15):
        time = i * .263
        fire.noise(time, .33, .065, low=350, high=2300, seed=470 + i)
        fire.noise(time + (.041 * i) % .18, .034 + (i % 3) * .014, .075, low=670, high=6000, seed=500 + i)
    out.audio("IntakeCampfireCrackle", fire.wav(), loop=True)

    snap = Score(.54)
    snap.noise(.008, .10, .30, low=320, high=4100, seed=600)
    snap.noise(.08, .26, .21, low=175, high=2100, seed=601)
    snap.noise(.19, .33, .18, low=210, high=1620, seed=602)
    snap.tone(0, .19, 195, .13, end=64, timbre=PLUCK)
    out.audio("IntakeBranchSnap", snap.wav())

    roar = Score(.92)
    roar.noise(.025, .86, .32, low=150, high=1400, seed=610)
    roar.noise(.09, .60, .22, low=430, high=1890, seed=611)
    roar.tone(.045, .74, 109, .28, end=57, timbre=(1, .51, .32, .21, .15, .12),
              attack=.075, release=.16, decay=1.3)
    roar.tone(.08, .72, 112, .15, end=51, timbre=(1, .65, .25, .17), attack=.08, release=.19, decay=1)
    roar.noise(.45, .40, .10, low=90, high=490, seed=612)
    out.audio("IntakeDashRoar", roar.wav())

    gate = Score(1.06)
    for index in range(7):
        time = .04 + .082 * index
        gate.noise(time, .17, .15, low=420, high=4000, seed=630 + index)
        gate.tone(time, .18, 309 - 11 * index, .11, end=240 - 9 * index, timbre=PLUCK)
    gate.noise(.61, .35, .4, low=120, high=2300, seed=639)
    gate.tone(.61, .39, 155, .26, end=69, timbre=PLUCK)
    out.audio("IntakeGateClose", gate.wav())

    steps = Score(.75, loop=True)
    for i in range(2):
        steps.noise(i * .375, .17, .30, low=90, high=390, seed=660 + i)
        steps.tone(i * .375, .15, 70, .1, end=43)
    out.audio("IntakeMonsterFootsteps", steps.wav(), loop=True)
