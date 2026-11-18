"""Hand-plotted character rigs, palettes and right-facing pixel keyframes for ESCAPE."""

from dataclasses import dataclass
from math import hypot

from Pixel import Image


OUTLINE = "#111626"
SKIN_EDGE = "#613949"
HAIR = "#271c36"
HAIR_LIT = "#58405c"


@dataclass(frozen=True)
class PlayerPose:
    hips: tuple
    shoulder: tuple
    head: tuple
    hair_tail: tuple
    far_leg: tuple
    near_leg: tuple
    far_arm: tuple
    near_arm: tuple
    face: str = "focused"


IDLE = [
    PlayerPose((21, 35), (23, 26), (25, 17), (-2, 22), (25, 42, 25, 47), (21, 42, 20, 47), (27, 33, 29, 36), (22, 32, 24, 38)),
    PlayerPose((21, 35), (23, 25), (25, 16), (-3, 22), (25, 42, 25, 47), (21, 42, 20, 47), (27, 32, 29, 36), (22, 31, 24, 38)),
    PlayerPose((21, 35), (23, 26), (25, 17), (-2, 22), (25, 42, 25, 47), (21, 42, 20, 47), (27, 33, 29, 36), (22, 32, 24, 38), "blink"),
]
RUN = [
    PlayerPose((20, 34), (24, 25), (27, 17), (-16, 6), (13, 39, 8, 45), (31, 39, 34, 47), (22, 31, 14, 31), (29, 30, 34, 26)),
    PlayerPose((21, 35), (24, 26), (27, 18), (-15, 7), (13, 43, 8, 42), (27, 42, 29, 47), (21, 32, 15, 32), (28, 32, 34, 29)),
    PlayerPose((20, 33), (24, 24), (27, 16), (-13, 11), (18, 40, 11, 39), (24, 40, 21, 47), (23, 31, 27, 28), (23, 31, 29, 32)),
    PlayerPose((20, 32), (24, 23), (27, 15), (-15, 8), (28, 35, 25, 43), (16, 40, 10, 46), (29, 28, 33, 24), (19, 30, 14, 30)),
    PlayerPose((20, 34), (24, 25), (27, 17), (-16, 6), (31, 39, 34, 47), (13, 39, 8, 45), (29, 30, 34, 26), (22, 31, 14, 31)),
    PlayerPose((21, 35), (24, 26), (27, 18), (-15, 7), (27, 42, 29, 47), (13, 43, 8, 42), (28, 32, 34, 29), (21, 32, 15, 32)),
    PlayerPose((20, 33), (24, 24), (27, 16), (-13, 11), (24, 40, 21, 47), (18, 40, 11, 39), (23, 31, 29, 32), (23, 31, 27, 28)),
    PlayerPose((20, 32), (24, 23), (27, 15), (-15, 8), (16, 40, 10, 46), (28, 35, 25, 43), (19, 30, 14, 30), (29, 28, 33, 24)),
]
JUMP_RISE = [
    PlayerPose((21, 34), (25, 24), (28, 15), (-11, 13), (14, 40, 10, 46), (31, 36, 28, 44), (28, 28, 33, 25), (29, 27, 31, 21)),
    PlayerPose((21, 33), (24, 22), (26, 13), (-9, 15), (16, 42, 11, 45), (30, 34, 27, 41), (19, 29, 15, 28), (28, 25, 33, 18)),
]
JUMP_APEX = [
    PlayerPose((21, 33), (24, 23), (27, 14), (-12, 12), (16, 39, 12, 42), (28, 36, 33, 43), (18, 28, 13, 24), (29, 28, 37, 26)),
]
JUMP_FALL = [
    PlayerPose((21, 34), (25, 25), (28, 16), (-14, 8), (14, 38, 16, 46), (31, 37, 31, 45), (20, 29, 13, 26), (30, 30, 37, 30)),
    PlayerPose((21, 35), (25, 25), (28, 17), (-10, 10), (17, 41, 19, 46), (29, 40, 31, 46), (20, 29, 15, 27), (29, 31, 36, 31)),
]
EXTRA_JUMP = [
    PlayerPose((20, 34), (23, 24), (26, 14), (-13, 8), (16, 39, 10, 44), (28, 38, 31, 45), (18, 27, 16, 21), (29, 29, 36, 27)),
    PlayerPose((21, 32), (25, 23), (28, 14), (-14, 4), (16, 38, 10, 40), (30, 33, 26, 38), (18, 23, 14, 18), (30, 24, 34, 16)),
    PlayerPose((21, 33), (24, 23), (27, 14), (-13, 10), (16, 34, 11, 38), (28, 36, 31, 41), (19, 27, 13, 25), (29, 28, 36, 23)),
]
LAND = [
    PlayerPose((21, 39), (26, 30), (30, 21), (-10, 12), (16, 42, 13, 47), (30, 42, 30, 47), (21, 34, 17, 39), (31, 34, 36, 37)),
    PlayerPose((19, 40), (25, 33), (30, 25), (-10, 11), (15, 42, 11, 47), (28, 42, 29, 47), (20, 37, 16, 40), (31, 37, 36, 39), "startled"),
    PlayerPose((20, 37), (24, 28), (27, 19), (-8, 13), (17, 42, 15, 47), (27, 42, 29, 47), (19, 33, 17, 37), (28, 32, 33, 34)),
]
SLIDE_ENTER = [
    PlayerPose((20, 36), (25, 27), (29, 19), (-11, 12), (16, 41, 12, 47), (31, 39, 33, 47), (21, 33, 15, 36), (30, 30, 36, 33)),
    PlayerPose((18, 39), (26, 33), (31, 26), (-15, 9), (15, 43, 10, 47), (29, 40, 34, 47), (19, 38, 13, 41), (30, 37, 35, 38)),
    PlayerPose((17, 43), (25, 39), (32, 33), (-16, 6), (13, 44, 10, 47), (29, 43, 36, 47), (20, 43, 14, 44), (28, 43, 34, 44)),
]
SLIDE_HOLD = [
    PlayerPose((17, 44), (26, 42), (33, 37), (-16, 4), (13, 45, 9, 47), (30, 45, 37, 47), (21, 45, 15, 46), (29, 45, 36, 44)),
    PlayerPose((17, 44), (25, 41), (32, 36), (-17, 6), (13, 45, 9, 47), (31, 45, 37, 47), (20, 45, 15, 46), (29, 44, 35, 44)),
]
SLIDE_EXIT = [
    PlayerPose((18, 43), (26, 39), (33, 34), (-16, 7), (14, 44, 10, 47), (29, 44, 36, 47), (20, 43, 14, 46), (29, 42, 36, 43)),
    PlayerPose((18, 42), (27, 36), (33, 29), (-13, 11), (13, 44, 9, 47), (30, 42, 34, 47), (20, 40, 14, 44), (31, 40, 36, 40)),
    PlayerPose((20, 39), (26, 31), (30, 24), (-11, 13), (14, 44, 10, 47), (30, 42, 32, 47), (20, 36, 15, 39), (31, 36, 35, 34)),
    PlayerPose((21, 36), (25, 27), (29, 20), (-10, 13), (15, 43, 12, 47), (28, 41, 31, 47), (21, 33, 16, 36), (30, 32, 34, 29)),
]
STICKY = [
    PlayerPose((20, 37), (25, 27), (29, 19), (-8, 13), (14, 43, 10, 47), (30, 40, 30, 45), (22, 33, 17, 33), (30, 33, 37, 30), "startled"),
    PlayerPose((18, 39), (20, 29), (22, 21), (-9, 11), (16, 43, 10, 47), (27, 40, 28, 43), (17, 33, 13, 29), (25, 33, 31, 27), "startled"),
    PlayerPose((21, 37), (25, 27), (29, 18), (-11, 12), (15, 43, 10, 47), (28, 38, 32, 40), (19, 33, 14, 31), (28, 32, 34, 28), "startled"),
]
CAUGHT = [
    PlayerPose((20, 34), (25, 24), (28, 16), (-8, 15), (16, 43, 11, 47), (29, 40, 30, 46), (18, 24, 16, 19), (29, 24, 37, 20), "startled"),
    PlayerPose((23, 31), (26, 22), (30, 14), (-12, 10), (17, 38, 18, 44), (31, 36, 36, 40), (20, 19, 18, 14), (31, 19, 38, 17), "startled"),
    PlayerPose((22, 31), (24, 21), (27, 13), (-10, 12), (19, 38, 12, 42), (29, 37, 27, 43), (21, 19, 20, 14), (31, 20, 36, 15), "startled"),
    PlayerPose((22, 32), (23, 23), (25, 15), (-7, 14), (18, 38, 15, 43), (28, 36, 29, 43), (19, 26, 16, 31), (27, 28, 30, 33), "blink"),
]

# Settings: frame list in playback order, FPS, loop.
PLAYER_ACTIONS = {
    "PlayerIdle": (IDLE, 4, True),
    "PlayerRun": (RUN, 14, True),
    "PlayerJumpRise": (JUMP_RISE, 12, False),
    "PlayerJumpApex": (JUMP_APEX, 10, False),
    "PlayerJumpFall": (JUMP_FALL, 12, False),
    "PlayerDoubleJump": (EXTRA_JUMP, 14, False),
    "PlayerLand": (LAND, 16, False),
    "PlayerSlideEnter": (SLIDE_ENTER, 18, False),
    "PlayerSlideHold": (SLIDE_HOLD, 8, True),
    "PlayerSlideExit": (SLIDE_EXIT, 18, False),
    "PlayerSticky": (STICKY, 8, True),
    "PlayerCaught": (CAUGHT, 10, False),
}


def rect(layer, color, x0, y0, x1, y1):
    layer.rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1, color)


def pix(layer, color, x, y):
    layer.rect(x, y, 1, 1, color)


def poly(layer, color, *points):
    layer.polygon(points, color)


def line(layer, color, *points):
    for a, b in zip(points, points[1:]):
        layer.line(*a, *b, color)


def piece(layer, color, center, points):
    x, y = center
    poly(layer, color, *((x + dx, y + dy) for dx, dy in points))


def stroke(layer, color, center, points):
    x, y = center
    line(layer, color, *((x + dx, y + dy) for dx, dy in points))


def beam(layer, a, b, radius, color):
    x0, y0 = a
    x1, y1 = b
    span = max(1, hypot(x1 - x0, y1 - y0))
    ox, oy = round(radius * (y1 - y0) / span), round(radius * (x0 - x1) / span)
    poly(layer, color, (x0 + ox, y0 + oy), (x1 + ox, y1 + oy),
         (x1 - ox, y1 - oy), (x0 - ox, y0 - oy))


def draw_leg(layer, hip, joint_set, far):
    kx, ky, ax, ay = joint_set
    knee, ankle = (kx, ky), (ax, ay)
    pants = "#29344c" if far else "#35455d"
    inset = "#414461" if far else "#607087"
    beam(layer, hip, knee, 4, OUTLINE)
    beam(layer, knee, ankle, 3, OUTLINE)
    rect(layer, OUTLINE, kx - 2, ky - 2, kx + 2, ky + 2)
    beam(layer, hip, knee, 2.5, pants)
    beam(layer, knee, ankle, 1.5, pants)
    line(layer, inset, (hip[0] + 1, hip[1]), (kx + 1, ky - 1), (ax + 1, ay - 1))
    if not far:
        pix(layer, "#7d8895", kx, ky)
    piece(layer, OUTLINE, ankle, [(-3, 0), (1, -2), (3, 0), (5, 0), (7, 2), (6, 3), (-3, 3)])
    rect(layer, OUTLINE, ax - 3, ay + 3, ax + 5, ay + 3)
    piece(layer, "#233346" if far else "#364b60", ankle, [(-2, 0), (1, -1), (3, 1), (5, 1), (6, 2), (-2, 2)])
    stroke(layer, "#76969a" if far else "#b4d6ce", ankle, [(-2, 2), (4, 2)])
    if not far:
        stroke(layer, "#85b0ad", ankle, [(0, 0), (2, 0)])


def draw_arm(layer, shoulder, joint_set, far):
    ex, ey, hx, hy = joint_set
    elbow, hand = (ex, ey), (hx, hy)
    beam(layer, shoulder, elbow, 3, OUTLINE)
    beam(layer, elbow, hand, 2, OUTLINE)
    rect(layer, OUTLINE, ex - 2, ey - 2, ex + 2, ey + 2)
    sleeve = "#487a7f" if far else "#64a2a5"
    beam(layer, shoulder, elbow, 1.6, sleeve)
    beam(layer, elbow, hand, 1.1, sleeve)
    line(layer, "#6a9298" if far else "#a0d5d0", (shoulder[0] + 1, shoulder[1] - 1), (ex + 1, ey - 1))
    piece(layer, SKIN_EDGE, hand, [(-2, -1), (0, -2), (2, -1), (3, 0), (2, 2), (-1, 2), (-2, 1)])
    piece(layer, "#b77367" if far else "#e1a592", hand, [(-1, -1), (1, -1), (2, 0), (1, 1), (-1, 1)])
    if not far:
        pix(layer, "#f4c3a0", hx + 1, hy - 1)


def draw_hair(layer, head, tail):
    tx, ty = tail
    if tx < -12 and ty <= 11:
        # A wide sheet of hair streams from the crown in fast poses.
        piece(layer, OUTLINE, head, [(-8, -6), (-3, -7), (-2, 5), (-4, 8),
              (tx + 3, ty + 1), (tx - 3, ty + 3), (tx - 7, ty + 2),
              (tx - 6, ty - 3), (tx - 3, ty - 4), (-10, -1)])
        piece(layer, "#433047", head, [(-8, -4), (-4, -5), (-3, 4), (-5, 7),
              (tx + 2, ty), (tx - 3, ty + 2), (tx - 5, ty + 1),
              (tx - 4, ty - 2), (tx - 2, ty - 3), (-9, 0)])
        stroke(layer, "#866377", head, [(-7, -3), (-10, 1), (tx - 4, ty - 2)])
        stroke(layer, "#74526c", head, [(-5, 1), (-9, 4), (tx - 4, ty + 1)])
        return
    outer = [(-8, -5), (-4, -7), (-2, 1), (-3, 7), (tx + 3, ty - 1),
             (tx + 1, ty + 2), (tx - 4, ty + 2), (tx - 7, ty + 1),
             (tx - 6, ty - 3), (-9, 6), (-9, 0)]
    inner = [(-7, -4), (-4, -5), (-4, 6), (tx + 2, ty - 1),
             (tx, ty + 1), (tx - 5, ty + 1), (tx - 5, ty - 3), (-8, 6)]
    piece(layer, OUTLINE, head, outer)
    piece(layer, "#433047", head, inner)
    stroke(layer, "#866377", head, [(-6, -3), (-7, 3), (tx - 3, ty - 2), (tx - 4, ty - 1)])
    stroke(layer, "#6f4f68", head, [(-4, 5), (tx - 1, ty - 1), (tx - 1, ty)])
    if tx > -8:
        piece(layer, OUTLINE, head, [(-3, 2), (0, 2), (-1, 8), (1, ty - 3),
                                     (0, ty + 1), (-4, ty), (-4, 12), (-5, 6)])
        piece(layer, "#4c3750", head, [(-4, 5), (-2, 5), (-2, 9), (0, ty - 3),
                                       (-1, ty), (-3, ty - 1), (-3, 12)])
        stroke(layer, "#977084", head, [(-3, 7), (-3, 10), (-1, ty - 3), (-1, ty - 1)])


def draw_pack(layer, shoulder, hip):
    sx, sy = shoulder
    bx, by = (sx + hip[0]) // 2 - 6, (sy + hip[1]) // 2
    piece(layer, OUTLINE, (bx, by), [(-4, -5), (-1, -8), (4, -8), (7, -5), (7, 4),
                                   (5, 8), (-4, 7), (-7, 4), (-7, -1)])
    piece(layer, "#844e46", (bx, by), [(-4, -4), (-1, -7), (4, -7), (6, -4), (6, 4),
                                     (4, 7), (-3, 6), (-6, 3), (-6, -1)])
    piece(layer, "#ba795b", (bx, by), [(-4, -3), (-1, -6), (4, -6), (5, -3), (4, 2),
                                      (-1, 4), (-5, 3), (-5, -1)])
    stroke(layer, "#eba586", (bx, by), [(-5, 0), (-4, -3), (-1, -6), (3, -6)])
    stroke(layer, "#563e43", (bx, by), [(-5, 3), (0, 3), (2, 2)])
    rect(layer, "#e4be80", bx - 3, by + 2, bx - 2, by + 3)
    pix(layer, "#d48d66", bx - 2, by + 5)
    poly(layer, "#583840", (sx - 4, sy - 3), (sx + 1, sy - 4), (sx + 3, sy - 2), (sx + 2, sy))
    line(layer, "#bc7d5a", (sx - 4, sy - 3), (sx - 1, sy - 3), (sx + 2, sy - 1))


def draw_torso(layer, shoulder, hip):
    sx, sy = shoulder
    px, py = hip
    poly(layer, OUTLINE, (sx - 4, sy - 5), (sx + 3, sy - 5), (sx + 6, sy - 1),
         (sx + 5, sy + 3), (px + 5, py + 2), (px + 2, py + 5), (px - 5, py + 3),
         (px - 6, py), (sx - 6, sy - 1))
    poly(layer, "#3e6b78", (sx - 4, sy - 4), (sx + 3, sy - 4), (sx + 5, sy - 1),
         (sx + 4, sy + 3), (px + 4, py + 2), (px + 1, py + 4), (px - 4, py + 2),
         (px - 5, py), (sx - 5, sy - 1))
    poly(layer, "#6fa9af", (sx - 3, sy - 3), (sx + 2, sy - 4), (sx + 4, sy - 1),
         (px + 3, py + 1), (px - 1, py + 2), (sx - 2, sy + 4), (sx - 4, sy))
    poly(layer, "#9acfc8", (sx - 3, sy - 2), (sx + 2, sy - 3), (sx + 3, sy - 1),
         (sx + 2, sy + 1), (sx - 2, sy + 1))
    line(layer, "#b8dbcb", (sx + 3, sy - 2), (sx + 3, sy + 1), (px + 3, py + 1))
    line(layer, "#d09575", (sx - 3, sy - 3), (sx - 2, sy + 2), (px + 2, py + 1))
    pix(layer, "#d8e9ce", sx + 1, sy)


def draw_head(layer, center, face):
    x, y = center
    piece(layer, OUTLINE, center, [(-8, -3), (-6, -7), (-3, -9), (2, -9), (6, -7), (8, -4),
                                   (8, 0), (9, 2), (9, 3), (8, 4), (8, 6), (5, 8),
                                   (3, 8), (3, 10), (-1, 10), (-3, 7), (-6, 6), (-8, 2)])
    piece(layer, "#aa655f", center, [(-5, -3), (-2, -6), (4, -6), (7, -4), (7, 0),
                                     (8, 2), (8, 3), (7, 3), (7, 6), (4, 7),
                                     (2, 7), (2, 9), (-1, 9), (-2, 6), (-5, 5)])
    piece(layer, "#e8ae93", center, [(-3, -3), (0, -5), (4, -5), (6, -4), (7, 0),
                                     (8, 2), (7, 3), (7, 5), (4, 6), (0, 6), (-2, 4)])
    piece(layer, "#f5c9a7", center, [(2, -4), (5, -4), (6, -2), (6, 0),
                                    (7, 2), (6, 3), (4, 3), (2, 1)])
    piece(layer, HAIR, center, [(-7, -3), (-5, -6), (-2, -8), (3, -8), (6, -6), (7, -4),
                               (3, -5), (0, -3), (-1, -1), (-2, 2), (-4, 1), (-5, 5), (-7, 2)])
    stroke(layer, HAIR_LIT, center, [(-6, -3), (-3, -6), (1, -7), (3, -7), (5, -6)])
    stroke(layer, "#68496c", center, [(-5, -3), (-2, -5), (0, -5)])
    rect(layer, "#dc937f", x - 3, y + 2, x - 2, y + 3)
    pix(layer, "#f6c382", x - 3, y + 4)
    if face == "blink":
        rect(layer, SKIN_EDGE, x + 4, y, x + 6, y)
    else:
        rect(layer, "#593542", x + 4, y - 2, x + 6, y - 2)
        rect(layer, "#f7dac3", x + 4, y, x + 6, y + 1)
        rect(layer, "#2a1f32", x + 5, y, x + 6, y + 1)
    if face == "startled":
        rect(layer, "#813d4a", x + 5, y + 4, x + 6, y + 5)
    else:
        rect(layer, "#a46460", x + 5, y + 4, x + 6, y + 4)


def draw_player(pose, layers):
    far, leg, outfit, hair, face, near = layers
    draw_leg(far, pose.hips, pose.far_leg, True)
    draw_arm(far, pose.shoulder, pose.far_arm, True)
    draw_leg(leg, pose.hips, pose.near_leg, False)
    draw_torso(outfit, pose.shoulder, pose.hips)
    draw_pack(outfit, pose.shoulder, pose.hips)
    draw_hair(hair, pose.head, pose.hair_tail)
    draw_head(face, pose.head, pose.face)
    draw_arm(near, (pose.shoulder[0] - 2, pose.shoulder[1] + 1), pose.near_arm, False)


@dataclass(frozen=True)
class MonsterPose:
    haunch: tuple
    shoulder: tuple
    head: tuple
    trail: tuple
    far_leg: tuple
    near_leg: tuple
    far_arm: tuple
    near_arm: tuple
    claws: int = 0


CHASE = [
    MonsterPose((36, 55), (54, 34), (64, 29), (-14, 12), (30, 73, 22, 83), (49, 73, 56, 85), (56, 50, 59, 63), (48, 53, 60, 57)),
    MonsterPose((37, 56), (54, 35), (65, 30), (-12, 14), (31, 74, 22, 81), (48, 76, 49, 85), (56, 52, 64, 61), (47, 54, 60, 60)),
    MonsterPose((37, 54), (54, 33), (65, 29), (-13, 13), (37, 75, 26, 77), (43, 75, 42, 85), (58, 50, 65, 58), (45, 52, 59, 60)),
    MonsterPose((36, 52), (53, 31), (64, 27), (-16, 10), (47, 68, 44, 77), (34, 70, 24, 84), (59, 48, 68, 56), (46, 46, 57, 54)),
    MonsterPose((36, 55), (54, 34), (64, 29), (-16, 11), (49, 73, 56, 85), (30, 73, 22, 83), (48, 53, 60, 57), (56, 50, 61, 63)),
    MonsterPose((37, 56), (54, 35), (65, 30), (-13, 14), (48, 76, 49, 85), (31, 74, 22, 81), (47, 54, 59, 60), (56, 52, 64, 61)),
    MonsterPose((37, 54), (54, 33), (65, 29), (-14, 13), (43, 75, 42, 85), (37, 75, 26, 77), (45, 52, 56, 61), (58, 50, 65, 58)),
    MonsterPose((36, 52), (53, 31), (64, 27), (-16, 10), (34, 70, 24, 84), (47, 68, 44, 77), (46, 46, 57, 54), (59, 48, 68, 56)),
]
ANTICIPATE = [
    MonsterPose((37, 56), (53, 35), (63, 30), (-12, 13), (31, 74, 23, 85), (48, 74, 55, 85), (52, 53, 60, 60), (46, 52, 54, 54), 1),
    MonsterPose((35, 60), (48, 39), (57, 32), (-11, 12), (29, 76, 22, 85), (47, 74, 55, 85), (51, 48, 61, 43), (41, 54, 44, 41), 2),
    MonsterPose((33, 60), (47, 41), (56, 34), (-11, 12), (29, 76, 22, 85), (47, 74, 55, 85), (51, 49, 59, 40), (37, 49, 41, 36), 2),
]
CATCH = [
    MonsterPose((37, 58), (54, 39), (64, 32), (-13, 12), (30, 77, 22, 85), (49, 73, 56, 85), (61, 47, 72, 48), (58, 48, 68, 46), 2),
    MonsterPose((40, 56), (60, 39), (66, 31), (-18, 10), (32, 76, 22, 85), (52, 73, 57, 85), (69, 47, 77, 54), (67, 46, 77, 49), 3),
    MonsterPose((40, 57), (59, 40), (65, 32), (-18, 11), (33, 75, 23, 85), (52, 75, 58, 85), (68, 51, 76, 55), (66, 48, 78, 50), 4),
    MonsterPose((39, 57), (56, 38), (64, 30), (-14, 14), (31, 76, 23, 85), (51, 75, 58, 85), (64, 51, 73, 55), (62, 47, 75, 50), 4),
]
MONSTER_SLIDE = [
    MonsterPose((34, 67), (55, 59), (65, 66), (-17, 0), (44, 80, 30, 83), (18, 81, 10, 85), (68, 74, 77, 76), (47, 82, 73, 79), 2),
    MonsterPose((34, 67), (55, 60), (66, 67), (-18, -2), (45, 80, 30, 83), (18, 81, 10, 85), (68, 74, 78, 76), (48, 82, 74, 79), 2),
    MonsterPose((34, 67), (55, 60), (65, 67), (-17, 1), (44, 81, 30, 83), (19, 81, 10, 85), (67, 74, 77, 76), (48, 82, 73, 79), 2),
]
MONSTER_ACTIONS = {
    "MonsterChase": (CHASE, 12, True),
    "MonsterAnticipate": (ANTICIPATE, 10, False),
    "MonsterCatch": (CATCH, 12, False),
}

MONSTER_INK = "#231524"
RED_LOW = "#542431"
RED_CLOTH = "#773044"
RED_MID = "#a2404c"
RED_HIGH = "#cd575e"
RED_RIM = "#ed917d"


def monster_leg(layer, haunch, joint_set, far):
    kx, ky, ax, ay = joint_set
    knee, ankle = (kx, ky), (ax, ay)
    upper = RED_LOW if far else RED_CLOTH
    beam(layer, haunch, knee, 7 if far else 8, MONSTER_INK)
    beam(layer, knee, ankle, 5, MONSTER_INK)
    rect(layer, MONSTER_INK, kx - 4, ky - 4, kx + 4, ky + 4)
    beam(layer, haunch, knee, 5.5 if far else 6, upper)
    beam(layer, knee, ankle, 3, upper)
    poly(layer, upper, (ax - 3, ay - 4), (ax + 4, ay - 3),
         (ax + 2, ay + 1), (ax - 2, ay + 1))
    line(layer, "#704151" if far else RED_MID, (haunch[0] + 3, haunch[1]),
         (kx + 4, ky), (ax + 2, ay - 3))
    if not far:
        line(layer, RED_HIGH, (kx + 3, ky - 2), (kx + 4, ky), (kx + 3, ky + 2))
        line(layer, "#4b2435", (kx - 2, ky + 1), (ax - 2, ay - 2))
    piece(layer, MONSTER_INK, ankle, [(-5, -2), (2, -3), (5, -1), (8, -1), (10, 1), (8, 3), (-7, 3)])
    rect(layer, MONSTER_INK, ax - 6, ay + 3, ax + 7, ay + 3)
    piece(layer, "#463046" if far else "#55374a", ankle,
          [(-4, -2), (2, -2), (5, 0), (8, 0), (9, 1), (8, 2), (-5, 2)])
    stroke(layer, "#95606b" if far else "#ae747b", ankle, [(2, 0), (5, 1), (8, 1)])


def monster_body(layer, pose):
    sx, sy = pose.shoulder
    vx, vy = pose.haunch
    tx, ty = pose.trail
    anchor = (vx + tx, vy + ty)
    a, b = anchor
    poly(layer, MONSTER_INK, (sx - 6, sy - 13), (sx + 4, sy - 10), (sx + 10, sy - 3),
         (sx + 6, sy + 9), (vx + 11, vy + 9), (vx + 10, vy + 17),
         (vx + 4, vy + 12), (vx - 1, vy + 21), (vx - 4, vy + 13), (a + 9, b + 8),
         (a + 7, b + 1), (a - 3, b + 4), (a + 1, b - 3), (a - 7, b),
         (a - 3, b - 9), (vx - 7, vy - 14), (sx - 15, sy - 1), (sx - 12, sy - 8))
    poly(layer, RED_LOW, (sx - 7, sy - 11), (sx + 3, sy - 8), (sx + 8, sy - 2),
         (sx + 4, sy + 8), (vx + 9, vy + 8), (vx + 9, vy + 14), (vx + 4, vy + 10),
         (vx - 1, vy + 18), (vx - 3, vy + 12), (a + 9, b + 5), (a + 8, b - 1),
         (a, b + 2), (a + 3, b - 5), (a - 5, b - 2), (a - 2, b - 8),
         (vx - 6, vy - 13), (sx - 14, sy), (sx - 11, sy - 7))
    poly(layer, RED_CLOTH, (sx - 8, sy - 9), (sx + 1, sy - 8), (sx + 3, sy - 3),
         (vx + 3, vy - 6), (vx - 2, vy + 9), (a + 7, b + 2),
         (a + 8, b - 4), (a - 2, b - 3), (vx - 5, vy - 13), (sx - 12, sy))
    poly(layer, RED_MID, (sx - 7, sy - 9), (sx - 2, sy - 8), (sx - 2, sy - 4),
         (vx - 1, vy - 11), (vx - 6, vy - 2), (a - 2, b - 4), (vx - 3, vy - 15), (sx - 10, sy - 2))
    line(layer, RED_HIGH, (sx - 12, sy - 1), (sx - 10, sy - 6), (sx - 7, sy - 9), (sx - 4, sy - 9))
    line(layer, "#a85263", (vx + 3, vy - 7), (vx, vy - 1), (vx - 6, vy + 8))
    line(layer, "#351b2a", (vx + 2, vy - 6), (vx - 2, vy + 3), (a + 8, b + 4))
    line(layer, "#422032", (a + 4, b - 5), (vx - 5, vy - 6), (vx + 1, vy - 8))
    line(layer, "#b35a65", (a - 1, b - 5), (a + 5, b - 7), (vx - 7, vy - 7))
    pix(layer, RED_RIM, sx - 9, sy - 7)


def monster_head(layer, head, claws):
    x, y = head
    piece(layer, MONSTER_INK, head, [(-18, 0), (-16, -10), (-12, -16), (-4, -19),
                                     (4, -18), (11, -13), (14, -8), (17, -1),
                                     (16, 4), (17, 7), (13, 10), (10, 10),
                                     (8, 15), (3, 12), (-2, 15), (-7, 11),
                                     (-13, 13), (-11, 8), (-18, 9)])
    piece(layer, RED_LOW, head, [(-16, 0), (-15, -9), (-11, -15), (-4, -18),
                                 (3, -17), (10, -12), (13, -8), (16, -1),
                                 (15, 4), (15, 7), (12, 9), (9, 9),
                                 (7, 13), (3, 10), (-2, 13), (-7, 10),
                                 (-11, 11), (-9, 6), (-16, 7)])
    piece(layer, RED_CLOTH, head, [(-13, -2), (-13, -9), (-10, -14), (-3, -17),
                                   (4, -16), (10, -12), (13, -7), (12, 3), (9, 8),
                                   (7, 11), (3, 8), (-3, 12), (-7, 7), (-11, 9)])
    piece(layer, RED_MID, head, [(-13, -3), (-12, -9), (-9, -13), (-4, -16),
                                 (4, -15), (9, -12), (13, -8), (13, -5),
                                 (8, -8), (1, -8), (-4, -5), (-7, -2),
                                 (-9, 3), (-14, 5)])
    piece(layer, "#2a1826", head, [(-4, -3), (1, -7), (8, -7), (12, -4),
                                   (14, -1), (13, 4), (11, 7), (6, 9),
                                   (3, 7), (0, 8), (-2, 5)])
    piece(layer, "#38232e", head, [(2, -3), (7, -5), (11, -4), (12, -1),
                                   (12, 3), (9, 5), (5, 5), (2, 4)])
    stroke(layer, RED_HIGH, head, [(-15, 2), (-14, -6), (-11, -12), (-6, -16),
                                   (0, -17), (5, -16), (10, -12), (13, -8)])
    stroke(layer, RED_RIM, head, [(-11, -12), (-7, -15), (-3, -16), (1, -16), (4, -15)])
    stroke(layer, "#f3a38c", head, [(5, -15), (8, -13), (11, -10)])
    stroke(layer, RED_HIGH, head, [(-5, 5), (-2, 7), (-3, 10)])
    stroke(layer, RED_MID, head, [(11, 4), (10, 7), (8, 9)])
    stroke(layer, "#cc6667", head, [(-11, -3), (-7, -8), (-2, -10), (4, -10)])
    stroke(layer, "#622c3b", head, [(-11, 3), (-8, 0), (-7, -3), (-4, -6)])
    rect(layer, "#a6625e", x + 6, y, x + 11, y + 1)
    rect(layer, "#ffdc9c" if claws >= 2 else "#eec58a", x + 8, y, x + 11, y)
    pix(layer, "#fff1bb", x + 11, y)
    pix(layer, "#ac716e", x + 4, y - 1)
    if claws >= 2:
        rect(layer, "#f39875", x + 11, y + 1, x + 12, y + 1)
        pix(layer, "#ffba80", x + 8, y + 1)
    line(layer, "#a64148", (x + 4, y + 4), (x + 8, y + 5), (x + 10, y + 4))


def monster_arm(layer, shoulder, joints, far, claws):
    ex, ey, wx, wy = joints
    elbow, wrist = (ex, ey), (wx, wy)
    beam(layer, shoulder, elbow, 6, MONSTER_INK)
    beam(layer, elbow, wrist, 5, MONSTER_INK)
    rect(layer, MONSTER_INK, ex - 4, ey - 4, ex + 4, ey + 4)
    beam(layer, shoulder, elbow, 4, RED_LOW if far else RED_MID)
    beam(layer, elbow, wrist, 3, "#64424c" if far else "#95606b")
    line(layer, "#9c636b" if far else "#dda094", (elbow[0] + 1, elbow[1] - 2), (wx, wy - 2))
    line(layer, RED_MID if far else RED_HIGH, (shoulder[0] + 1, shoulder[1] - 1), (ex + 2, ey - 3))
    poly(layer, RED_LOW if far else RED_CLOTH, (ex - 4, ey - 4), (ex + 3, ey - 2),
         (ex + 4, ey + 2), (ex + 1, ey + 2), (ex - 1, ey + 4), (ex - 5, ey + 1))

    # Claws remain aimed at the player across the anticipation and lunge.
    if claws == 3:
        fingers = [
            [(3, -2), (9, -5), (15, -4)], [(5, -1), (11, -1), (15, 1)],
            [(4, 1), (10, 2), (14, 5)], [(2, 3), (7, 5), (9, 8)],
        ]
    elif claws == 4:
        fingers = [
            [(3, -2), (9, -5), (13, -2), (10, 0)], [(5, -1), (11, -1), (14, 2), (11, 4)],
            [(4, 1), (9, 3), (12, 6), (9, 7)], [(2, 3), (6, 6), (7, 9)],
        ]
    elif claws == 2:
        fingers = [
            [(3, -2), (7, -6), (11, -6), (13, -5)], [(5, -1), (10, -3), (14, -2)],
            [(4, 1), (8, 2), (12, 4)], [(2, 3), (5, 5), (7, 8)],
        ]
    else:
        fingers = [
            [(3, -2), (9, -2), (13, 1), (13, 4)], [(5, -1), (10, 1), (12, 5), (10, 7)],
            [(4, 1), (8, 3), (9, 7), (6, 9)], [(2, 3), (5, 5), (5, 8)],
        ]
    for path in fingers:
        for a, b in zip(path, path[1:]):
            layer.line(wx + a[0], wy + a[1], wx + b[0], wy + b[1], MONSTER_INK, 3)
    piece(layer, MONSTER_INK, wrist, [(-4, -4), (1, -5), (6, -4), (9, -1),
                                      (8, 4), (4, 7), (0, 6), (-3, 3)])
    piece(layer, "#8f636b" if far else "#b88981", wrist,
          [(-3, -3), (1, -4), (6, -3), (8, -1), (7, 3), (4, 6), (1, 5), (-2, 3)])
    piece(layer, "#b78c85" if far else "#dfb49b", wrist,
          [(0, -3), (4, -3), (7, -1), (6, 2), (3, 3), (1, 1)])
    for finger, path in enumerate(fingers):
        stroke(layer, "#aa7979" if far else "#e2b49a", wrist, path)
        for xx, yy in path[-1:]:
            pix(layer, "#c19488" if far else "#ffe3b6", wx + xx, wy + yy)


def draw_monster(pose, layers):
    far, legs, cloak, hood, near = layers
    monster_leg(far, pose.haunch, pose.far_leg, True)
    monster_arm(far, (pose.shoulder[0] + 3, pose.shoulder[1]), pose.far_arm, True, pose.claws)
    monster_leg(legs, pose.haunch, pose.near_leg, False)
    monster_body(cloak, pose)
    monster_head(hood, pose.head, pose.claws)
    monster_arm(near, (pose.shoulder[0] - 5, pose.shoulder[1] + 2), pose.near_arm, False, pose.claws)


def draw_monster_slide(pose, layers):
    # The tighter profile keeps the hood and trailing cloak inside the 32px opening.
    prone_layers = [Image(96, 96) for _ in layers]
    draw_monster(pose, prone_layers)
    foot_y = 89
    for layer, prone in zip(layers, prone_layers):
        for dy in range((foot_y * 2 + 2) // 3):
            source_y = foot_y - 1 - dy * 3 // 2
            layer.blit(prone.crop(0, source_y, prone.w, 1), 0, foot_y - 1 - dy)


def build(out):
    monster_layers = ["Far limbs", "Near leg", "Torn cloak", "Hood and eyes", "Near claw"]
    sets = [
        (PLAYER_ACTIONS, (48, 56), (0.5, 5 / 56), draw_player,
         ["Far limbs", "Near leg", "Jacket and backpack", "Long hair", "Head", "Near arm"]),
        (MONSTER_ACTIONS, (96, 96), (0.5, 7 / 96), draw_monster, monster_layers),
        ({"MonsterSlide": (MONSTER_SLIDE, 12, True)}, (96, 96), (0.5, 7 / 96), draw_monster_slide, monster_layers),
    ]
    for actions, (w, h), pivot, draw, names in sets:
        for name, (poses, fps, loop) in actions.items():
            layers = [Image(w * len(poses), h) for _ in names]
            for i, pose in enumerate(poses):
                frame_layers = [Image(w, h) for _ in names]
                draw(pose, frame_layers)
                for layer, frame in zip(layers, frame_layers):
                    layer.blit(frame, i * w, 0)
            flat = Image(w * len(poses), h)
            for layer in layers:
                flat.blit(layer)
            out.sprite("Characters", name, flat, frame=(w, h), pivot=pivot, fps=fps, loop=loop)
            out.source("Characters", name, list(zip(names, layers)))
