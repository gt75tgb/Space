"""Draws the pictures of the fight Rescue: the station, the Bandit with its laser, and the
Trebuchet with its bomb.

Run it again after changing something: python tools/make_rescue.py, and then
python tools/make_workshop.py Station Bandit Bandit_laser Trebuchet Trebuchet_bomb
"""

import math
import random

import make_boss
import make_pictures as p
from make_boss import block
from make_pictures import (
    BLACK, D1, D2, D3, D4, L1, L2, L3, R1, R2, R3, HOT, WARM, PALE,
    C1, C2, C3, G1, G2, G3, G4, T2, T3, GRAY, SMOKE1, SMOKE2, SMOKE3, N1, N2,
    U1, U2, U3, U4, P1, P2, K1, K2, K3, WHITE, V1, V2, V3, V4,
    Q0, Q1, Q2, Q3, Q4, O1, O2, W1, W2, S0, S1, S2, S3, S4,
    both, both_rect, both_circle, middle, outlined, on_hull, weld, rivets, grate, socket, engine)


def Canvas(w, h):
    # Asked every time, because the Workshop style exchanges it
    return p.Canvas(w, h)


def plate(c, points, *look):
    """Like the one of the bosses, but its light never sticks out at steep edges."""
    paint, shape = Canvas(c.w, c.h), Canvas(c.w, c.h)
    make_boss.plate(paint, points, *look)
    shape.poly(points, BLACK)
    for a, b in zip(points, points[1:] + points[:1]):
        shape.line(a, b, look[3], BLACK)
    for target, source, mask in zip(c.rows, paint.rows, shape.rows):
        for x, inside in enumerate(mask):
            if inside and source[x]:
                target[x] = source[x]


# =========================
# THE STATION
# =========================

STATION = 620


def around(m, radius, angle):
    return m + math.cos(angle) * radius, m + math.sin(angle) * radius


def slab(m, angle, near, far, half, wide=None):
    """A straight piece that points away from the middle."""
    wide = half if wide is None else wide
    cos, sin = math.cos(angle), math.sin(angle)
    return [(m + cos * r - sin * s, m + sin * r + cos * s)
            for r, s in ((near, -half), (far, -wide), (far, wide), (near, half))]


def solar_wing(c, x, y, columns, rows, w=30, h=34):
    """Blue panels in a frame, with light on their upper left corners."""
    c.rect(x - 4, y - 4, columns * (w + 3) + 5, rows * (h + 3) + 5, BLACK)
    c.rect(x - 2, y - 2, columns * (w + 3) + 1, rows * (h + 3) + 1, Q3)
    for i in range(columns):
        for j in range(rows):
            left, top = x + i * (w + 3), y + j * (h + 3)
            c.rect(left, top, w, h, N2)
            c.poly([(left, top), (left + w * 0.62, top), (left, top + h * 0.62)], W1)
            c.rect(left + w // 2 - 1, top, 1, h, N1)
            for line in (h // 3, h * 2 // 3):
                c.rect(left, top + line, w, 1, N1)


def tree(c, x, y, r):
    c.circle(x, y, r, G1)
    c.circle(x - r * 0.12, y - r * 0.15, r * 0.74, G2)
    c.circle(x - r * 0.3, y - r * 0.35, r * 0.32, G3)


def crates(c, x, y, colors, w=22, h=38):
    """Containers that stand next to each other on a dock."""
    for i, (dark, light) in enumerate(colors):
        left = x + i * (w + 2)
        c.rect(left, y, w, h, BLACK)
        c.rect(left + 2, y + 2, w - 4, h - 4, dark)
        for rib in range(left + 4, left + w - 4, 5):
            c.rect(rib, y + 4, 2, h - 8, light)


def shuttle(c, x, y, up=True):
    """A tiny ship for passengers at a dock, so that one can see how big the station is."""
    f = 1 if up else -1
    c.poly([(x, y - 19 * f), (x + 7, y - 8 * f), (x + 8, y + 6 * f), (x + 14, y + 14 * f), (x + 6, y + 16 * f),
            (x - 6, y + 16 * f), (x - 14, y + 14 * f), (x - 8, y + 6 * f), (x - 7, y - 8 * f)], BLACK)
    c.poly([(x, y - 15 * f), (x + 5, y - 7 * f), (x + 6, y + 7 * f), (x + 9, y + 12 * f), (x + 5, y + 13 * f),
            (x - 5, y + 13 * f), (x - 9, y + 12 * f), (x - 6, y + 7 * f), (x - 5, y - 7 * f)], SMOKE3)
    c.poly([(x, y - 12 * f), (x + 3, y - 6 * f), (x + 3, y - 2 * f), (x - 3, y - 2 * f), (x - 3, y - 6 * f)], C2)
    c.poly([(x - 2, y + 2 * f), (x + 2, y + 2 * f), (x + 2, y + 11 * f), (x - 2, y + 11 * f)], O2)


def station():
    """A ring where people live around a garden under glass. No guns at all."""
    c, m = Canvas(STATION, STATION), STATION / 2

    # Solar wings to both sides, on a mast
    for side in (0, 1):
        x = 10 if side == 0 else STATION - 10 - 100
        c.rect(6 if side == 0 else m + 150, m - 9, 154, 18, BLACK)
        c.rect(6 if side == 0 else m + 150, m - 6, 154, 12, Q2)
        c.rect(6 if side == 0 else m + 150, m - 6, 154, 3, Q4)
        for strut in (x + 14, x + 47, x + 80):
            c.rect(strut - 2, m - 30, 10, 60, BLACK)
            c.rect(strut, m - 30, 6, 60, Q3)
        c.rect(6 if side == 0 else m + 150, m - 6, 154, 12, Q2)
        c.rect(6 if side == 0 else m + 150, m - 6, 154, 3, Q4)
        for y in (m - 134, m + 21):
            solar_wing(c, x, y, 3, 3)

    # Docks at the top and at the bottom
    for up in (True, False):
        def at(y, h):
            return y if up else STATION - y - h

        c.rect(m - 27, at(30, 130), 54, 130, BLACK)
        c.rect(m - 22, at(34, 130), 44, 130, Q2)
        for y in range(44, 130, 12):
            c.rect(m - 13, at(y, 6), 26, 6, Q1)
        both_rect(c, m - 20, at(36, 110), 3, 110, Q4)
        # Two arms, and the floor between them where the freight stands
        both_rect(c, m - 110, at(44, 44), 84, 44, BLACK)
        both_rect(c, m - 107, at(44, 44), 78, 44, Q1)
        for y in (30, 86):
            c.rect(m - 112, at(y, 16), 224, 16, BLACK)
            c.rect(m - 109, at(y + 3, 10), 218, 10, Q3)
            c.rect(m - 109, at(y + 3, 3), 218, 3, Q4)
            both_rect(c, m - 112, at(y + 4, 8), 6, 8, G3)
    crates(c, 202, 47, [(O1, O2), (W1, W2), (O1, O2)])
    crates(c, 346, 47, [(W1, W2), (Q2, Q3)])
    crates(c, 202, STATION - 85, [(Q2, Q3), (O1, O2)])
    crates(c, 346, STATION - 85, [(O1, O2), (W1, W2), (O1, O2)])
    shuttle(c, 404, 66)
    shuttle(c, 262, STATION - 67, False)
    # The lights of the tower
    c.poly(block(m - 20, 8, 40, 26, 8), BLACK)
    c.poly(block(m - 16, 12, 32, 19, 6), Q3)
    c.rect(m - 10, 17, 20, 7, C1)
    c.rect(m - 10, 17, 20, 3, C3)
    c.poly(block(m - 20, STATION - 34, 40, 26, 8), BLACK)
    c.poly(block(m - 16, STATION - 31, 32, 19, 6), Q2)
    c.circle(m, STATION - 21, 6, BLACK)
    c.circle(m, STATION - 21, 4, G3)

    # The ring, and everything in it
    outer, inner = 186, 128
    for radius, color in ((outer, BLACK), (outer - 5, Q4), (outer - 9, Q2), (outer - 24, BLACK), (outer - 26, Q3), (inner + 5, Q1)):
        c.circle(m, m, radius, color)
    parts = 16
    for i in range(parts):
        angle = (i + 0.5) * math.tau / parts
        c.poly(slab(m, angle, inner, outer - 3, 2.5), BLACK)
        # Every second part is a block of flats, with a roof and windows
        middle_angle = i * math.tau / parts
        if i % 2:
            c.poly(slab(m, middle_angle, 139, 158, 19, 22), BLACK)
            c.poly(slab(m, middle_angle, 141.5, 155.5, 17, 19.5), Q2)
            c.poly(slab(m, middle_angle, 146, 151, 13, 14), W1 if i % 4 == 1 else O1)
        for step in range(-4, 5):
            # Not everybody is awake
            if (i * 5 + step * 3) % 7 in (0, 3):
                continue
            x, y = around(m, outer - 16.5, middle_angle + step * 0.036)
            c.rect(round(x) - 1.5, round(y) - 1.5, 3, 3, WARM if (i + step) % 4 else PALE)
    # Where the two wings and the two docks begin
    for i in range(4):
        angle = i * math.tau / 4
        c.poly(slab(m, angle, 126, 194, 33, 26), BLACK)
        c.poly(slab(m, angle, 130, 190, 28, 22), Q3)
        c.poly(slab(m, angle, 136, 178, 19, 16), Q1)
        c.poly(slab(m, angle, 142, 172, 12, 10), Q2)
        x, y = around(m, 157, angle)
        c.circle(x, y, 7, BLACK)
        c.circle(x, y, 5, G3)
        c.circle(x, y, 2.5, G4)

    # Between ring and garden one looks through, past eight tubes
    c.circle(m, m, inner, BLACK)
    c.circle(m, m, inner - 4, 0)
    for i in range(8):
        angle = i * math.tau / 8
        big = i % 2 == 0
        c.poly(slab(m, angle, 78, inner, 13 if big else 7), BLACK)
        c.poly(slab(m, angle, 78, inner, 9 if big else 4), Q2 if big else Q1)
        if big:
            c.poly(slab(m, angle, 78, inner, 3), C1)
            c.poly(slab(m, angle, 78, inner, 1), C2)

    # The garden under glass
    for radius, color in ((92, BLACK), (88, Q4), (84, Q3), (76, BLACK), (73, G1)):
        c.circle(m, m, radius, color)
    for i in range(24):
        x, y = around(m, 80, i * math.tau / 24)
        c.rect(round(x) - 1.5, round(y) - 1.5, 3, 3, G4 if i % 6 == 0 else Q1)
    c.circle(m, m, 70, Q1)
    # Meadows, a pond, and paths between them
    c.circle(m, m, 66, G2)
    for angle in (0.35, 0.35 + math.tau / 3, 0.35 + math.tau * 2 / 3):
        c.poly(slab(m, angle, 0, 70, 4), P1)
    c.circle(m, m, 21, P1)
    c.circle(m, m, 16, C1)
    c.circle(m, m, 13, T2)
    c.circle(m - 3, m - 4, 6, C3)
    source = random.Random(7)
    placed = []
    while len(placed) < 19:
        angle, radius = source.uniform(0, math.tau), source.uniform(31, 60)
        x, y, r = *around(m, radius, angle), source.uniform(6, 10.5)
        if any(math.hypot(x - a, y - b) < r + q - 1 for a, b, q in placed):
            continue
        if any(abs(math.sin(angle - way)) * radius < r + 2 and math.cos(angle - way) > 0
               for way in (0.35, 0.35 + math.tau / 3, 0.35 + math.tau * 2 / 3)):
            continue
        placed.append((x, y, r))
        tree(c, x, y, r)
    # The frame of the glass, and light on it
    for i in range(6):
        c.poly(slab(m, i * math.tau / 6 + math.pi / 6, 24, 74, 1), Q4)
    for radius in (47,):
        for i in range(60):
            a, b = around(m, radius, i * math.tau / 60), around(m, radius, (i + 1) * math.tau / 60)
            c.line(a, b, 2, Q4)
    for i in range(12):
        a, b = 3.55 + i * 0.075, 3.55 + (i + 1) * 0.075
        c.line(around(m, 63, a), around(m, 63, b), 4, T3)

    # A dish on the ring, which calls for help
    x, y = around(m, 157, -math.pi / 4)
    c.circle(x, y, 23, BLACK)
    c.circle(x, y, 20, Q4)
    c.circle(x, y, 16, SMOKE3)
    c.circle(x + 2, y + 2, 12, SMOKE2)
    c.line((x, y), (x + 9, y - 9), 5, BLACK)
    c.line((x, y), (x + 8, y - 8), 2, Q4)
    c.circle(x + 9, y - 9, 4, BLACK)
    c.circle(x + 9, y - 9, 2.6, G4)
    # A place to land on the other side
    x, y = around(m, 157, math.pi * 3 / 4)
    c.ngon(x, y, 25, 8, BLACK, math.pi / 8)
    c.ngon(x, y, 21, 8, Q1, math.pi / 8)
    c.circle(x, y, 14, Q4)
    c.circle(x, y, 11.5, Q1)
    both_h = ((x - 6, y - 7, 3, 14), (x + 3, y - 7, 3, 14), (x - 4, y - 1.5, 8, 3))
    for left, top, w, h in both_h:
        c.rect(round(left), round(top), w, h, SMOKE3)
    return c


# =========================
# THE BANDIT
# =========================

# Where its laser turns: the middle of the slot in the picture
BANDIT_SLOT = (69, 92)


def bandit():
    """Two claws around the way of its beam, and a mask over its eyes."""
    c = Canvas(138, 168)
    m = 69
    # The left claw is rusty, and the right one was cut out of a player's ship
    left = [(46, 10), (52, 26), (47, 60), (50, 96), (42, 122), (20, 134), (8, 118), (6, 84), (16, 50), (32, 22)]
    right = [(138 - x, y) for x, y in left]
    plate(c, left, U2, U4, U1, 4)
    plate(c, right, S3, K1, S1, 4)
    # Plates and paint on them
    on_hull(c, lambda q: q.poly([(0, 88), (54, 74), (54, 98), (0, 114)], D4))
    on_hull(c, lambda q: q.poly([(0, 88), (54, 74), (54, 77), (0, 91)], L2))
    on_hull(c, lambda q: q.poly([(84, 60), (138, 72), (138, 90), (84, 78)], R1))
    on_hull(c, lambda q: q.poly([(84, 60), (138, 72), (138, 75), (84, 63)], R2))
    weld(c, (13, 85), (44, 76), P1)
    weld(c, (94, 82), (128, 90), P1)
    on_hull(c, lambda q: [q.rect(118 - i * 6, 98, 3, 14, C1) for i in range(3)])
    # Steel tips, which guide the beam
    for flip in (False, True):
        tip = [(46, 5), (54, 26), (50, 46), (42, 34), (35, 20)]
        tip = [(138 - x, y) for x, y in tip] if flip else tip
        c.poly(tip, BLACK)
        tip = [(46, 10), (51, 26), (49, 40), (44, 32), (39, 21)]
        c.poly([(138 - x, y) for x, y in tip] if flip else tip, K2)
        tip = [(46, 10), (47, 26), (44, 32), (39, 21)]
        c.poly([(138 - x, y) for x, y in tip] if flip else tip, K3)
    for y in (50, 58, 66):
        both_rect(c, 31, y, 12, 5, BLACK)
        both_rect(c, 33, y + 1, 8, 3, HOT)

    # The body between them
    body = [(m, 52), (84, 58), (92, 76), (94, 112), (88, 138), (80, 150), (58, 150), (50, 138), (44, 112), (46, 76), (54, 58)]
    plate(c, body, D3, L1, D1, 4)
    plate(c, [(m, 108), (83, 112), (84, 128), (78, 142), (60, 142), (54, 128), (55, 112)], D4, L2, D2, 3)
    # The mask: a dark cloth with two eyes, knotted at the side
    on_hull(c, lambda q: q.poly([(48, 58), (90, 58), (94, 76), (44, 76)], S0))
    on_hull(c, lambda q: q.poly([(48, 58), (90, 58), (90, 60), (48, 60)], P2))
    on_hull(c, lambda q: q.poly([(44, 74), (94, 74), (94, 76), (44, 76)], P2))
    both(c, [(53, 63), (64, 68), (62, 72), (53, 70)], HOT)
    both(c, [(55, 65), (61, 68), (60, 70), (55, 69)], PALE)
    # Its reactor, which glows through a grate
    grate(c, 60, 116, 18, 20, R1, 5)
    for y in (118, 128):
        c.rect(63, y, 12, 2, HOT)
    # What it has robbed so far
    for i in range(4):
        c.rect(17 + i * 4, 104, 2, 9, P2)
    c.line((15, 112), (31, 105), 2, P2)
    rivets(c, [(14, 98), (22, 124), (38, 118), (38, 90), (100, 100), (112, 124), (124, 94), (100, 116)], L3)
    engine(c, 27, 130, 20, 14)
    engine(c, 111, 130, 20, 14)
    engine(c, 60, 149, 16, 14)
    engine(c, 78, 149, 16, 14)
    socket(c, *BANDIT_SLOT, "medium")
    return c


def bandit_laser():
    """The Laser of the players, stolen and repaired. The middle of its base is where it turns."""
    c = Canvas(25, 50)
    m, y = 12.5, 39.5
    # A lens in a fork, with a coil below that was wound by hand
    c.rect(9, 9, 7, 26, BLACK)
    c.rect(10, 10, 5, 24, R1)
    c.rect(11.5, 8, 2, 26, HOT)
    both(c, [(5, 28), (5, 11), (8, 5), (9, 12), (8, 28)], BLACK)
    both(c, [(6, 27), (6, 12), (7.5, 8), (7.5, 27)], K2)
    for top in (15, 20, 25):
        c.rect(6, top, 13, 3, BLACK)
        c.rect(7, top + 1, 11, 1, U4)
    c.circle(m, 6, 4.5, BLACK)
    c.circle(m, 6, 3.2, R3)
    c.circle(m, 6, 1.6, PALE)
    c.circle(m, y, 10.5, BLACK)
    c.circle(m, y, 9, K1)
    c.circle(m, y, 6.5, BLACK)
    c.circle(m, y, 4.5, R2)
    c.circle(m, y, 2.2, WARM)
    # A plate of rust over the old base
    c.poly([(4, 41), (8, 43), (9, 47), (6, 46)], U3)
    return c


# =========================
# THE TREBUCHET
# =========================

# Where a bomb lies before it is thrown, and the middle of the ring it disappears in
TREBUCHET_CRADLE = (85, 158)
TREBUCHET_RING = (85, 46)


def trebuchet():
    """A long rail with a ring at its end. The bomb is thrown into the ring, and comes out
    of a hole at the target."""
    c = Canvas(170, 292)
    m = 85
    # Weights on both sides, that swing back with every throw
    for y in (172, 206):
        both_rect(c, 16, y, 28, 10, BLACK)
        both_rect(c, 16, y + 2, 28, 6, L1)
    both(c, [(8, 152), (30, 152), (36, 160), (36, 226), (30, 234), (8, 234), (3, 226), (3, 160)], BLACK)
    both(c, [(9, 156), (28, 156), (32, 162), (32, 224), (28, 230), (9, 230), (7, 224), (7, 162)], K1)
    both(c, [(9, 156), (15, 156), (15, 230), (9, 230), (7, 224), (7, 162)], K2)
    for y in (170, 190, 210):
        both_rect(c, 5, y, 29, 6, BLACK)
        both_rect(c, 7, y + 1, 25, 3, U3)

    # The hull behind the rail
    hull = [(m, 118), (108, 122), (126, 144), (132, 176), (130, 226), (120, 256), (110, 274), (60, 274), (50, 256),
            (40, 226), (38, 176), (44, 144), (62, 122)]
    plate(c, hull, D3, L1, D1, 5)
    on_hull(c, lambda q: q.poly([(36, 176), (66, 168), (66, 226), (36, 218)], U2))
    on_hull(c, lambda q: q.poly([(36, 176), (66, 168), (66, 171), (36, 179)], U4))
    on_hull(c, lambda q: q.poly([(104, 212), (134, 222), (134, 246), (104, 236)], R1))
    on_hull(c, lambda q: q.poly([(104, 212), (134, 222), (134, 225), (104, 215)], R2))
    weld(c, (46, 222), (62, 226), P1)
    weld(c, (108, 209), (128, 216), P1)
    rivets(c, [(48, 160), (48, 186), (48, 210), (120, 160), (120, 186), (120, 202), (60, 262), (108, 262)], L3)

    # The rail: two beams with rungs, open between them
    for y in (72, 92, 112):
        c.rect(62, y, 46, 8, BLACK)
        c.rect(62, y + 2, 46, 4, D4)
    both(c, [(60, 60), (70, 56), (72, 60), (72, 206), (58, 206), (58, 66)], BLACK)
    both_rect(c, 61, 62, 8, 141, L1)
    both_rect(c, 61, 62, 3, 141, L3)
    for y in range(72, 124, 14):
        both_rect(c, 68, y, 4, 7, BLACK)
        both_rect(c, 69, y + 1, 2, 5, V3)
    both_rect(c, 56, 100, 18, 9, BLACK)
    both_rect(c, 58, 102, 14, 5, U3)
    both_rect(c, 56, 130, 18, 9, BLACK)
    both_rect(c, 58, 132, 14, 5, K2)
    # The cradle, empty. The bomb is a picture of its own
    x, y = TREBUCHET_CRADLE
    c.rect(72, 128, 26, 76, BLACK)
    c.rect(74, 130, 22, 72, D1)
    c.circle(x, y, 20, BLACK)
    c.circle(x, y, 17.5, L1)
    c.circle(x, y, 14.5, BLACK)
    c.circle(x, y, 12, D1)
    for i in range(4):
        angle = math.pi / 4 + i * math.pi / 2
        px, py = around(0, 17.5, angle)
        c.rect(round(x + px) - 2.5, round(y + py) - 2.5, 5, 5, K3)
    # The slide that pushes it, with its cables
    c.rect(68, 184, 34, 16, BLACK)
    c.rect(70, 186, 30, 12, U2)
    c.rect(70, 186, 30, 3, U4)
    for x in (76, 92):
        c.rect(x, 200, 2, 18, K2)

    # The ring in front, held by claws. What is in it stays empty
    x, y = TREBUCHET_RING
    both(c, [(60, 96), (44, 82), (36, 62), (36, 40), (48, 40), (50, 62), (64, 76)], BLACK)
    both(c, [(60, 90), (47, 80), (39, 61), (39, 43), (45, 43), (46, 62), (60, 77)], L2)
    both(c, [(60, 90), (47, 80), (39, 61), (39, 43), (41, 43), (42, 61), (49, 77), (60, 86)], L3)
    c.ngon(x, y, 40, 10, BLACK, math.pi / 10)
    c.ngon(x, y, 36.5, 10, D4, math.pi / 10)
    c.ngon(x, y, 33, 10, L1, math.pi / 10)
    c.ngon(x, y, 29, 10, BLACK, math.pi / 10)
    c.circle(x, y, 26, V2)
    c.circle(x, y, 23.5, V1)
    c.circle(x, y, 21, 0)
    for i in range(5):
        px, py = around(0, 34, -math.pi / 2 + i * math.tau / 5)
        c.circle(x + px, y + py, 8, BLACK)
        c.circle(x + px, y + py, 6, K1)
        c.circle(x + px, y + py, 4, V3)
        c.circle(x + px, y + py, 2, V4)

    # The bridge at the back, with small red windows
    plate(c, [(66, 218), (104, 218), (110, 230), (104, 252), (66, 252), (60, 230)], D4, L2, D2, 4)
    c.rect(68, 226, 34, 9, BLACK)
    for x in (70, 78, 86, 94):
        c.rect(x, 228, 6, 5, HOT)
        c.rect(x, 228, 6, 2, WARM)
    grate(c, 72, 238, 26, 11, R1, 5)
    engine(c, 68, 273, 24, 17)
    engine(c, 102, 273, 24, 17)
    return c


def trebuchet_bomb():
    """Heavy and round, so that everybody knows what it is. Points up."""
    c = Canvas(28, 36)
    m = 14
    both(c, [(7, 24), (2, 29), (2, 35), (9, 32)], BLACK)
    both(c, [(7, 26), (4, 30), (4, 33), (9, 30)], U3)
    c.rect(9, 27, 10, 8, BLACK)
    c.rect(11, 28, 6, 5, K1)
    c.circle(m, 16, 13, BLACK)
    c.circle(m, 16, 11, D3)
    c.circle(m - 1.5, 14, 8, L1)
    c.circle(m - 4, 11, 2.5, L3)
    # Bands around it, and what waits inside
    c.rect(3, 15, 22, 5, BLACK)
    c.rect(4, 16, 20, 3, R2)
    c.circle(m, 17, 6, BLACK)
    c.circle(m, 17, 4.4, R3)
    c.circle(m, 17, 2.6, WARM)
    c.rect(11, 1, 6, 5, BLACK)
    c.rect(12, 2, 4, 3, V3)
    return c


PICTURES = {
    "Station": station, "Bandit": bandit, "Bandit_laser": bandit_laser,
    "Trebuchet": trebuchet, "Trebuchet_bomb": trebuchet_bomb,
}


if __name__ == "__main__":
    for name, draw in PICTURES.items():
        draw().save(name)
    print(", ".join(PICTURES))
