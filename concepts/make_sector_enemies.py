"""Draws ideas for enemies that give sectors 2 and 3 a theme. None of them is in the game.

What each one does is in sectors/SECTORS.md. This folder has a .gdignore, so Godot doesn't
import any of it. Run it again after changing something: python concepts/make_sector_enemies.py
With names it only draws those: python concepts/make_sector_enemies.py Matriarch Bell

Every picture is as big as it would be in the game and points up. sectors/large has the same
ones three times as big, and sectors/workshop as pencil on paper.
"""

import math
import os
import random
import sys

import make_bosses
from make_bosses import (
    make_boss, make_pictures, block, canvas, smooth, skin, mirrored, tube, stamp, lamp, both_seams, seams,
    BLACK, D1, D2, D3, D4, L1, L2, L3, R1, R2, R3, HOT, WARM, PALE, GOLD, WHITE, U1, U2, U3, U4, K1, K2, K3,
    X0, X1, X2, X3, X4, X5, BONE1, BONE2, F0, F1, F2, W1, W2, W3, W4,
    both, both_rect, both_circle, middle, on_hull, rivets, grate, engine)

OUT = os.path.join(make_bosses.HERE, "sectors")
LARGE = 3

FIRST = len(make_boss.COLORS)
make_boss.COLORS.extend([
    # Drowned hulls, and the light inside of them
    (22, 28, 33), (34, 45, 52), (52, 67, 74), (78, 97, 103), (116, 136, 138),
    (30, 84, 88), (92, 176, 172), (196, 244, 234),
    # Ice
    (30, 44, 66), (58, 84, 116), (98, 132, 164), (150, 186, 208), (206, 230, 240), (246, 252, 255),
    # Ivory, and dark gold
    (112, 100, 84), (170, 156, 132), (218, 206, 180), (120, 82, 30),
    # Ceramic
    (40, 42, 48), (78, 82, 90), (128, 134, 142), (178, 184, 190), (222, 226, 230),
    # Basalt, and what is hot in it
    (24, 18, 18), (42, 31, 29), (64, 47, 42), (92, 68, 58),
    (128, 30, 14), (222, 78, 20), (255, 158, 48), (255, 228, 150),
])
(Q1, Q2, Q3, Q4, Q5, H1, H2, H3, I1, I2, I3, I4, I5, I6, J1, J2, J3, GOLD0,
 Z1, Z2, Z3, Z4, Z5, Y1, Y2, Y3, Y4, O1, O2, O3, O4) = range(FIRST, len(make_boss.COLORS))

GREEN = [(X2, 5), (X3, 9), (X4, 0)]
ICE = (I1, I2, I3, I4, I5)
ROCK = (Y1, Y2, Y2, Y3, Y4)


def plate(c, points, *look):
    """Like the one for the bosses, but the lit edges never stick out at sharp corners."""
    shape, paint = canvas(c.w, c.h), canvas(c.w, c.h)
    shape.poly(points, 1)
    make_boss.plate(paint, points, *look)
    for target, mask, source in zip(c.rows, shape.rows, paint.rows):
        for x, color in enumerate(source):
            if color and (mask[x] or color == BLACK):
                target[x] = color


def both_plate(c, points, *look):
    plate(c, points, *look)
    plate(c, [(c.w - x, y) for x, y in points], *look)


def outlined(c, half, fill, light=None, dark=None, outline=3):
    plate(c, mirrored(c, half), fill, light, dark, outline)


def both_skin(c, points, colors, outline=5, steps=6):
    skin(c, points, colors, outline, steps)
    skin(c, [(c.w - x, y) for x, y in points], colors, outline, steps)


def eye(c, x, y, r=6):
    """Every enemy has something red that glows, whatever it is made of."""
    c.circle(x, y, r, BLACK)
    c.circle(x, y, r * 0.72, F1)
    c.circle(x, y, r * 0.38, WARM)


def both_eyes(c, x, y, r=6):
    eye(c, x, y, r)
    eye(c, c.w - x, y, r)


def around(x, y, r, count, turn=0.0):
    return [(x + math.cos(turn + i * math.tau / count) * r, y + math.sin(turn + i * math.tau / count) * r) for i in range(count)]


def gem(c, points, middle_point, colors=ICE, outline=4, edge=None):
    """Flat sides that all meet in one point, brighter toward the light at the top left."""
    ring = list(zip(points, points[1:] + points[:1]))
    area = sum(x1 * y2 - x2 * y1 for (x1, y1), (x2, y2) in ring)
    for a, b in ring:
        dx, dy = b[0] - a[0], b[1] - a[1]
        length = math.hypot(dx, dy) or 1
        nx, ny = (dy / length, -dx / length) if area > 0 else (-dy / length, dx / length)
        light = (nx * -0.55 + ny * -0.83 + 1) / 2
        c.poly([a, b, middle_point], colors[min(int(light * len(colors)), len(colors) - 1)])
    if edge is not None:
        for a in points:
            c.line(a, middle_point, 1.6, edge)
    for a, b in ring:
        c.line(a, b, outline, BLACK)


def both_gem(c, points, middle_point, *look, **more):
    gem(c, points, middle_point, *look, **more)
    gem(c, [(c.w - x, y) for x, y in points], (c.w - middle_point[0], middle_point[1]), *look, **more)


def vein(c, points, width=5):
    """A crack with something molten in it."""
    for color, share in ((O1, 1.0), (O2, 0.62), (O3, 0.28)):
        on_hull(c, lambda p: [p.line(a, b, max(width * share, 1.2), color) for a, b in zip(points, points[1:])])


def both_vein(c, points, width=5):
    vein(c, points, width)
    vein(c, [(c.w - x, y) for x, y in points], width)


def leg(c, points, width=5):
    """Three joints, black with a green middle."""
    for a, b in zip(points, points[1:]):
        c.line(a, b, width, X0)
    for a, b in zip(points, points[1:]):
        c.line(a, b, max(width - 3.4, 1.4), X4)


def both_leg(c, points, width=5):
    leg(c, points, width)
    leg(c, [(c.w - x, y) for x, y in points], width)


# =========================
# 2A, THE BROOD
# =========================


def mite():
    c = canvas(48, 50)
    for y, out, end in ((20, 7, 8), (27, 3, 27), (33, 7, 45)):
        both_leg(c, [(18, y), (out + 3, (y + end) / 2 - 2), (out, end)], 4.4)
    both_skin(c, [(20, 14), (13, 9), (15, 1), (18, 6), (23, 11)], [(BONE1, 2), (BONE2, 0)], 2, 4)
    skin(c, mirrored(c, [(0, 22), (9, 26), (11, 36), (6, 46), (0, 48)]), [(X2, 2), (X3, 4), (X4, 0)], 2.6, 4)
    for y in (31, 38):
        middle(c, [(0, y - 3), (8, y), (8, y + 2), (0, y - 1)], X2)
    skin(c, mirrored(c, [(0, 9), (8, 12), (9, 20), (0, 25)]), [(X3, 2), (X4, 0)], 2.4, 4)
    eye(c, 24, 17, 4.6)
    return c


def mantis():
    c = canvas(130, 140)
    for start, joint, end in (((52, 66), (26, 74), (10, 66)), ((52, 78), (26, 92), (8, 98)), ((54, 88), (36, 108), (22, 126))):
        both_leg(c, [start, joint, end], 6)
    # A long body in rings
    skin(c, mirrored(c, [(0, 60), (15, 70), (17, 96), (9, 124), (0, 138)]), GREEN, 4, 5)
    for y, half in ((86, 15), (98, 14), (110, 11), (121, 7)):
        middle(c, [(0, y - 7), (half, y), (half, y + 3), (0, y - 3)], X2)
        middle(c, [(0, y - 7), (half, y), (half, y + 1), (0, y - 5)], X5)
    # Its scythes, folded and ready
    both_skin(c, [(50, 60), (30, 52), (22, 36), (28, 32), (40, 44), (56, 48)], [(X2, 3), (X3, 5), (X4, 0)], 4, 5)
    both_skin(c, [(22, 40), (12, 26), (16, 8), (34, 1), (50, 6), (34, 12), (28, 22), (32, 36)], [(BONE1, 4), (BONE2, 0)], 4, 5)
    for x, y in ((37, 14), (31, 21), (31, 29)):
        both_circle(c, x, y, 1.8, X0)
    # A head like a wedge
    skin(c, mirrored(c, [(0, 28), (9, 34), (20, 36), (14, 54), (6, 66), (0, 68)]), [(X2, 3), (X3, 5), (X4, 0)], 4, 5)
    both(c, [(46, 38), (56, 44), (54, 52), (47, 45)], X0)
    both(c, [(48, 41), (54, 45), (53, 49), (49, 45)], F2)
    middle(c, [(0, 34), (2, 38), (2, 60), (0, 62)], X5)
    return c


def spitter():
    c = canvas(120, 144)
    for start, joint, end in (((44, 62), (20, 52), (10, 34)), ((40, 80), (14, 80), (4, 92)), ((44, 104), (22, 116), (14, 134))):
        both_leg(c, [start, joint, end], 6)
    # The sack with acid
    skin(c, mirrored(c, [(0, 60), (28, 66), (43, 90), (34, 122), (14, 138), (0, 140)]), [(X1, 3), (X2, 5), (X3, 0)], 4.5, 5)
    skin(c, mirrored(c, [(0, 72), (20, 76), (31, 94), (24, 116), (10, 128), (0, 130)]), [(X5, 4), (GOLD, 7), (WARM, 7), (PALE, 0)], 3, 5)
    for x, y, r in ((52, 92, 4), (69, 101, 5), (56, 112, 3), (66, 86, 2.5)):
        c.circle(x, y, r, X5)
        c.circle(x - 1, y - 1, r * 0.45, WHITE)
    for a, b in (((60, 72), (60, 84)), ((36, 84), (46, 90)), ((40, 118), (48, 112)), ((84, 84), (74, 90)), ((80, 118), (72, 112))):
        c.line(a, b, 3, X2)
    # Neck and head
    skin(c, mirrored(c, [(0, 32), (13, 38), (21, 52), (17, 68), (0, 74)]), GREEN, 4, 5)
    both(c, [(44, 50), (36, 44), (37, 52)], BONE2)
    # The tube it spits with
    skin(c, mirrored(c, [(0, 6), (9, 5), (12, 12), (7, 22), (9, 38), (0, 42)]), [(W1, 3), (W2, 3), (W3, 0)], 3.4, 5)
    for y in (19, 26, 33):
        middle(c, [(0, y), (6, y), (6, y + 2), (0, y + 2)], W1)
    c.poly(around(60, 9, 6.5, 14), X0)
    c.circle(60, 9, 4, GOLD)
    c.circle(60, 9, 2, PALE)
    both_eyes(c, 50, 50, 5)
    eye(c, 60, 57, 4)
    return c


def brooder():
    c = canvas(220, 250)
    for start, joint, end in (((60, 86), (24, 70), (10, 42)), ((48, 124), (12, 122), (3, 148)), ((56, 176), (22, 196), (16, 232))):
        both_leg(c, [start, joint, end], 9)
    skin(c, mirrored(c, [(0, 58), (44, 66), (72, 108), (76, 156), (56, 208), (24, 236), (0, 242)]), [(X1, 4), (X2, 7), (X3, 12), (X4, 0)], 6)
    # The hard edges of its back, open in the middle
    both_skin(c, [(66, 82), (44, 112), (38, 158), (52, 202), (72, 222), (66, 190), (60, 156), (64, 116), (78, 86)], [(X3, 4), (X4, 5), (X5, 0)], 4)
    # Its eggs
    rng = random.Random(4)
    for x, y, r in ((110, 96, 13), (87, 116, 12), (133, 117, 12), (110, 126, 14), (84, 145, 13), (136, 146, 12), (110, 158, 14), (88, 176, 12),
                    (132, 177, 13), (110, 190, 13), (96, 206, 9), (124, 207, 9)):
        c.poly(around(x, y, r + 1.5, 18), X0)
        c.circle(x, y, r - 1, W1)
        c.circle(x, y, r - 3, W2)
        c.circle(x, y, r - 5.5, W3)
        dx, dy = rng.uniform(-2, 2), rng.uniform(-2, 2)
        c.circle(x + dx, y + dy, r * 0.34, F2 if rng.random() < 0.7 else WARM)
        c.circle(x - r * 0.4, y - r * 0.4, 1.8, W4)
    # Its head
    both_skin(c, [(88, 42), (72, 30), (70, 10), (80, 20), (98, 30)], [(BONE1, 3), (BONE2, 0)], 4)
    skin(c, mirrored(c, [(0, 24), (22, 30), (34, 50), (28, 74), (0, 84)]), [(X2, 4), (X3, 8), (X4, 0)], 5)
    middle(c, [(0, 30), (5, 36), (5, 72), (0, 76)], X5)
    both_eyes(c, 93, 48, 6.5)
    both_eyes(c, 86, 61, 4.5)
    both_eyes(c, 102, 38, 4)
    return c


def ray():
    c = canvas(270, 250)
    m = 135
    tube(c, [(m, 130), (m + 5, 170), (m - 7, 206), (m + 4, 232)], 11, 4, ((X0, 1.0), (X3, 0.6), (X5, 0.24)))
    gem(c, [(m + 4, 218), (m + 12, 236), (m + 4, 249), (m - 4, 236)], (m + 4, 234), (BONE1, BONE1, BONE2), 3)
    # Wide wings that end in soft tips
    skin(c, mirrored(c, [(0, 26), (22, 30), (58, 44), (98, 78), (130, 132), (124, 136), (92, 118), (60, 122), (34, 146), (14, 166), (0, 170)]),
         [(X1, 5), (X2, 8), (X3, 15), (X4, 0)], 6, 8)
    for (ax, ay), (bx, by), (dx, dy) in (((30, 58), (70, 72), (108, 112)), ((30, 78), (62, 92), (92, 108)), ((26, 100), (46, 108), (62, 114))):
        for side in (1, -1):
            way = smooth([(m + side * x, y) for x, y in ((ax, ay), (bx, by), (dx, dy))], 8, True)
            seams(c, list(zip(way, way[1:])), X2, 3)
    # Spots that charge before it lets its spores fall
    for x, y, r in ((54, 64, 6), (76, 80, 7), (96, 98, 6), (48, 92, 5), (70, 104, 5)):
        for side in (1, -1):
            c.circle(m + side * x, y, r, X0)
            c.circle(m + side * x, y, r * 0.7, W2)
            c.circle(m + side * x, y, r * 0.36, W4)
    skin(c, mirrored(c, [(0, 34), (13, 46), (20, 84), (14, 130), (0, 156)]), [(X2, 4), (X4, 6), (X5, 0)], 4)
    for y in (76, 92, 108, 124):
        middle(c, [(0, y - 6), (13, y), (13, y + 3), (0, y - 2)], X3)
    both_skin(c, [(m - 14, 38), (m - 28, 24), (m - 24, 4), (m - 16, 18), (m - 6, 30)], [(X3, 3), (X5, 0)], 4)
    both_eyes(c, m - 11, 50, 5.5)
    return c


def matriarch():
    c = canvas(380, 440)
    m = 190
    for points in ([(140, 130), (72, 84), (52, 30)], [(120, 168), (44, 150), (10, 108)], [(120, 236), (40, 262), (14, 322)], [(140, 290), (84, 348), (70, 420)]):
        both_leg(c, points, 13)
        for side in (1, -1):
            x, y = points[1]
            c.circle(x if side < 0 else c.w - x, y, 10, X0)
            c.circle(x if side < 0 else c.w - x, y, 6, W2)
    # Three sacks with eggs. Each is a part of its own.
    def sack(x, y, rx, ry, color, bright):
        skin(c, [(x + math.cos(i * math.tau / 12) * rx, y + math.sin(i * math.tau / 12) * ry) for i in range(12)], [(X1, 3), (W1, 5), (W2, 8), (W3, 0)], 5)
        for i, (px, py) in enumerate(around(x, y, 0.52, 6, 0.4) + [(x, y)]):
            px, py = x + (px - x) * rx, y + (py - y) * ry
            r = min(rx, ry) * 0.2
            c.circle(px, py, r + 2.5, W1)
            c.circle(px, py, r, color)
            c.circle(px, py, r * 0.5, bright)
        for turn in (0.5, 1.6, 2.7):
            a = (x + math.cos(turn) * rx * 0.86, y + math.sin(turn) * ry * 0.86)
            b = (x + math.cos(turn + 1.2) * rx * 0.86, y + math.sin(turn + 1.2) * ry * 0.86)
            c.line(a, b, 2.4, W1)
    sack(m, 350, 60, 78, F1, WARM)
    sack(94, 222, 48, 58, X5, PALE)
    sack(c.w - 94, 222, 48, 58, BONE1, WHITE)
    # The body holds them
    skin(c, mirrored(c, [(0, 110), (50, 124), (70, 170), (58, 230), (64, 276), (36, 312), (0, 322)]), [(X1, 5), (X2, 9), (X3, 13), (X4, 0)], 7)
    for y, half in ((186, 54), (216, 46), (246, 46), (276, 42)):
        middle(c, [(0, y - 20), (half * 0.6, y - 12), (half, y + 2), (half - 4, y + 9), (half * 0.6, y), (0, y - 9)], X2)
        middle(c, [(0, y - 20), (half * 0.6, y - 12), (half, y + 2), (half, y + 4), (half * 0.6, y - 9), (0, y - 16)], X5)
    # A crown of horns
    for points in ([(150, 92), (122, 70), (112, 28), (128, 48), (164, 74)], [(166, 78), (148, 48), (152, 6), (162, 34), (180, 66)]):
        both_skin(c, points, [(BONE1, 5), (BONE2, 0)], 5)
    skin(c, mirrored(c, [(0, 58), (28, 64), (50, 92), (46, 132), (24, 158), (0, 164)]), [(X2, 5), (X3, 10), (X4, 0)], 6)
    middle(c, [(0, 66), (7, 76), (8, 110), (0, 118)], X5)
    # Jaws that open to the sides
    both_skin(c, [(166, 74), (154, 58), (166, 40), (168, 54), (180, 66)], [(F0, 3), (W2, 0)], 4)
    both_eyes(c, 162, 98, 9)
    both_eyes(c, 153, 116, 6.5)
    both_eyes(c, 174, 84, 5.5)
    middle(c, [(0, 122), (15, 128), (12, 148), (0, 154)], X0)
    middle(c, [(0, 126), (10, 131), (8, 145), (0, 149)], F0)
    middle(c, [(0, 131), (4, 134), (4, 142), (0, 144)], F2)
    return c


# =========================
# 2B, THE DROWNED FLEET
# =========================


def glow_window(c, x, y, w=5, h=4):
    c.rect(x - 1, y - 1, w + 2, h + 2, BLACK)
    c.rect(x, y, w, h, H2)
    c.rect(x + 1, y + 1, max(w - 3, 1), max(h - 2, 1), H3)


def barnacles(c, spots):
    for x, y, r in spots:
        on_hull(c, lambda p: [p.circle(x, y, r, Q1), p.circle(x, y, r * 0.75, Q5), p.circle(x, y, r * 0.36, Q1)])


def wisp():
    c = canvas(48, 72)
    # Its light flows behind it
    for half, end, color in ((15, 70, H1), (10, 60, H2), (5, 48, H3)):
        skin_points = [(0, 12), (half, 20), (half * 0.9, 34), (half * 0.35, end - 14), (0, end)]
        middle(c, skin_points, color)
    both(c, [(12, 34), (4, 46), (6, 58), (10, 50), (17, 44)], H1)
    # An old ship's lamp around it
    for x in (9, 24, 39):
        c.rect(x - 2.5, 13, 5, 25, BLACK)
        c.rect(x - 1, 14, 2, 23, Q4)
    plate(c, mirrored(c, [(0, 1), (8, 5), (18, 14), (18, 18), (0, 18)]), Q3, Q5, None, 2.6)
    plate(c, mirrored(c, [(0, 35), (17, 35), (13, 42), (0, 43)]), Q3, None, Q2, 2.6)
    eye(c, 24, 26, 6)
    return c


def hollow():
    c = canvas(120, 176)
    # Its left side is gone, and one sees the beams and the light between them
    c.poly([(26, 70), (58, 62), (58, 146), (32, 138)], H1)
    c.poly([(38, 78), (58, 72), (58, 136), (42, 130)], H2)
    for i, y in enumerate((66, 82, 98, 114, 130, 146)):
        out = (28, 17, 12, 16, 22, 34)[i]
        for width, color in ((7, BLACK), (3.4, Q4)):
            c.line((62, y - 6), (out + 8, y - 3), width, color)
            c.line((out + 8, y - 3), (out, y + 9), width, color)
    hull = [(60, 4), (72, 22), (80, 50), (98, 72), (104, 108), (98, 144), (82, 162), (54, 162), (58, 140), (50, 128), (57, 112), (51, 96), (58, 80), (50, 62), (42, 48), (48, 22)]
    plate(c, hull, Q3, Q5, Q2, 4)
    plate(c, [(64, 60), (80, 70), (88, 92), (86, 128), (76, 146), (66, 146)], Q4, Q5, Q2, 3)
    on_hull(c, lambda p: p.poly([(70, 98), (108, 90), (108, 116), (72, 124)], U2))
    on_hull(c, lambda p: p.poly([(70, 98), (108, 90), (108, 93), (70, 101)], U4))
    on_hull(c, lambda p: p.poly([(40, 40), (60, 34), (62, 48), (44, 58)], U2))
    # A crack that lets the light out
    for width, color in ((6, BLACK), (3.4, H2), (1.4, H3)):
        for a, b in (((72, 24), (64, 36)), ((64, 36), (71, 46)), ((71, 46), (66, 58))):
            c.line(a, b, width, color)
    barnacles(c, ((92, 82, 4), (96, 88, 3), (90, 134, 4), (84, 140, 3), (54, 154, 3)))
    glow_window(c, 71, 78)
    glow_window(c, 71, 130)
    c.rect(75, 106, 10, 3, BLACK)
    eye(c, 60, 22, 5)
    engine(c, 72, 160, 22, 12)
    c.rect(65, 167, 14, 3, H2)
    return c


def lamplighter():
    c = canvas(130, 200)
    # The boom with the lamp
    for a, b in (((65, 100), (65, 40)), ((50, 104), (62, 60)), ((80, 104), (68, 60))):
        c.line(a, b, 9, BLACK)
        c.line(a, b, 4.4, Q4)
    for y in (70, 84):
        c.rect(54, y, 22, 6, BLACK)
        c.rect(55, y + 1.5, 20, 2.6, U3)
    c.poly(around(65, 25, 25, 8, math.pi / 8), BLACK)
    c.poly(around(65, 25, 21, 8, math.pi / 8), Q3)
    c.poly(around(65, 25, 17, 8, math.pi / 8), H1)
    c.circle(65, 25, 13, H2)
    c.circle(65, 25, 8, H3)
    c.circle(63, 23, 4, WHITE)
    for i in range(4):
        x, y = around(65, 25, 20, 8, 0)[i * 2]
        c.line((65 + (x - 65) * 0.75, 25 + (y - 25) * 0.75), (65 + (x - 65) * 1.12, 25 + (y - 25) * 1.12), 5, BLACK)
    # A bent hood behind it
    plate(c, mirrored(c, [(0, 46), (18, 44), (27, 34), (31, 38), (22, 52), (0, 56)]), U2, U4, None, 3)
    outlined(c, [(0, 92), (22, 98), (40, 116), (46, 142), (36, 172), (22, 188), (0, 188)], Q3, Q5, Q2, 4)
    outlined(c, [(0, 106), (14, 110), (24, 128), (22, 164), (12, 178), (0, 178)], Q4, Q5, Q2, 3)
    on_hull(c, lambda p: p.poly([(84, 118), (116, 132), (112, 156), (86, 150)], U2))
    on_hull(c, lambda p: p.poly([(84, 118), (116, 132), (115, 136), (84, 122)], U4))
    # Drums with the cable for the boom
    for x in (32, 98):
        c.circle(x, 146, 11, BLACK)
        c.circle(x, 146, 8, L1)
        c.circle(x, 146, 5, Q1)
    barnacles(c, ((28, 128, 4), (34, 123, 3), (42, 170, 4), (88, 172, 3)))
    for y in (132, 142, 152):
        glow_window(c, 56, y, 4, 3)
        glow_window(c, 70, y, 4, 3)
    eye(c, 65, 118, 6)
    engine(c, 52, 186, 16)
    engine(c, 78, 186, 16)
    return c


def bell():
    c = canvas(170, 190)
    m = 85
    # Chains that once held it
    for side in (1, -1):
        for i in range(6):
            x, y = m + side * (20 + i * 10), 30 - i * 3 + (i * i) * 0.9
            c.circle(x, y, 6, BLACK)
            c.circle(x, y, 3.8, Q5 if i % 2 else Q4)
            c.circle(x, y, 1.8, BLACK)
    c.circle(m, 18, 16, BLACK)
    c.circle(m, 18, 12.5, U3)
    c.circle(m, 18, 6.5, BLACK)
    # What it rings with, and the light inside
    c.rect(m - 5, 140, 10, 26, BLACK)
    c.rect(m - 2, 140, 4, 26, U4)
    c.circle(m, 170, 17, BLACK)
    c.circle(m, 170, 13.5, U2)
    c.circle(m - 3, 167, 7, U4)
    plate(c, mirrored(c, [(0, 28), (24, 32), (40, 50), (46, 82), (52, 116), (72, 138), (72, 150), (0, 150)]), U2, U4, U1, 5)
    middle(c, [(0, 136), (62, 136), (68, 144), (0, 144)], H1)
    middle(c, [(0, 137), (48, 137), (52, 142), (0, 142)], H2)
    # Old bronze that has turned green-gray
    on_hull(c, lambda p: p.poly([(m - 38, 48), (m - 20, 40), (m - 26, 78), (m - 34, 132), (m - 58, 132), (m - 46, 90)], Q4))
    on_hull(c, lambda p: p.poly([(m - 34, 50), (m - 27, 46), (m - 34, 84), (m - 42, 128), (m - 48, 128), (m - 40, 88)], Q5))
    on_hull(c, lambda p: p.poly([(m + 24, 88), (m + 60, 100), (m + 70, 134), (m + 34, 132)], Q3))
    for y, half in ((62, 41), (112, 52)):
        middle(c, [(0, y), (half - 1, y), (half, y + 7), (0, y + 7)], BLACK)
        middle(c, [(0, y + 2), (half - 3, y + 2), (half - 2, y + 5), (0, y + 5)], U3)
    # A crack with light in it, and a face that one only sees when one looks twice
    for width, color in ((7, BLACK), (4, H2), (1.6, H3)):
        for a, b in (((m + 34, 134), (m + 24, 118)), ((m + 24, 118), (m + 33, 104)), ((m + 33, 104), (m + 22, 90)), ((m + 22, 90), (m + 28, 76))):
            c.line(a, b, width, color)
    both_eyes(c, m - 15, 87, 8)
    barnacles(c, ((m - 50, 128, 5), (m - 42, 122, 3.5), (m + 46, 122, 4), (m - 12, 46, 3.5), (m - 5, 42, 3)))
    return c


def anchor_picture():
    """Also alone, for the moment when it is thrown."""
    c = canvas(150, 120)
    m = 75
    for width, color in ((19, BLACK), (12, K1), (4, K3)):
        way = [(m - math.cos(a) * 56, 28 + math.sin(a) * 56 * 0.86) for a in [i * math.pi / 14 for i in range(15)]]
        # Points up, so the arms reach to the front
        way = [(x, 92 - y) for x, y in way]
        for a, b in zip(way, way[1:]):
            c.line(a, b, width, color)
    both(c, [(4, 76), (6, 40), (34, 62), (24, 66), (24, 78)], BLACK)
    both(c, [(9, 70), (10, 50), (27, 63), (20, 64), (19, 72)], K2)
    c.rect(m - 9, 12, 18, 88, BLACK)
    c.rect(m - 5, 14, 10, 84, K1)
    c.rect(m - 5, 14, 3, 84, K3)
    c.rect(m - 28, 78, 56, 12, BLACK)
    c.rect(m - 25, 81, 50, 6, U3)
    c.circle(m, 104, 14, BLACK)
    c.circle(m, 104, 10.5, K2)
    c.circle(m, 104, 5, BLACK)
    return c


def drifter(has_anchor=True):
    """The ship with the anchor."""
    c = canvas(190, 310)
    m = 95
    hull = [(0, 78), (30, 84), (58, 106), (74, 146), (76, 216), (62, 264), (44, 292), (0, 292)]
    outlined(c, hull, Q3, Q5, Q2, 5)
    # Broken deck, with the light below
    both_plate(c, [(26, 150), (44, 140), (48, 232), (34, 248), (26, 226)], Q4, Q5, Q2, 3)
    on_hull(c, lambda p: p.poly([(20, 190), (62, 178), (62, 214), (20, 226)], U2))
    on_hull(c, lambda p: p.poly([(20, 190), (62, 178), (62, 182), (20, 194)], U4))
    on_hull(c, lambda p: p.poly([(130, 236), (170, 226), (166, 262), (132, 268)], U2))
    middle(c, [(0, 142), (34, 150), (38, 178), (32, 232), (0, 240)], BLACK)
    middle(c, [(0, 147), (29, 154), (33, 178), (28, 228), (0, 235)], Q1)
    # The drum with the chain
    c.circle(m, 190, 31, BLACK)
    for r, color in ((27, L1), (24, BLACK), (22, K1), (18, BLACK), (16, K2), (12, BLACK), (9, H1), (6, H2), (3, H3)):
        c.circle(m, 190, r, color)
    for x, y in around(m, 190, 20, 12):
        c.circle(x, y, 2.4, K3)
    for y in range(156, 90, -9):
        c.circle(m, y, 6.5, BLACK)
        c.circle(m, y, 4.4, K2 if (y // 9) % 2 else K3)
        c.circle(m, y, 2, BLACK)
    # A bridge without anybody
    plate(c, block(m - 26, 246, 52, 26, 8), Q4, Q5, Q2, 3)
    for x in (75, 85, 100, 110):
        glow_window(c, x, 255, 5, 6)
    # Jaws in front that hold the anchor
    both_plate(c, [(54, 104), (64, 72), (78, 66), (84, 84), (80, 108)], Q4, Q5, Q2, 4)
    if has_anchor:
        c.paste(anchor_picture(), m - 75, 2)
    both_eyes(c, 48, 126, 7)
    barnacles(c, ((30, 146, 5), (24, 154, 4), (34, 256, 5), (42, 266, 4), (158, 160, 5), (164, 170, 4), (152, 208, 4)))
    engine(c, 68, 290, 24, 16)
    engine(c, 122, 290, 24, 16)
    return c


def ferryman():
    c = canvas(250, 540)
    m = 125
    # Oars, which are the beams of other ships
    for i, y in enumerate((178, 224, 270, 316, 362, 408)):
        for side in (1, -1):
            lift = (-14, 6, 22, 10, -8, -18)[i] + (6 if side > 0 else 0)
            end = (m + side * 112, y + 46 + lift)
            for width, color in ((9, BLACK), (4.4, Q4)):
                c.line((m + side * 40, y), end, width, color)
            dx, dy = end[0] - m - side * 40, end[1] - y
            d = math.hypot(dx, dy)
            dx, dy = dx / d, dy / d
            blade = [(end[0] - dx * 26 - dy * 3, end[1] - dy * 26 + dx * 3), (end[0] - dy * 9, end[1] + dx * 9), (end[0] + dx * 10, end[1] + dy * 10),
                     (end[0] + dy * 9, end[1] - dx * 9), (end[0] - dx * 26 + dy * 3, end[1] - dy * 26 - dx * 3)]
            c.poly(blade, BLACK)
            cx, cy = sum(x for x, _ in blade) / 5, sum(y for _, y in blade) / 5
            c.poly([(cx + (x - cx) * 0.62, cy + (y - cy) * 0.62) for x, y in blade], U3)
    # A long boat
    outlined(c, [(0, 52), (10, 66), (22, 110), (42, 158), (52, 220), (54, 330), (46, 420), (30, 480), (12, 516), (0, 526)], Q2, Q4, Q1, 6)
    outlined(c, [(0, 100), (14, 128), (32, 172), (41, 226), (42, 326), (35, 408), (22, 462), (0, 486)], Q1, None, None, 3)
    both_seams(c, [((m - 48, 214), (m - 38, 214)), ((m - 52, 268), (m - 41, 268)), ((m - 52, 322), (m - 41, 322)), ((m - 48, 376), (m - 38, 376))], BLACK, 3)
    # Its cargo: what is left of others, one of them a ship of the players
    interceptor = [(0, 0), (10, 26), (22, 48), (34, 60), (30, 82), (0, 86)]
    plate(c, [(m - 6 + x, 176 + y) for x, y in interceptor] + [(m - 6 - x, 176 + y) for x, y in interceptor[::-1] if x], Y2, K1, None, 3)
    c.poly([(m - 6, 186), (m - 1, 204), (m - 6, 214), (m - 11, 204)], H1)
    c.line((m - 26, 238), (m + 8, 222), 3, BLACK)
    c.line((m - 18, 250), (m - 4, 236), 3, BLACK)
    plate(c, [(m - 30, 280), (m + 12, 262), (m + 34, 300), (m + 22, 334), (m - 20, 338), (m - 36, 312)], D3, L1, D1, 4)
    c.circle(m + 2, 304, 13, BLACK)
    c.circle(m + 2, 304, 9, D1)
    plate(c, [(m - 26, 350), (m + 26, 342), (m + 32, 384), (m + 6, 414), (m - 24, 402)], U2, U4, U1, 4)
    grate(c, m - 12, 360, 28, 26, D1, 6)
    for a, b in (((m - 40, 256), (m + 40, 276)), ((m + 42, 330), (m - 41, 350)), ((m - 38, 392), (m + 36, 404))):
        c.line(a, b, 6, BLACK)
        c.line(a, b, 2.6, Q5)
    # Small lights that came with them
    for x, y, r in ((m - 30, 268, 5), (m + 26, 346, 6), (m - 24, 420, 5), (m + 24, 232, 5), (m + 8, 440, 4)):
        c.circle(x, y, r, H1)
        c.circle(x, y, r * 0.66, H2)
        c.circle(x, y, r * 0.3, H3)
    # The one who steers
    plate(c, mirrored(c, [(0, 432), (16, 440), (24, 466), (16, 492), (0, 500)]), Q3, Q5, Q1, 4)
    middle(c, [(0, 442), (10, 450), (11, 466), (0, 472)], BLACK)
    both_eyes(c, m - 5, 459, 4.4)
    # The bow, bent, with a lamp
    way = [(m, 112), (m + 2, 76), (m - 2, 48), (m - 14, 30), (m - 26, 34)]
    tube(c, way, 13, 7, ((BLACK, 1.0), (Q4, 0.62), (Q5, 0.26)))
    x, y = m - 28, 44
    c.poly(around(x, y, 19, 8, math.pi / 8), BLACK)
    c.poly(around(x, y, 15.5, 8, math.pi / 8), H1)
    c.circle(x, y, 11.5, H2)
    c.circle(x, y, 7, H3)
    c.circle(x - 1, y - 1, 3.4, WHITE)
    c.line((x, y - 16), (x, y + 16), 2.4, BLACK)
    barnacles(c, ((m - 45, 300, 5), (m - 46, 312, 4), (m + 47, 250, 5), (m + 45, 240, 3.6), (m + 38, 420, 4), (m - 34, 440, 4)))
    engine(c, m - 12, 512, 16, 16)
    engine(c, m + 12, 512, 16, 16)
    return c


# =========================
# 2C, THE LONG WINTER
# =========================


def splinter():
    c = canvas(36, 76)
    both_gem(c, [(10, 34), (3, 48), (8, 62), (14, 54)], (9, 50), outline=2.6)
    gem(c, [(18, 2), (25, 24), (26, 46), (18, 74), (10, 46), (11, 24)], (19, 34), outline=3, edge=I6)
    c.circle(18, 42, 4.6, BLACK)
    c.circle(18, 42, 3.4, F1)
    c.circle(18, 42, 1.7, PALE)
    return c


def prism():
    c = canvas(130, 126)
    # Arms that hold the glass
    both_gem(c, [(30, 70), (6, 86), (4, 108), (18, 120), (28, 100)], (18, 98), (I1, I2, I2, I3), 3.4)
    gem(c, [(65, 4), (112, 88), (92, 104), (38, 104), (18, 88)], (65, 66), outline=5, edge=I6)
    gem(c, [(65, 34), (88, 82), (42, 82)], (65, 66), (I2, I3, I5, I6), 2.4)
    # Light comes in white below and leaves in three colors
    c.line((65, 104), (65, 66), 4, WHITE)
    for x, color in ((44, F2), (65, PALE), (86, H2)):
        c.line((65, 66), (x, 36 if x == 65 else 46), 4, color)
    eye(c, 65, 67, 8)
    both_rect(c, 40, 102, 14, 12, BLACK)
    both_rect(c, 42, 102, 10, 8, I2)
    both_rect(c, 43, 108, 8, 4, H2)
    return c


def rime():
    c = canvas(150, 190)
    m = 75
    # Tanks with cold water on both sides
    for y in (76, 112):
        both_rect(c, 14, y, 28, 32, BLACK)
        both_rect(c, 17, y + 3, 22, 26, I2)
        both_rect(c, 17, y + 3, 7, 26, I4)
        both_rect(c, 14, y + 13, 28, 5, BLACK)
    outlined(c, [(0, 12), (12, 20), (22, 48), (36, 66), (38, 142), (24, 158), (0, 158)], D4, L2, D2, 4)
    outlined(c, [(0, 30), (8, 38), (16, 66), (18, 140), (0, 146)], I2, I4, I1, 3)
    # Ice has grown over half of it
    gem(c, [(m - 38, 60), (m - 22, 40), (m - 8, 62), (m - 14, 92), (m - 34, 88)], (m - 22, 66), outline=3)
    gem(c, [(m + 16, 92), (m + 36, 84), (m + 44, 112), (m + 28, 132), (m + 12, 116)], (m + 28, 106), outline=3)
    gem(c, [(m - 12, 4), (m + 2, 16), (m, 34), (m - 16, 30)], (m - 6, 20), outline=3)
    # Nozzles that make the wall behind it
    for x, tall in ((30, 24), (52, 30), (75, 32), (98, 30), (120, 24)):
        c.poly([(x - 7, 152), (x + 7, 152), (x + 10, 154 + tall), (x - 10, 154 + tall)], BLACK)
        c.poly([(x - 4, 152), (x + 4, 152), (x + 6, 151 + tall), (x - 6, 151 + tall)], I3)
        c.rect(x - 6, 146 + tall, 12, 5, I6)
    c.rect(24, 146, 102, 9, BLACK)
    c.rect(27, 148, 96, 4, L2)
    eye(c, m + 2, 58, 7)
    for y in (76, 90, 104):
        c.rect(m - 6, y, 14, 5, BLACK)
        c.rect(m - 4, y + 1, 10, 3, H2)
    return c


def halo():
    c = canvas(210, 210)
    m = 105
    for radius, color in ((66, BLACK), (61, I2), (56, I3), (51, BLACK)):
        c.poly(around(m, m, radius, 40), color)
    c.poly(around(m, m, 47, 40), 0)
    # Clear in the middle: the beams come from there
    hole = [bytearray(row) for row in c.rows]
    f = getattr(c, "f", 1)
    for y in range(c.h * f):
        for x in range(c.w * f):
            if math.hypot(x / f - m, y / f - m) < 48:
                hole[y][x] = 0
    c.rows = hole
    for i in range(8):
        angle = i * math.tau / 8
        big = i % 2 == 0
        def at(r, side):
            return m + math.sin(angle) * r + math.cos(angle) * side, m - math.cos(angle) * r + math.sin(angle) * side
        long = 100 if big else 84
        gem(c, [at(long, 0), at(68, 15 if big else 11), at(48, 9), at(40, 0), at(48, -9), at(68, -15 if big else -11)], at(66, 1), outline=3.6, edge=I6 if big else None)
        if big:
            x, y = at(53, 0)
            c.circle(x, y, 5, F1)
            c.circle(x, y, 2.6, PALE)
            c.line(at(20, 0), at(42, 0), 5, I3)
            c.line(at(20, 0), at(42, 0), 2, I6)
    gem(c, around(m, m, 24, 6, math.pi / 6), (m - 2, m - 3), outline=4, edge=I6)
    eye(c, m, m, 11)
    return c


def glacier():
    c = canvas(250, 280)
    m = 125
    # A ship that has been in there for a very long time
    ice = [(118, 6), (164, 28), (206, 66), (238, 118), (232, 176), (208, 226), (160, 262), (104, 274), (56, 250), (22, 204), (10, 144), (30, 88), (66, 40)]
    gem(c, ice, (122, 118), (I1, I2, I3, I4, I5), 6)
    # Seams along which it breaks
    pieces = (
        ([(118, 6), (164, 28), (150, 70), (112, 74), (88, 26)], (126, 44)), ([(164, 28), (206, 66), (184, 104), (150, 70)], (178, 66)),
        ([(206, 66), (238, 118), (232, 150), (190, 142), (184, 104)], (212, 114)), ([(232, 150), (232, 176), (208, 226), (174, 196), (190, 142)], (208, 180)),
        ([(66, 40), (88, 26), (112, 74), (78, 104), (48, 64)], (80, 62)), ([(48, 64), (78, 104), (60, 146), (14, 130), (30, 88)], (44, 108)),
        ([(14, 130), (60, 146), (72, 196), (32, 220), (22, 204), (10, 144)], (38, 176)))
    for points, spot in pieces:
        gem(c, points, spot, (I2, I3, I3, I4, I5), 3.4)
    dark = [(0, 86), (12, 98), (22, 130), (40, 152), (40, 200), (24, 236), (0, 240)]
    c.poly([(m + 4 + x, y) for x, y in dark] + [(m + 4 - x, y) for x, y in dark[::-1]], BLACK)
    c.poly([(m + 4 + x * 0.88, 88 + (y - 88) * 0.97) for x, y in dark] + [(m + 4 - x * 0.88, 88 + (y - 88) * 0.97) for x, y in dark[::-1]], I1)
    c.poly([(m + 4 + x * 0.5, 104 + (y - 88) * 0.8) for x, y in dark] + [(m + 4 - x * 0.5, 104 + (y - 88) * 0.8) for x, y in dark[::-1]], I2)
    for y in (158, 172, 186, 200):
        c.rect(m - 10, y, 28, 5, I1)
    c.rect(m - 26, 162, 9, 30, BLACK)
    c.rect(m + 25, 162, 9, 30, BLACK)
    eye(c, m + 4, 126, 9)
    # Light on the surface
    for a, b in (((104, 84), (92, 128)), ((112, 88), (104, 116)), ((162, 118), (172, 156)), ((150, 214), (136, 240)), ((40, 100), (34, 120)), ((112, 20), (134, 24)), ((196, 78), (210, 98))):
        c.line(a, b, 4, I6)
    engine(c, 92, 262, 22, 14)
    engine(c, 150, 260, 22, 14)
    return c


def winter_queen():
    c = canvas(380, 420)
    x0, y0 = 190, 214
    # Six spires, each is a part of its own
    for i, (long, wide) in enumerate(((204, 34), (168, 30), (164, 30), (192, 32), (164, 30), (168, 30))):
        angle = i * math.tau / 6
        def at(r, side):
            return x0 + math.sin(angle) * r + math.cos(angle) * side, y0 - math.cos(angle) * r + math.sin(angle) * side
        # Smaller ones at the sides
        for side, share in ((1, 0.62), (-1, 0.7)):
            gem(c, [at(long * share, side * wide * 1.25), at(long * 0.42, side * wide * 1.35), at(58, side * wide * 0.7), at(66, side * wide * 0.1)], at(long * 0.45, side * wide * 0.9), (I1, I2, I2, I3, I4), 4)
        gem(c, [at(long, 0), at(long * 0.62, wide * 0.72), at(74, wide * 0.8), at(54, 0), at(74, -wide * 0.8), at(long * 0.62, -wide * 0.72)], at(long * 0.6, 2), outline=5, edge=I6)
        x, y = at(92, 0)
        c.circle(x, y, 8, BLACK)
        c.circle(x, y, 6, H1)
        c.circle(x, y, 3.4, H3)
    # The heart
    gem(c, around(x0, y0, 78, 12, math.pi / 12), (x0 - 4, y0 - 6), (I1, I2, I3, I4), 6)
    gem(c, around(x0, y0, 56, 6, 0), (x0 - 3, y0 - 5), (I2, I3, I4, I5, I6), 4, edge=I6)
    c.circle(x0, y0, 30, BLACK)
    for r, color in ((26, F0), (20, F1), (13, F2), (6, PALE)):
        c.poly(around(x0, y0, r, 6, 0), color)
    for x, y in around(x0, y0, 66, 6, math.pi / 6):
        c.circle(x, y, 4, I6)
    return c


# =========================
# 3A, THE CROWN
# =========================


def gold_line(c, points, width=3):
    for a, b in zip(points, points[1:]):
        c.line(a, b, width + 2.4, GOLD0)
        c.line(a, b, width - 0.6, GOLD)


def both_gold(c, points, width=3):
    gold_line(c, points, width)
    gold_line(c, [(c.w - x, y) for x, y in points], width)


def squire():
    c = canvas(62, 70)
    both_plate(c, [(20, 24), (6, 34), (2, 56), (12, 62), (22, 48)], J3, None, J1, 3)
    both(c, [(8, 38), (12, 36), (10, 56), (6, 54)], R2)
    outlined(c, [(0, 2), (6, 14), (11, 36), (8, 60), (0, 62)], D3, L1, D1, 3)
    middle(c, [(0, 30), (5, 34), (5, 54), (0, 56)], R2)
    gold_line(c, [(31, 33), (31, 53)], 2.6)
    eye(c, 31, 20, 4.6)
    both_rect(c, 24, 60, 6, 7, HOT)
    return c


def pikeman():
    c = canvas(110, 250)
    m = 55
    # The pike
    for y in (56, 78, 100):
        middle(c, [(0, y), (9, y), (9, y + 8), (0, y + 8)], BLACK)
        middle(c, [(0, y + 2), (7, y + 2), (7, y + 5), (0, y + 5)], GOLD)
    middle(c, [(0, 26), (5, 30), (6, 150), (0, 150)], BLACK)
    middle(c, [(0, 28), (3, 32), (3, 150), (0, 150)], J2)
    plate(c, mirrored(c, [(0, 1), (7, 20), (11, 40), (4, 52), (0, 54)]), K2, K3, None, 3)
    middle(c, [(0, 8), (2.4, 22), (3, 44), (0, 46)], HOT)
    middle(c, [(0, 14), (1.2, 24), (1.2, 40), (0, 42)], PALE)
    # Shoulders of ivory
    outlined(c, [(0, 128), (22, 136), (32, 166), (28, 212), (16, 234), (0, 234)], D3, L1, D1, 4)
    both_plate(c, [(38, 122), (18, 130), (4, 156), (6, 196), (20, 190), (26, 158), (40, 142)], J3, None, J1, 4)
    both_gold(c, [(33, 131), (18, 140), (10, 160), (11, 184)], 2.8)
    middle(c, [(0, 162), (13, 168), (13, 216), (0, 226)], R1)
    middle(c, [(0, 166), (9, 171), (9, 212), (0, 220)], R2)
    for y in (180, 192, 204):
        c.poly([(m, y - 5), (m + 5, y), (m, y + 5), (m - 5, y)], GOLD)
    eye(c, m, 147, 7)
    engine(c, 44, 232, 15)
    engine(c, 66, 232, 15)
    return c


def herald():
    c = canvas(204, 190)
    m = 102
    # Two banners, which are also its antennas
    for side in (1, -1):
        def x(value):
            return m + side * value
        top, bottom = [(x(24), 62), (x(54), 48), (x(88), 40)], [(x(90), 116), (x(78), 130), (x(68), 116), (x(56), 134), (x(44), 122), (x(32), 136), (x(24), 124)]
        plate(c, top + bottom, R2, None, R1, 4)
        for a, b in (((x(42), 58), (x(42), 118)), ((x(66), 48), (x(66), 114))):
            on_hull(c, lambda p: p.line(a, b, 5, R1))
        gold_line(c, [(x(84), 48), (x(84), 114), (x(77), 122), (x(68), 109), (x(56), 126), (x(44), 114), (x(33), 127)], 2.6)
        # The sign of the crown
        px, py = x(54), 82
        c.poly([(px - 13, py + 10), (px - 15, py - 9), (px - 6, py), (px, py - 13), (px + 6, py), (px + 15, py - 9), (px + 13, py + 10)], GOLD0)
        c.poly([(px - 11, py + 8), (px - 12, py - 4), (px - 5, py + 3), (px, py - 8), (px + 5, py + 3), (px + 12, py - 4), (px + 11, py + 8)], GOLD)
        c.line((x(14), 66), (x(92), 34), 8, BLACK)
        c.line((x(14), 66), (x(92), 34), 4, GOLD)
        c.circle(x(92), 34, 6, BLACK)
        c.circle(x(92), 34, 4, GOLD)
    outlined(c, [(0, 26), (12, 40), (22, 74), (26, 124), (18, 168), (0, 172)], D3, L1, D1, 4)
    outlined(c, [(0, 78), (12, 84), (15, 124), (10, 156), (0, 160)], J3, None, J1, 3)
    # Its horn
    plate(c, mirrored(c, [(0, 3), (19, 2), (14, 14), (7, 26), (6, 52), (0, 52)]), GOLD, PALE, GOLD0, 3.4)
    middle(c, [(0, 5), (13, 5), (10, 10), (0, 10)], BLACK)
    middle(c, [(0, 6), (8, 6), (6, 9), (0, 9)], HOT)
    eye(c, m, 66, 7)
    for y in (100, 116, 132):
        middle(c, [(0, y), (7, y), (7, y + 4), (0, y + 4)], R2)
    engine(c, m - 10, 170, 15)
    engine(c, m + 10, 170, 15)
    return c


def organ():
    c = canvas(200, 220)
    m = 100
    outlined(c, [(0, 104), (70, 104), (88, 122), (88, 164), (66, 192), (40, 204), (0, 204)], D3, L1, D1, 5)
    # Nine pipes, the longest in the middle
    for i in range(-4, 5):
        x, top = m + i * 19, 8 + abs(i) * 14
        c.rect(x - 9, top, 18, 130 - top, BLACK)
        c.rect(x - 6, top + 3, 12, 124 - top, J2 if i % 2 else GOLD)
        c.rect(x - 6, top + 3, 4, 124 - top, J3 if i % 2 else PALE)
        c.rect(x + 3, top + 3, 3, 124 - top, J1 if i % 2 else GOLD0)
        c.rect(x - 7, top, 14, 9, BLACK)
        c.rect(x - 4, top + 2, 8, 5, HOT if i % 2 == 0 else R2)
        # The mouth of the pipe
        c.poly([(x - 5, 104), (x + 5, 104), (x, 92)], BLACK)
    plate(c, mirrored(c, [(0, 116), (92, 116), (96, 124), (92, 134), (0, 134)]), J3, None, J1, 4)
    both_gold(c, [(12, 125), (m, 125)], 2.6)
    # Below are the keys and what moves the air
    for i in range(-6, 7):
        c.rect(m + i * 9 - 4, 140, 8, 14, BLACK)
        c.rect(m + i * 9 - 3, 140, 6, 12, J3 if i % 3 else R2)
    outlined(c, [(0, 160), (34, 160), (42, 172), (34, 192), (0, 196)], R1, R3, None, 3)
    eye(c, m, 177, 9)
    both_rect(c, 26, 160, 24, 8, BLACK)
    both_rect(c, 28, 162, 20, 4, GOLD)
    engine(c, m - 32, 200, 22, 14)
    engine(c, m, 202, 22, 14)
    engine(c, m + 32, 200, 22, 14)
    return c


def executioner():
    c = canvas(270, 310)
    m = 135
    # An axe with two blades
    def blade(side):
        def x(value):
            return m + side * value
        edge = smooth([(x(28), 4), (x(86), 14), (x(122), 58), (x(126), 104), (x(100), 150)], 8, True)
        back = smooth([(x(100), 150), (x(76), 112), (x(48), 96), (x(20), 92)], 8, True)[1:]
        plate(c, edge + back + [(x(16), 46), (x(24), 26)], K1, None, None, 5)
        inner = [(m + (px - m) * 0.86 + side * 2, 60 + (py - 60) * 0.84) for px, py in edge]
        for i, (a, b) in enumerate(zip(edge, edge[1:])):
            c.poly([a, b, inner[i + 1], inner[i]], K3)
        for a, b in zip(edge, edge[1:]):
            c.line(a, b, 5, BLACK)
        for a, b in zip(inner, inner[1:]):
            c.line(a, b, 2, D1)
        # What glows before it strikes
        for a, b in (((x(34), 40), (x(78), 56)), ((x(78), 56), (x(92), 92)), ((x(34), 66), (x(64), 76))):
            c.line(a, b, 7, BLACK)
            c.line(a, b, 3.6, R3)
            c.line(a, b, 1.4, WARM)
    blade(1)
    blade(-1)
    # The body wears a hood
    outlined(c, [(0, 92), (30, 108), (54, 150), (60, 214), (44, 264), (24, 290), (0, 290)], D2, L1, D1, 5)
    both_plate(c, [(m - 22, 140), (m - 46, 156), (m - 54, 212), (m - 40, 254), (m - 26, 232), (m - 24, 180)], J3, None, J1, 4)
    both_gold(c, [(m - 39, 162), (m - 46, 210), (m - 37, 242)], 2.8)
    plate(c, mirrored(c, [(0, 78), (24, 96), (30, 136), (20, 172), (0, 184)]), R1, R3, None, 5)
    plate(c, mirrored(c, [(0, 102), (13, 112), (15, 138), (0, 154)]), BLACK, None, None, 2)
    both_eyes(c, m - 6, 130, 5)
    c.rect(m - 7, 20, 14, 66, BLACK)
    c.rect(m - 4, 22, 8, 62, J2)
    c.rect(m - 4, 22, 3, 62, J3)
    plate(c, mirrored(c, [(0, 2), (8, 14), (8, 26), (0, 32)]), GOLD, PALE, GOLD0, 3)
    for y in (196, 212, 228, 244):
        middle(c, [(0, y), (14, y + 3), (14, y + 8), (0, y + 5)], BLACK)
        middle(c, [(0, y + 2), (10, y + 4), (10, y + 6), (0, y + 4)], R3)
    for x in (m - 28, m, m + 28):
        engine(c, x, 286, 20, 16)
    return c


def jewel(color, bright):
    """One of the four that fly around the Regent."""
    c = canvas(56, 62)
    gem(c, around(28, 32, 25, 6, math.pi / 6), (28, 30), (GOLD0, GOLD, GOLD, PALE), 4)
    gem(c, around(28, 32, 15, 6, math.pi / 6), (27, 29), color, 3)
    c.circle(26, 28, 4, bright)
    return c


JEWELS = {
    "Red": ((R1, R2, R3, HOT), PALE), "White": ((J1, J2, J3, WHITE), WHITE),
    "Black": ((D1, D1, D2, D4), L3), "Blue": ((make_bosses.B1, make_bosses.B1, make_bosses.B2, make_bosses.B3), WHITE),
}


def regent():
    c = canvas(360, 440)
    m = 180
    # A long cape
    plate(c, mirrored(c, [(0, 170), (70, 172), (110, 230), (138, 330), (146, 410), (120, 392), (104, 424), (78, 398), (56, 432), (28, 404), (0, 434)]), R1, None, None, 6)
    for x, top, end in ((30, 220, 396), (62, 220, 412), (92, 250, 398), (116, 300, 384)):
        for side in (1, -1):
            on_hull(c, lambda p: p.poly([(m + side * (x - 14), top), (m + side * (x - 4), top), (m + side * (x + 8), end), (m + side * (x - 14), end - 4)], R2))
    both_gold(c, [(m - 104, 236), (m - 130, 332), (m - 137, 396)], 3.4)
    # Shoulders
    both_plate(c, [(m - 44, 150), (m - 96, 160), (m - 128, 196), (m - 132, 246), (m - 104, 262), (m - 86, 224), (m - 50, 204)], J3, None, J1, 5)
    both_plate(c, [(m - 58, 162), (m - 94, 172), (m - 114, 200), (m - 114, 226), (m - 96, 200), (m - 60, 188)], J2, J3, None, 3)
    both_gold(c, [(m - 54, 157), (m - 95, 167), (m - 122, 199), (m - 125, 240)], 3)
    both_circle(c, m - 104, 236, 12, BLACK)
    both_circle(c, m - 104, 236, 9, D4)
    both_circle(c, m - 104, 236, 5, R3)
    # The body
    outlined(c, [(0, 116), (36, 126), (54, 166), (56, 262), (40, 340), (18, 372), (0, 374)], D3, L1, D1, 5)
    outlined(c, [(0, 196), (28, 204), (34, 262), (24, 324), (0, 336)], D1, L1, None, 4)
    # Its throne, with a light in it
    for r, color in ((25, BLACK), (22, GOLD0), (19, GOLD), (15, BLACK), (13, R2), (9, HOT), (4, PALE)):
        c.circle(m, 248, r, color)
    for y in (286, 300, 314):
        middle(c, [(0, y), (17, y), (15, y + 6), (0, y + 6)], BLACK)
        middle(c, [(0, y + 1), (13, y + 1), (12, y + 4), (0, y + 4)], HOT)
    # The crown is its bow
    crown = [(0, 6), (12, 44), (32, 62), (46, 24), (58, 66), (74, 76), (86, 38), (88, 100), (76, 142), (0, 152)]
    plate(c, mirrored(c, crown), GOLD, PALE, GOLD0, 6)
    middle(c, [(0, 70), (24, 82), (54, 88), (76, 100), (70, 126), (0, 136)], GOLD0)
    middle(c, [(0, 76), (24, 87), (54, 93), (70, 103), (66, 121), (0, 130)], R1)
    middle(c, [(0, 82), (22, 91), (52, 97), (64, 106), (61, 116), (0, 124)], D1)
    for x, y in ((0, 8), (46, 26), (86, 40)):
        for side in ((1, -1) if x else (1,)):
            c.circle(m + side * x, y, 8, BLACK)
            c.circle(m + side * x, y, 5.6, J3)
            c.circle(m + side * x - 1, y - 1, 2.6, WHITE)
    both_eyes(c, m - 26, 106, 8)
    gem(c, around(m, 104, 14, 4, 0), (m - 1, 101), (R1, R2, R3, HOT), 3)
    for x in (m - 24, m, m + 24):
        engine(c, x, 368, 18, 14)
    return c


# =========================
# 3B, THE ASSEMBLY
# =========================

ORANGE = (R3, HOT, PALE)


def sensor(c, x, y, r):
    c.circle(x, y, r, BLACK)
    c.circle(x, y, r * 0.8, Z1)
    c.circle(x, y, r * 0.6, R3)
    c.circle(x, y, r * 0.4, HOT)
    c.circle(x, y, r * 0.18, PALE)


def ceramic(c, points, fill=Z4, outline=4):
    plate(c, points, fill, Z5, Z3, outline)


def cell():
    c = canvas(56, 50)
    ceramic(c, around(28, 25, 24, 6, 0), Z4, 3)
    # Where the next one docks
    for i in range(6):
        x, y = around(28, 25, 19.4, 6, math.pi / 6)[i]
        c.circle(x, y, 3.2, BLACK)
        c.circle(x, y, 1.7, HOT if i == 4 else Z3)
    c.poly(around(28, 25, 13, 6, 0), BLACK)
    sensor(c, 28, 25, 11)
    return c


def cell_ring():
    """What six of them become."""
    c = canvas(170, 170)
    m = 85
    for i in range(6):
        stamp(c, cell(), *around(m, m, 48, 6, math.pi / 2)[i], i * math.tau / 6)
    for r, color in ((22, BLACK), (18, R2), (14, HOT), (9, WARM), (5, WHITE)):
        c.circle(m, m, r, color)
    for x, y in around(m, m, 26, 6, math.pi / 2):
        c.line((m + (x - m) * 0.7, m + (y - m) * 0.7), (x, y), 5, HOT)
    return c


def metronome():
    c = canvas(130, 160)
    m = 65
    ceramic(c, mirrored(c, [(0, 22), (20, 26), (54, 136), (46, 148), (0, 148)]), Z4, 5)
    plate(c, mirrored(c, [(0, 40), (11, 42), (34, 116), (0, 116)]), Z1, Z2, None, 3)
    # Marks for every step
    for i in range(6):
        y = 54 + i * 11
        half = 6 + i * 3.4
        for side in (1, -1):
            c.line((m + side * half, y), (m + side * (half + 5), y), 2.4, HOT if i == 2 else Z3)
    # The arm swings
    tip = (m + 24, 6)
    c.line((m, 114), tip, 8, BLACK)
    c.line((m, 114), tip, 4, Z5)
    px, py = m + (tip[0] - m) * 0.62, 114 + (tip[1] - 114) * 0.62
    c.poly([(px - 11, py + 2), (px + 4, py - 9), (px + 12, py - 4), (px + 2, py + 13), (px - 8, py + 12)], BLACK)
    c.poly([(px - 7, py + 3), (px + 4, py - 5), (px + 8, py - 2), (px + 1, py + 9), (px - 5, py + 9)], HOT)
    sensor(c, m, 114, 13)
    both_rect(c, 22, 126, 22, 10, BLACK)
    both_rect(c, 24, 128, 18, 6, Z2)
    both_rect(c, 26, 129, 5, 4, HOT)
    engine(c, m - 24, 147, 20)
    engine(c, m + 24, 147, 20)
    return c


def magnet():
    c = canvas(170, 180)
    m = 85
    outside = [(m + math.cos(math.pi - i * math.pi / 16) * 74, 92 + math.sin(math.pi - i * math.pi / 16) * 74) for i in range(17)]
    inside = [(m + math.cos(i * math.pi / 16) * 34, 88 + math.sin(i * math.pi / 16) * 34) for i in range(17)]
    ceramic(c, [(m - 74, 10), *outside, (m + 74, 10), (m + 34, 10), *inside, (m - 34, 10)], Z3, 5)
    both_seams(c, [((m - 70, 66), (m - 38, 66)), ((m - 66, 112), (m - 34, 100)), ((m - 42, 150), (m - 20, 118))], Z1, 3)
    # Windings
    for y in (76, 84, 92):
        both(c, [(m - 77, y), (m - 31, y), (m - 31, y + 5), (m - 77, y + 5)], BLACK)
        both(c, [(m - 75, y + 1), (m - 33, y + 1), (m - 33, y + 4), (m - 75, y + 4)], U4)
    # Its two poles
    for side, color, light in ((-1, R3, HOT), (1, Z5, WHITE)):
        left = m + (34 if side > 0 else -74)
        c.rect(left - 3, 8, 46, 40, BLACK)
        c.rect(left + 1, 12, 38, 32, color)
        c.rect(left + 1, 12, 38, 6, light)
        c.rect(left + 6, 26, 28, 4, BLACK)
        c.rect(left + 6, 34, 28, 4, BLACK)
    c.circle(m, 126, 27, BLACK)
    c.poly(around(m, 126, 23, 8, math.pi / 8), Z5)
    sensor(c, m, 126, 16)
    # What it has caught
    for x, y, r in ((m - 12, 50, 4), (m + 9, 38, 3.4), (m + 14, 66, 4), (m - 6, 76, 3.4)):
        c.circle(x, y, r + 2, BLACK)
        c.circle(x, y, r, WARM)
    engine(c, m - 24, 160, 22, 14)
    engine(c, m + 24, 160, 22, 14)
    return c


def observer():
    c = canvas(180, 180)
    m = 90
    # Three lids around a lens
    for i in range(3):
        angle = -math.pi / 2 + i * math.tau / 3
        points = []
        for r, turn in ((58, -0.86), (82, -0.62), (88, 0.0), (82, 0.62), (58, 0.86), (50, 0.4), (48, 0.0), (50, -0.4)):
            points.append((m + math.cos(angle + turn) * r, m + math.sin(angle + turn) * r))
        ceramic(c, points, Z4, 5)
        x, y = m + math.cos(angle) * 68, m + math.sin(angle) * 68
        for turn in (-0.3, 0.3):
            a = (m + math.cos(angle + turn) * 58, m + math.sin(angle + turn) * 58)
            b = (m + math.cos(angle + turn) * 78, m + math.sin(angle + turn) * 78)
            c.line(a, b, 3, Z1)
        c.circle(x, y, 7, BLACK)
        c.circle(x, y, 4.6, (R3, Z5, B2)[i])
        # Joints between the lids
        x, y = m + math.cos(angle + math.pi / 3) * 64, m + math.sin(angle + math.pi / 3) * 64
        c.circle(x, y, 12, BLACK)
        c.circle(x, y, 8.4, Z2)
        c.circle(x, y, 3.6, HOT)
    for r, color in ((52, BLACK), (47, Z2), (43, Z5), (39, BLACK), (36, R1), (30, R2), (24, R3), (17, HOT), (12, BLACK), (5, PALE)):
        c.circle(m, m, r, color)
    for i in range(16):
        a, b = around(m, m, 34, 16)[i], around(m, m, 25, 16)[i]
        c.line(a, b, 2, F0)
    c.circle(m - 13, m - 15, 6, WHITE)
    c.circle(m + 14, m + 13, 3, PALE)
    return c


B2 = make_bosses.B2


def printer():
    c = canvas(260, 280)
    m = 130
    # The bed
    ceramic(c, block(22, 52, 216, 196, 22), Z3, 6)
    plate(c, block(42, 70, 176, 158, 12), Z1, None, None, 4)
    for x in range(60, 216, 18):
        c.rect(x, 74, 1.6, 150, Z2)
    for y in range(88, 226, 18):
        c.rect(46, y, 168, 1.6, Z2)
    # A Gunship that is half done: solid below, and only lines above
    shape = [(0, 78), (10, 92), (18, 124), (48, 142), (50, 176), (28, 192), (20, 212), (0, 212)]
    ring = mirrored(c, shape)
    for a, b in zip(ring, ring[1:] + ring[:1]):
        c.line(a, b, 2.4, HOT)
    c.line((m, 78), (m, 150), 1.6, R3)
    c.line((m - 18, 124), (m + 18, 124), 1.6, R3)
    done = canvas(c.w, c.h)
    plate(done, ring, D3, L1, D1, 4)
    middle(done, [(0, 160), (12, 164), (12, 200), (0, 204)], D1)
    both_rect(done, m - 40, 156, 14, 22, L1)
    f = getattr(c, "f", 1)
    for y in range(150 * f, c.h * f):
        for x, color in enumerate(done.rows[y]):
            if color:
                c.rows[y][x] = color
    # The bridge moves over it and adds one line after the other
    c.rect(14, 138, 232, 20, BLACK)
    c.rect(18, 141, 224, 13, Z4)
    c.rect(18, 141, 224, 4, Z5)
    both_plate(c, block(6, 124, 26, 48, 6), Z2, Z4, None, 4)
    plate(c, block(m - 38, 128, 38, 40, 6), Z4, Z5, Z2, 4)
    c.circle(m - 19, 148, 9, BLACK)
    c.circle(m - 19, 148, 6, HOT)
    c.circle(m - 19, 148, 3, WHITE)
    # Its head, with stripes in front
    ceramic(c, mirrored(c, [(0, 10), (38, 14), (60, 34), (60, 60), (0, 60)]), Z4, 5)
    sensor(c, m, 36, 15)
    both_rect(c, m - 50, 38, 26, 12, BLACK)
    both_rect(c, m - 47, 41, 20, 6, R2)
    for i in range(5):
        on_hull(c, lambda p: p.poly([(46 + i * 38, 232), (62 + i * 38, 232), (54 + i * 38, 246), (38 + i * 38, 246)], HOT))
    # Tanks with material
    for y in (186, 212):
        both_circle(c, 32, y, 10, BLACK)
        both_circle(c, 32, y, 7, U3)
        both_circle(c, 32, y, 3, HOT)
    for x in (m - 60, m, m + 60):
        engine(c, x, 246, 30, 18)
    return c


def wall_block():
    """What the Architect builds with."""
    c = canvas(84, 40)
    ceramic(c, block(2, 2, 80, 36, 8), Z3, 4)
    for x in (18, 42, 66):
        c.circle(x, 20, 6, BLACK)
        c.circle(x, 20, 3.6, HOT if x == 42 else Z2)
    return c


def architect():
    c = canvas(400, 400)
    m = 200
    for i in range(4):
        angle = math.pi / 4 + i * math.pi / 2
        def at(r, side=0.0):
            return m + math.cos(angle) * r - math.sin(angle) * side, m + math.sin(angle) * r + math.cos(angle) * side
        # Two pieces of an arm
        elbow = at(128, 26 if i % 2 else -26)
        hand = at(196)
        for a, b in ((at(60), elbow), (elbow, hand)):
            c.line(a, b, 27, BLACK)
            c.line(a, b, 18, Z3)
            c.line(a, b, 5, Z5)
        for (x, y), r in ((elbow, 21), (at(66), 18)):
            c.circle(x, y, r, BLACK)
            c.circle(x, y, r - 4, Z4)
            c.circle(x, y, r - 9, BLACK)
            c.circle(x, y, r - 11, HOT)
        stamp(c, wall_block(), *at(214), angle + math.pi / 2)
        for side in (1, -1):
            c.line(at(190, side * 16), at(218, side * 34), 9, BLACK)
            c.line(at(190, side * 16), at(218, side * 34), 4, R3)
    ceramic(c, around(m, m, 104, 4, 0), Z3, 7)
    ceramic(c, around(m, m, 88, 8, math.pi / 8), Z4, 6)
    for i in range(8):
        a, b = around(m, m, 80, 8, 0)[i], around(m, m, 58, 8, 0)[i]
        c.line(a, b, 7, BLACK)
        c.line(a, b, 3, HOT if i % 2 else Z2)
    # A plan that it follows
    for r, color in ((56, BLACK), (51, Z1), (48, Z2), (45, Z1)):
        c.poly(around(m, m, r, 4, math.pi / 4) if r < 0 else around(m, m, r, 8, math.pi / 8), color)
    for r in (40, 30):
        ring = around(m, m, r, 4, 0 if r == 40 else math.pi / 4)
        for a, b in zip(ring, ring[1:] + ring[:1]):
            c.line(a, b, 3, R3)
    sensor(c, m, m, 20)
    for x, y in around(m, m, 96, 4, 0):
        c.circle(x, y, 8, BLACK)
        c.circle(x, y, 5, HOT)
    return c


# =========================
# 3C, THE FURNACE
# =========================


def flames(c, points, height, seed, colors=((O1, 1.0), (O2, 0.72), (O3, 0.46), (O4, 0.22)), wide=9):
    """Tongues of fire away from the first point of each pair."""
    rng = random.Random(seed)
    tongues = [(a, d, rng.uniform(0.7, 1.15), rng.uniform(-0.25, 0.25)) for a, d in points]
    for color, share in colors:
        for (x, y), angle, long, bend in tongues:
            reach, half = height * long * share, wide * (0.45 + share * 0.55)
            dx, dy = math.cos(angle), math.sin(angle)
            tip = (x + math.cos(angle + bend) * reach, y + math.sin(angle + bend) * reach)
            c.poly([(x - dy * half - dx * 4, y + dx * half - dy * 4), (x + dy * half - dx * 4, y - dx * half - dy * 4),
                    (x + dy * half * 0.7 + dx * reach * 0.4, y - dx * half * 0.7 + dy * reach * 0.4), tip,
                    (x - dy * half * 0.7 + dx * reach * 0.4, y + dx * half * 0.7 + dy * reach * 0.4)], color)


def cinder():
    c = canvas(52, 60)
    flames(c, [((26 + i * 7, 38), math.pi / 2 + i * -0.16) for i in (-2, -1, 0, 1, 2)], 24, 3, wide=6)
    gem(c, [(24, 4), (38, 8), (47, 22), (43, 38), (28, 46), (12, 42), (5, 27), (10, 11)], (25, 24), ROCK, 3)
    for points in ([(25, 5), (22, 15), (28, 24), (24, 34), (29, 45)], [(28, 24), (38, 20), (46, 24)], [(22, 15), (12, 20), (6, 28)]):
        vein(c, points, 4.4)
    c.circle(26, 24, 6, BLACK)
    c.circle(26, 24, 4.6, O2)
    c.circle(26, 24, 2.6, O4)
    return c


def salamander():
    c = canvas(140, 220)
    m = 70
    # A tail that swings, and four feet
    tube(c, [(m, 120), (m + 8, 154), (m - 4, 184), (m + 14, 210)], 17, 4, ((BLACK, 1.0), (Y3, 0.72), (Y4, 0.3)), 20)
    for x, y in ((m + 6, 146), (m + 5, 164), (m, 180)):
        c.circle(x, y, 3.6, O1)
        c.circle(x, y, 2, O3)
    for points in ([(48, 84), (22, 74), (14, 52)], [(50, 120), (24, 132), (16, 156)]):
        for side in (1, -1):
            way = [(x if side < 0 else c.w - x, y) for x, y in points]
            for width, color in ((15, BLACK), (9, Y3)):
                for a, b in zip(way, way[1:]):
                    c.line(a, b, width, color)
            x, y = way[-1]
            for turn in (-0.6, 0, 0.6):
                up = -1 if points[-1][1] < 100 else 1
                c.line((x, y), (x + math.sin(turn) * 11, y + up * math.cos(turn) * 11), 5, BLACK)
    skin(c, mirrored(c, [(0, 56), (22, 66), (30, 96), (24, 128), (0, 142)]), [(Y1, 3), (Y2, 5), (Y3, 0)], 5)
    # Plates with fire between them
    for y, half in ((78, 20), (92, 24), (106, 24), (120, 19)):
        middle(c, [(0, y - 7), (half, y), (half, y + 3), (0, y - 2)], O1)
        middle(c, [(0, y - 6), (half - 3, y), (half - 3, y + 1.6), (0, y - 3)], O2)
        middle(c, [(0, y - 6), (half * 0.4, y - 3), (half * 0.4, y - 1.6), (0, y - 4)], O4)
    skin(c, mirrored(c, [(0, 12), (17, 16), (25, 36), (20, 60), (0, 68)]), [(Y2, 4), (Y3, 6), (Y4, 0)], 5)
    # An open mouth
    middle(c, [(0, 6), (14, 10), (17, 22), (8, 32), (0, 34)], BLACK)
    middle(c, [(0, 9), (10, 13), (13, 21), (6, 28), (0, 30)], O1)
    middle(c, [(0, 11), (7, 15), (9, 21), (0, 27)], O2)
    middle(c, [(0, 13), (4, 16), (5, 21), (0, 24)], O4)
    both(c, [(m - 16, 9), (m - 10, 11), (m - 12, 19)], BONE2)
    both_eyes(c, m - 15, 42, 5.5)
    for x, y in ((m - 6, 48), (m, 54)):
        both_circle(c, x, y, 2, O2)
    return c


def bellows():
    c = canvas(180, 200)
    m = 90
    # The nozzle
    plate(c, mirrored(c, [(0, 4), (13, 4), (17, 14), (13, 24), (15, 58), (0, 58)]), Y4, L3, Y2, 4)
    middle(c, [(0, 6), (9, 6), (11, 13), (0, 15)], O2)
    middle(c, [(0, 7), (5, 7), (6, 11), (0, 12)], O4)
    # Folds of leather, wider toward the back
    for i in range(6):
        y, half = 50 + i * 17, 26 + i * 9
        plate(c, mirrored(c, [(0, y), (half - 9, y), (half, y + 9), (half - 9, y + 18), (0, y + 18)]), U2 if i % 2 else U1, U4 if i % 2 else U3, None, 4)
        middle(c, [(0, y + 13), (half - 12, y + 13), (half - 14, y + 16), (0, y + 16)], O1)
        middle(c, [(0, y + 14), (half - 24, y + 14), (half - 26, y + 15.6), (0, y + 15.6)], O3)
    # Boards around it
    both_plate(c, [(m - 14, 40), (m - 24, 42), (m - 86, 148), (m - 82, 164), (m - 66, 164)], Y3, Y4, Y1, 4)
    plate(c, mirrored(c, [(0, 148), (78, 148), (84, 160), (66, 180), (0, 184)]), Y3, Y4, Y1, 5)
    for x in (m - 52, m - 32, m + 32, m + 52):
        c.circle(x, 164, 4, BLACK)
        c.circle(x, 164, 2.4, L2)
    c.circle(m, 164, 15, BLACK)
    c.circle(m, 164, 11, Y2)
    eye(c, m, 164, 9)
    engine(c, m - 42, 180, 26, 14)
    engine(c, m + 42, 180, 26, 14)
    return c


def crucible():
    c = canvas(230, 270)
    m = 115
    # Arms with the motors that tilt it
    both_plate(c, [(m - 74, 44), (m - 92, 56), (m - 106, 120), (m - 100, 194), (m - 72, 236), (m - 58, 224), (m - 78, 184), (m - 82, 120), (m - 66, 62)], Y3, Y4, Y1, 5)
    plate(c, mirrored(c, [(0, 200), (60, 206), (74, 226), (58, 250), (0, 252)]), Y3, Y4, Y1, 5)
    # The pot
    for r, color in ((76, BLACK), (71, Y4), (65, Y2), (58, BLACK), (55, O1), (49, O2), (38, O3), (22, O4)):
        c.circle(m, 122, r, color)
    # Slag swims on it
    for points in ([(m - 40, 108), (m - 22, 96), (m - 12, 106), (m - 28, 122)], [(m + 12, 132), (m + 34, 124), (m + 38, 142), (m + 18, 152)],
                   [(m - 24, 144), (m - 8, 140), (m - 10, 156)], [(m + 16, 92), (m + 28, 90), (m + 30, 102)]):
        c.poly(points, O1)
        x, y = sum(p[0] for p in points) / len(points), sum(p[1] for p in points) / len(points)
        c.poly([(x + (px - x) * 0.66, y + (py - y) * 0.66) for px, py in points], Y2)
    # The spout in front, still dripping
    plate(c, [(m - 25, 60), (m - 17, 26), (m - 21, 14), (m + 21, 14), (m + 17, 26), (m + 25, 60)], Y4, None, None, 5)
    c.poly([(m - 16, 78), (m - 10, 28), (m - 12, 16), (m + 12, 16), (m + 10, 28), (m + 16, 78)], O2)
    c.poly([(m - 8, 86), (m - 5, 30), (m - 6, 18), (m + 6, 18), (m + 5, 30), (m + 8, 86)], O4)
    for x, y, r in ((m, 7, 5), (m + 7, 2, 2.6)):
        c.circle(x, y, r, O2)
        c.circle(x, y, r * 0.5, O4)
    both_circle(c, m - 80, 122, 18, BLACK)
    both_circle(c, m - 80, 122, 14, L1)
    both_circle(c, m - 80, 122, 8, BLACK)
    both_circle(c, m - 80, 122, 5, R3)
    for i in range(12):
        x, y = around(m, 122, 68, 12, math.pi / 12)[i]
        if y > 70:
            c.circle(x, y, 2.6, BLACK)
    both_vein(c, [(m - 96, 146), (m - 91, 170), (m - 84, 186), (m - 78, 214)], 5)
    eye(c, m, 226, 10)
    both_rect(c, m - 44, 220, 20, 12, BLACK)
    both_rect(c, m - 41, 223, 14, 6, O2)
    for x in (m - 36, m, m + 36):
        engine(c, x, 248, 26, 16)
    return c


def corona():
    c = canvas(230, 230)
    m = 115
    # Fire all around, but not in the gap at the front right
    spots = []
    for i in range(30):
        angle = -math.pi / 2 + 1.06 + i * (math.tau - 0.92) / 29
        spots.append(((m + math.cos(angle) * 70, m + math.sin(angle) * 70), angle))
    flames(c, spots, 42, 8, wide=10)
    gem(c, around(m, m, 76, 14, 0.1), (m - 4, m - 8), ROCK, 5)
    c.circle(m, m, 58, BLACK)
    for r, color in ((54, Y1), (48, Y2), (40, Y1)):
        c.circle(m, m, r, color)
    # Twelve vents, and those of the gap are cold
    for i in range(12):
        angle = -math.pi / 2 + 0.62 + i * math.tau / 12
        a, b = (m + math.cos(angle) * 60, m + math.sin(angle) * 60), (m + math.cos(angle) * 73, m + math.sin(angle) * 73)
        c.line(a, b, 11, BLACK)
        c.line(a, b, 6, Y4 if i == 0 else O2)
        if i:
            c.line(a, b, 2.4, O4)
    for i in range(6):
        angle = i * math.tau / 6 + 0.3
        vein(c, [(m + math.cos(angle) * 18, m + math.sin(angle) * 18), (m + math.cos(angle + 0.2) * 34, m + math.sin(angle + 0.2) * 34), (m + math.cos(angle) * 50, m + math.sin(angle) * 50)], 5)
    for r, color in ((26, BLACK), (22, O1), (17, O2), (11, O3), (5, WHITE)):
        c.circle(m, m, r, color)
    return c


def icarus_sail():
    """One of six feathers. It is a mirror for the light of the sun, and a part of its own."""
    c = canvas(104, 230)
    skin(c, mirrored(c, [(0, 4), (20, 26), (43, 84), (45, 154), (26, 206), (0, 224)]), [(Y3, 4), (O1, 3), (O2, 8), (O3, 11), (O4, 0)], 5, 5)
    # Where one mirror ends and the next one begins
    for y in range(46, 214, 24):
        for side in (1, -1):
            seams(c, [((52, y), (52 + side * 50, y - 34))], Y3, 3.4)
    c.rect(47, 16, 10, 210, BLACK)
    c.rect(49.5, 18, 5, 206, Y4)
    return c


def icarus():
    c = canvas(620, 420)
    m = 310
    feather = icarus_sail()
    # The longest feathers are in front. Each points away from the body.
    for angle, reach, size, y in ((2.42, 126, 0.86, 232), (1.88, 158, 1.04, 208), (1.32, 178, 1.2, 182)):
        for side in (1, -1):
            stamp(c, feather, m + side * math.sin(angle) * reach, y - math.cos(angle) * reach, side * angle, size)
    for side in (1, -1):
        for a, b in (((m + side * 22, 176), (m + side * 82, 150)), ((m + side * 82, 150), (m + side * 124, 160))):
            c.line(a, b, 25, BLACK)
            c.line(a, b, 16, Y3)
            c.line(a, b, 5, O2)
        for x, y in ((82, 150), (124, 160)):
            c.circle(m + side * x, y, 16, BLACK)
            c.circle(m + side * x, y, 11, Y4)
            c.circle(m + side * x, y, 5, O3)
    # A tail of fire
    flames(c, [((m + i * 11, 300 - abs(i) * 8), math.pi / 2 - i * 0.13) for i in (-3, -2, -1, 0, 1, 2, 3)], 104, 12, wide=12)
    outlined(c, [(0, 60), (22, 88), (42, 146), (46, 216), (32, 280), (16, 312), (0, 318)], Y2, Y4, Y1, 6)
    both_plate(c, [(m - 16, 112), (m - 36, 160), (m - 38, 214), (m - 26, 268), (m - 16, 236), (m - 20, 180)], Y3, Y4, Y1, 4)
    # Its cannon, and the piece of the sun that it has taken
    plate(c, mirrored(c, [(0, 8), (12, 8), (15, 22), (11, 36), (13, 88), (0, 94)]), Y4, L3, Y2, 4)
    middle(c, [(0, 10), (7, 10), (8, 20), (5, 34), (5, 84), (0, 88)], O2)
    middle(c, [(0, 12), (3, 12), (3, 84), (0, 86)], O4)
    for r, color in ((37, BLACK), (32, O1), (28, O2), (21, O3), (13, O4), (6, WHITE)):
        c.circle(m, 188, r, color)
    for x, y in around(m, 188, 34, 8, math.pi / 8):
        c.line((m + (x - m) * 0.72, 188 + (y - 188) * 0.72), (m + (x - m) * 1.12, 188 + (y - 188) * 1.12), 7, BLACK)
    both_eyes(c, m - 15, 116, 7)
    for y in (244, 260, 276):
        middle(c, [(0, y), (13, y + 3), (13, y + 8), (0, y + 5)], BLACK)
        middle(c, [(0, y + 1.6), (9, y + 4), (9, y + 6), (0, y + 3.4)], O3)
    return c


THEMES = {
    "Brood": {"Mite": mite, "Mantis": mantis, "Spitter": spitter, "Ray": ray, "Brooder": brooder, "Matriarch": matriarch},
    "Drowned": {"Wisp": wisp, "Hollow": hollow, "Lamplighter": lamplighter, "Bell": bell, "Drifter": drifter, "Ferryman": ferryman},
    "Winter": {"Splinter": splinter, "Prism": prism, "Rime": rime, "Halo": halo, "Glacier": glacier, "Winter_queen": winter_queen},
    "Crown": {"Squire": squire, "Pikeman": pikeman, "Herald": herald, "Organ": organ, "Executioner": executioner, "Regent": regent},
    "Assembly": {"Cell": cell, "Metronome": metronome, "Magnet": magnet, "Observer": observer, "Printer": printer, "Architect": architect},
    "Furnace": {"Cinder": cinder, "Salamander": salamander, "Bellows": bellows, "Corona": corona, "Crucible": crucible, "Icarus": icarus},
}
PARTS = {"Drifter_anchor": anchor_picture, "Drifter_empty": lambda: drifter(False), "Cell_ring": cell_ring, "Architect_block": wall_block, "Icarus_sail": icarus_sail,
         **{f"Regent_jewel_{name.lower()}": (lambda look: lambda: jewel(*look))(look) for name, look in JEWELS.items()}}
PICTURES = {name: draw for theme in THEMES.values() for name, draw in theme.items()} | PARTS


def draw(name):
    import make_workshop

    make_boss.SPRITES = OUT
    # The Workshop style of the picture before has exchanged it
    make_boss.Canvas = make_pictures.Canvas = make_bosses.NORMAL
    PICTURES[name]().save(name)

    make_workshop.FineCanvas.scale = LARGE
    make_boss.Canvas = make_pictures.Canvas = make_workshop.FineCanvas
    fine = PICTURES[name]()
    big = make_bosses.NORMAL(fine.w * LARGE, fine.h * LARGE)
    big.rows = fine.rows
    make_boss.SPRITES = os.path.join(OUT, "large")
    big.save(name)
    make_boss.SPRITES = OUT

    make_workshop.merge = make_bosses.merge
    make_workshop.light = lambda color: (color[0] * 0.3 + color[1] * 0.59 + color[2] * 0.11) * 0.9
    make_workshop.SPRITES, make_workshop.OUT = OUT, os.path.join(OUT, "workshop")
    make_pictures.PICTURES.update(PICTURES)
    done = make_workshop.draw_picture(name + ".png")
    make_workshop.save(name + ".png", *done)
    # Only the game needs that file
    os.remove(os.path.join(make_workshop.OUT, name + ".png.import"))


if __name__ == "__main__":
    from multiprocessing import Pool

    for folder in ("large", "workshop"):
        os.makedirs(os.path.join(OUT, folder), exist_ok=True)
    with Pool(8) as pool:
        pool.map(draw, sys.argv[1:] or list(PICTURES), 1)
