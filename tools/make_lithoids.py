"""Draws the lithoid ships of the second sector, with their weapons.

They have grown instead of being built: a dark blue crystal in the middle, plates of cracked
stone over it, and long crystals at the stern and the sides. The big ones are several pieces
that only the crystal holds together.

Run it again after changing something: python tools/make_lithoids.py, and then
python tools/make_workshop.py with the names it has printed. All of them point up. Most are
shown smaller than they are drawn, see the scale of their Sprite2D. Where the turrets are is
in their scenes.
"""

import math
import random

import make_boss
from make_new_bosses import canvas, X0
from make_pictures import HOT, WARM, PALE

FIRST = len(make_boss.COLORS)
make_boss.COLORS.extend([
    (40, 34, 30), (78, 68, 53), (112, 99, 77), (148, 132, 102), (186, 169, 133), (222, 208, 174),
    (12, 16, 46), (22, 32, 98), (34, 56, 156), (52, 92, 214), (104, 156, 248), (200, 226, 255)])
S0, S1, S2, S3, S4, S5, B0, B1, B2, B3, B4, B5 = range(FIRST, len(make_boss.COLORS))


# =========================
# STONE AND CRYSTAL
# =========================


def clip(ring, px, py, nx, ny):
    """The part of a convex shape on the side of a line that its normal points away from."""
    result = []
    for (ax, ay), (bx, by) in zip(ring, ring[1:] + ring[:1]):
        a, b = (ax - px) * nx + (ay - py) * ny, (bx - px) * nx + (by - py) * ny
        if a <= 0:
            result.append((ax, ay))
        if a * b < 0:
            t = a / (a - b)
            result.append((ax + (bx - ax) * t, ay + (by - ay) * t))
    return result


def middle_of(ring):
    return sum(x for x, _ in ring) / len(ring), sum(y for _, y in ring) / len(ring)


def shrink(ring, by):
    """Every edge moves to the inside."""
    mx, my = middle_of(ring)
    result = ring
    for (ax, ay), (bx, by_) in zip(ring, ring[1:] + ring[:1]):
        dx, dy = bx - ax, by_ - ay
        length = math.hypot(dx, dy)
        if length < 0.01:
            continue
        nx, ny = dy / length, -dx / length
        if (mx - ax) * nx + (my - ay) * ny > 0:
            nx, ny = -nx, -ny
        result = clip(result, ax - nx * by, ay - ny * by, nx, ny)
        if len(result) < 3:
            return []
    return result


def is_inside(ring, x, y):
    side = [(bx - ax) * (y - ay) - (by - ay) * (x - ax) for (ax, ay), (bx, by) in zip(ring, ring[1:] + ring[:1])]
    return min(side) >= 0 or max(side) <= 0


def outline(c, ring, width, color=X0):
    for a, b in zip(ring, ring[1:] + ring[:1]):
        c.line(a, b, width * 2, color)
        c.circle(*a, width, color)


def crystal(c, x, y, tip_x, tip_y, width, edge=2.6, light=0):
    """A long one that starts at x, y. Its two sides have another color, and its widest place
    is close to the start. Light makes it brighter."""
    dx, dy = tip_x - x, tip_y - y
    length = math.hypot(dx, dy)
    dx, dy = dx / length, dy / length
    nx, ny = -dy, dx
    if nx > 0:
        nx, ny = -nx, -ny

    def at(along, side):
        return x + dx * length * along + nx * side * width / 2, y + dy * length * along + ny * side * width / 2

    ring = [at(0, 0.45), at(0.3, 1), at(0.74, 0.62), at(1, 0), at(0.66, -0.7), at(0.24, -1), at(0, -0.5)]
    outline(c, ring, edge)
    colors = [B1, B2, B3, B4, B5]
    c.poly(ring, colors[light])
    c.poly([at(0, 0.45), at(0.3, 1), at(0.74, 0.62), at(1, 0), at(0.6, 0.12), at(0, 0)], colors[light + 1])
    c.poly([at(0.3, 1), at(0.74, 0.62), at(1, 0), at(0.66, 0.35)], colors[light + 2])
    c.line(at(0.08, 0.02), at(0.93, 0.03), max(width * 0.07, 1), colors[min(light + 3, 4)])


def rock(c, ring, shade, edge=1.6):
    """One plate. Shade is from 0 (away from the light) to 1. The light comes from the front left."""
    if len(ring) < 3:
        return
    colors = [S1, S2, S3, S4]
    tone = min(int(shade * 3), 2)
    outline(c, ring, edge, X0)
    c.poly(ring, colors[tone])
    top = shrink(ring, 2.2)
    if len(top) >= 3:
        c.poly([(x - 0.8, y - 0.8) for x, y in top], colors[tone + 1])
    mx, my = middle_of(ring)
    for a, b in zip(ring, ring[1:] + ring[:1]):
        # Where an edge looks to
        nx, ny = (a[0] + b[0]) / 2 - mx, (a[1] + b[1]) / 2 - my
        if nx + ny * 1.3 < -2 and math.hypot(b[0] - a[0], b[1] - a[1]) > 3:
            pull = lambda p: (p[0] + (mx - p[0]) * 0.1, p[1] + (my - p[1]) * 0.1)
            c.line(pull(a), pull(b), 1.5, S5 if tone else S4)


def chunk(c, ring, cell, seed, missing=0.14, edge=3.2):
    """A piece of the hull: crystal, and stone plates with gaps over it. It has to be convex."""
    r = random.Random(seed)
    outline(c, ring, edge)
    c.poly(ring, B1)
    x0, x1 = min(x for x, _ in ring), max(x for x, _ in ring)
    y0, y1 = min(y for _, y in ring), max(y for _, y in ring)
    # The crystal below, broken into bright and dark pieces
    for _ in range(int((x1 - x0) * (y1 - y0) / cell ** 2 * 3)):
        x, y = r.uniform(x0, x1), r.uniform(y0, y1)
        size, turn = r.uniform(0.35, 0.8) * cell, r.uniform(0, math.tau)
        piece = [(x + math.cos(turn + a) * size * k, y + math.sin(turn + a) * size * k) for a, k in ((0, 1), (2.2, 0.8), (3.9, 0.9))]
        if all(is_inside(ring, *p) for p in piece):
            c.poly(piece, r.choice((B0, B2, B2, B3)))
    spots = []
    row = 0
    y = y0 + cell * 0.35
    while y < y1 + cell * 0.3:
        x = x0 + cell * (0.4 if row % 2 else 0.9) - cell * 0.4
        while x < x1 + cell * 0.4:
            spot = x + r.uniform(-0.3, 0.3) * cell, y + r.uniform(-0.28, 0.28) * cell
            if is_inside(ring, *spot):
                spots.append(spot)
            x += cell
        y += cell * 0.82
        row += 1
    mx, my = middle_of(ring)
    reach = max(math.hypot(x - mx, y - my) for x, y in ring)
    for i, (x, y) in enumerate(spots):
        piece = ring
        for other in spots:
            if other is spots[i]:
                continue
            nx, ny = other[0] - x, other[1] - y
            if nx * nx + ny * ny < (cell * 3) ** 2 and len(piece) >= 3:
                piece = clip(piece, x + nx / 2, y + ny / 2, nx, ny)
        gap = r.uniform(1.6, 3.4) * (1 if cell > 16 else 0.7)
        if r.random() < missing or len(piece) < 3:
            continue
        shade = 0.55 - ((x - mx) + (y - my) * 0.6) / reach * 0.6 + r.uniform(-0.12, 0.12)
        rock(c, shrink(piece, gap), min(max(shade, 0), 0.99), 1.4)


def glow(c, x, y, w, h):
    """What pushes them: light in a crack at the stern."""
    for part, color in ((1, X0), (0.8, B3), (0.5, B4), (0.25, B5)):
        c.poly([(x, y - h / 2 * part), (x + w / 2 * part, y), (x, y + h / 2 * part), (x - w / 2 * part, y)], color)


def muzzle(c, x, y, r):
    """The light at the bow, between two crystals."""
    for part, color in ((1.25, X0), (1, B2), (0.75, B3), (0.5, B4), (0.28, B5)):
        c.poly([(x, y - r * 1.3 * part), (x + r * 0.6 * part, y), (x, y + r * 0.9 * part), (x - r * 0.6 * part, y)], color)


def port(c, x, y, r):
    """The only warm color on them: where they fire from."""
    for part, color in ((1, X0), (0.72, HOT), (0.36, WARM)):
        c.circle(x, y, r * part, color)


# =========================
# THE SHIPS
# =========================


def shard():
    """Fighter. A single crystal with stone on its back."""
    c = canvas(42, 58)
    crystal(c, 14, 38, 8, 55, 8, 1.6)
    crystal(c, 28, 38, 35, 53, 8, 1.6)
    crystal(c, 21, 42, 21, 56, 8, 1.6, 1)
    crystal(c, 21, 44, 21, 3, 17, 1.7, 1)
    for ring, shade in (([(11, 27), (17, 19), (19, 31), (16, 43), (10, 40)], 0.8), ([(31, 30), (26, 22), (23, 33), (26, 44), (32, 41)], 0.3),
                        ([(19, 35), (23, 35), (25, 42), (21, 47), (17, 42)], 0.6)):
        rock(c, ring, shade, 1.4)
    port(c, 21, 21, 2.6)
    return c


def flint():
    """Attack ship. One long piece, and most of its crystals are at the stern."""
    c = canvas(104, 212)
    for x, y, tx, ty, w, light in ((60, 140, 74, 208, 17, 0), (34, 138, 22, 196, 15, 0), (47, 146, 44, 209, 20, 1),
                                   (76, 92, 98, 160, 17, 0), (28, 104, 8, 160, 14, 0), (37, 66, 32, 10, 15, 1), (62, 64, 70, 24, 14, 0)):
        crystal(c, x, y, tx, ty, w, 2.6, light)
    muzzle(c, 50, 40, 15)
    chunk(c, [(34, 48), (64, 44), (78, 74), (70, 104), (28, 106), (22, 76)], 17, 5, 0.2, 2.8)
    chunk(c, [(30, 100), (74, 96), (82, 122), (68, 152), (36, 154), (22, 128)], 17, 8, 0.2, 2.8)
    return c


def basalt():
    """Frigate. Two pieces that bare crystal holds together."""
    c = canvas(150, 304)
    for x, y, tx, ty, w, light in ((78, 226, 80, 299, 25, 1), (54, 218, 38, 280, 20, 0), (102, 214, 118, 284, 20, 0),
                                   (112, 176, 140, 246, 21, 0), (32, 186, 10, 244, 18, 0), (112, 92, 134, 150, 18, 0), (36, 84, 14, 134, 16, 0),
                                   (54, 56, 48, 5, 18, 1), (88, 54, 98, 18, 17, 0)):
        crystal(c, x, y, tx, ty, w, 3, light)
    muzzle(c, 71, 42, 19)
    chunk(c, [(54, 104), (98, 100), (104, 176), (48, 180)], 20, 31, 1, 3)
    chunk(c, [(46, 46), (92, 40), (118, 68), (116, 110), (90, 132), (40, 126), (28, 80)], 20, 12, 0.18, 3)
    chunk(c, [(46, 158), (104, 150), (126, 178), (120, 218), (92, 238), (46, 234), (26, 206)], 20, 23, 0.2, 3)
    return c


def obelisk():
    """Artillery. Four small pieces around one crystal as long as the ship, open at the front."""
    c = canvas(136, 340)
    crystal(c, 68, 268, 68, 334, 26, 2.8, 1)
    for x, y, tx, ty, w, light in ((48, 262, 34, 326, 18, 0), (88, 262, 104, 320, 18, 0), (36, 206, 14, 270, 16, 0), (100, 196, 123, 256, 16, 0)):
        crystal(c, x, y, tx, ty, w, 2.8, light)
    # The barrel
    c.poly([(52, 280), (52, 40), (84, 40), (84, 280)], X0)
    for x, w, color in ((55, 26, B1), (58, 20, B2), (63, 10, B3), (66, 4, B5)):
        c.rect(x, 30, w, 248, color)
    crystal(c, 50, 76, 58, 3, 19, 2.8, 1)
    crystal(c, 86, 76, 78, 3, 19, 2.8, 0)
    for i, (ring) in enumerate((
            [(34, 60), (57, 52), (58, 112), (36, 112)], [(102, 60), (79, 52), (78, 112), (100, 112)],
            [(36, 124), (58, 122), (57, 178), (32, 172)], [(100, 124), (78, 122), (79, 178), (104, 172)],
            [(28, 188), (56, 188), (56, 262), (40, 268), (26, 238)], [(108, 188), (80, 188), (80, 262), (96, 268), (110, 238)])):
        chunk(c, ring, 19, 40 + i, 0.08, 2.8)
    chunk(c, [(48, 246), (88, 246), (94, 268), (80, 284), (56, 284), (42, 268)], 19, 51, 0.05, 2.8)
    for y in range(70, 236, 24):
        c.rect(62, y, 12, 5, X0)
        c.rect(63.5, y + 1.2, 9, 2.6, HOT if y < 140 else B4)
    return c


def monolith():
    """Tank. Three thick slabs, behind a wall of its own, see monolith_plate."""
    c = canvas(176, 232)
    for x, y, tx, ty, w, light in ((88, 158, 90, 227, 26, 1), (62, 158, 48, 216, 21, 0), (116, 156, 134, 220, 21, 0),
                                   (28, 124, 10, 182, 20, 0), (148, 118, 167, 178, 20, 0)):
        crystal(c, x, y, tx, ty, w, 3, light)
    chunk(c, [(66, 40), (122, 40), (126, 150), (52, 150)], 24, 61, 1, 3.2)
    chunk(c, [(32, 22), (100, 12), (110, 60), (100, 98), (28, 94), (18, 60)], 27, 71, 0.06, 3.4)
    chunk(c, [(118, 16), (152, 42), (160, 86), (150, 112), (110, 92)], 25, 74, 0.1, 3.4)
    chunk(c, [(26, 106), (100, 110), (146, 128), (128, 168), (56, 172), (22, 138)], 27, 73, 0.06, 3.4)
    return c


def monolith_plate():
    """Nothing but stone, three layers of it."""
    c = canvas(264, 62)
    for ring, seed in (([(6, 40), (34, 20), (92, 8), (96, 42), (44, 58), (14, 58)], 3), ([(258, 40), (230, 20), (172, 8), (168, 42), (220, 58), (250, 58)], 4),
                       ([(84, 6), (132, 2), (180, 6), (184, 40), (132, 46), (80, 40)], 9)):
        chunk(c, ring, 25, seed, 0, 3)
    return c


def geode():
    """Carrier. A broken geode, open at the front: stone outside, and crystals around the hole
    that the fighters come out of."""
    c = canvas(300, 440)
    m, y0 = 150, 196
    for x, y, tx, ty, w, light in ((150, 322, 152, 434, 40, 1), (112, 318, 88, 412, 31, 0), (190, 316, 216, 404, 31, 0),
                                   (58, 250, 22, 344, 28, 0), (244, 240, 281, 336, 28, 0), (76, 92, 66, 8, 28, 1), (224, 96, 238, 24, 26, 0)):
        crystal(c, x, y, tx, ty, w, 3.6, light)
    around = lambda angle, rx, ry: (m + math.cos(angle) * rx, y0 + math.sin(angle) * ry)
    # From the gap at the front all around to it
    arc = lambda part: -math.pi / 2 + 0.5 + part * (math.tau - 1.0)
    c.poly([around(arc(i / 40), 112, 140) for i in range(41)] + [around(arc(1 - i / 40), 66, 88) for i in range(41)], X0)
    c.poly([around(arc(i / 40), 108, 136) for i in range(41)] + [around(arc(1 - i / 40), 62, 84) for i in range(41)], B1)
    hole = [around(i * math.tau / 40, 64, 86) for i in range(40)]
    c.poly(hole, X0)
    c.poly([around(i * math.tau / 40, 58, 80) for i in range(40)], B0)
    r = random.Random(6)
    for i in range(17):
        angle = arc((i + 0.5) / 17) + r.uniform(-0.05, 0.05)
        deep = r.uniform(0.3, 0.6)
        crystal(c, *around(angle, 70, 92), *around(angle + r.uniform(-0.1, 0.1), 66 * deep, 88 * deep), r.uniform(15, 22), 1.8,
                1 if math.sin(angle) + math.cos(angle) > 0 else 0)
    for i, (a, b, k) in enumerate(((0.0, 0.17, 1.0), (0.185, 0.35, 1.12), (0.365, 0.49, 1.02), (0.51, 0.655, 1.1), (0.67, 0.83, 1.04), (0.845, 1.0, 1.1))):
        a, b = arc(a), arc(b)
        chunk(c, [around(a, 74, 98), around(a, 116 * k, 146 * k), around(a + (b - a) * 0.5, 128 * k, 158 * k), around(b, 116 * k, 146 * k), around(b, 74, 98)],
              23, 100 + i, 0.16, 3.6)
    return c


def cairn():
    """Drone carrier. One boulder, already cracked into the six pieces that become Shards. It has
    no engine and no weapon, only light in the cracks."""
    c = canvas(300, 320)
    for x, y, tx, ty, w, light in ((216, 70, 254, 22, 30, 1), (246, 214, 291, 244, 26, 0), (70, 232, 30, 284, 32, 0), (92, 246, 74, 307, 24, 1), (52, 96, 14, 72, 24, 0)):
        crystal(c, x, y, tx, ty, w, 3.6, light)
    ring = [(96, 28), (168, 14), (232, 46), (276, 112), (280, 186), (244, 262), (176, 302), (104, 294), (44, 238), (20, 160), (38, 82)]
    chunk(c, ring, 46, 311, 0, 4.6)
    # From the middle to the edge, never straight
    m = (150, 160)
    cracks = ([m, (134, 122), (144, 84), (130, 50), (136, 24)], [m, (186, 134), (190, 98), (222, 76), (250, 74)], [m, (194, 166), (228, 156), (252, 168), (278, 160)],
              [m, (172, 202), (188, 232), (184, 262), (206, 284)], [m, (122, 196), (106, 222), (84, 232), (68, 260)], [m, (108, 154), (82, 160), (52, 148), (24, 146)])
    for width, color in ((17, X0), (12, B2), (8, B3), (3, B5)):
        for crack in cracks:
            for i, (a, b) in enumerate(zip(crack, crack[1:])):
                c.line(a, b, max(width * (1 - i * 0.17), 1), color)
    muzzle(c, *m, 17)
    return c


def colossus():
    """Flagship. Three pieces as big as ships of their own, and a barrel through all of them."""
    c = canvas(380, 760)
    m = 190
    for x, y, tx, ty, w, light in ((188, 600, 192, 752, 56, 1), (140, 594, 108, 726, 42, 0), (240, 592, 278, 716, 42, 0), (96, 540, 50, 664, 40, 0), (292, 530, 340, 650, 40, 0),
                                   (72, 330, 22, 452, 36, 0), (306, 310, 358, 420, 36, 0), (92, 186, 48, 276, 30, 0), (292, 170, 330, 262, 30, 0),
                                   (112, 106, 94, 26, 34, 1), (268, 104, 292, 44, 32, 0)):
        crystal(c, x, y, tx, ty, w, 4.4, light)
    # Bare crystal between the pieces
    chunk(c, [(m - 66, 180), (m + 62, 176), (m + 72, 460), (m - 70, 466)], 44, 203, 1, 4.4)
    chunk(c, [(114, 78), (250, 70), (296, 112), (300, 176), (270, 218), (106, 226), (74, 176), (80, 114)], 31, 201, 0.17, 4.4)
    chunk(c, [(86, 262), (296, 250), (318, 292), (308, 352), (276, 384), (100, 392), (62, 350), (60, 298)], 32, 215, 0.2, 4.4)
    chunk(c, [(104, 432), (292, 424), (334, 462), (338, 530), (300, 594), (236, 622), (136, 624), (76, 588), (46, 524), (56, 464)], 34, 233, 0.17, 4.4)
    # The barrel lies on top
    muzzle(c, m, 60, 34)
    c.poly([(m - 19, 490), (m - 19, 70), (m + 19, 70), (m + 19, 490)], X0)
    for x, w, color in ((14, 28, B1), (11, 22, B2), (6, 12, B3), (2.5, 5, B5)):
        c.rect(m - x, 60, w, 426, color)
    crystal(c, m - 24, 116, m - 13, 4, 30, 4, 1)
    crystal(c, m + 24, 116, m + 13, 14, 30, 4, 0)
    for y in range(116, 460, 36):
        c.rect(m - 15, y, 30, 8, X0)
        c.rect(m - 12, y + 2, 24, 4, HOT if y < 230 else B4)
    chunk(c, [(m - 30, 456), (m + 30, 456), (m + 44, 490), (m + 26, 526), (m - 26, 526), (m - 44, 490)], 22, 240, 0, 4)
    return c


# =========================
# WHAT IS ON THEM
# =========================


def ball(c, x, y, r):
    """The round base of a weapon, of eight stones. Its middle is where it turns."""
    c.circle(x, y, r, X0)
    for i in range(8):
        a, b = (i - 0.42) * math.tau / 8, (i + 0.42) * math.tau / 8
        at = lambda angle, part: (x + math.cos(angle) * r * part, y + math.sin(angle) * r * part)
        c.poly([at(a, 0.5), at(a, 0.88), at(b, 0.88), at(b, 0.5)], (S2, S1, S2, S3, S4, S4, S4, S3)[i])
    c.circle(x, y, r * 0.44, X0)
    c.circle(x, y, r * 0.32, B3)
    c.circle(x - r * 0.08, y - r * 0.08, r * 0.15, B5)


def small_gun():
    """17 px wide, like all small ones."""
    c = canvas(17, 34)
    c.rect(5.5, 2, 6, 22, X0)
    c.rect(6.7, 3, 3.6, 20, S3)
    c.rect(6.7, 3, 1.4, 20, S5)
    c.rect(6.7, 3, 3.6, 3, HOT)
    for y in (9, 14):
        c.rect(5, y, 7, 2.4, X0)
    ball(c, 8.5, 25.5, 7.5)
    return c


def cannon():
    """Two barrels of stone with crystal between them."""
    c = canvas(29, 56)
    crystal(c, 14.5, 38, 14.5, 9, 8, 1.4, 2)
    for x in (6, 17):
        c.rect(x, 3, 6, 34, X0)
        c.rect(x + 1.3, 4.3, 3.6, 32, S3)
        c.rect(x + 1.3, 4.3, 1.3, 32, S5)
        c.rect(x + 1.3, 4.3, 3.6, 4, HOT)
        for y in (14, 22, 30):
            c.rect(x - 0.6, y, 7.2, 2.4, X0)
    ball(c, 14.5, 43.5, 11)
    return c


def turret():
    """What a cannon stands on when it is a part of its own."""
    c = canvas(64, 64)
    m = 32
    c.circle(m, m, 31, X0)
    for i in range(9):
        a, b = (i - 0.44) * math.tau / 9, (i + 0.44) * math.tau / 9
        at = lambda angle, r: (m + math.cos(angle) * r, m + math.sin(angle) * r)
        shade = 0.5 - (math.cos(i * math.tau / 9) + math.sin(i * math.tau / 9)) * 0.35
        rock(c, [at(a, 18), at(a, 28), at((a + b) / 2, 29.5), at(b, 28), at(b, 18)], min(max(shade, 0), 0.99), 0.8)
    c.circle(m, m, 17, X0)
    c.circle(m, m, 14.5, B1)
    c.poly([(m - 10, m + 2), (m - 2, m - 11), (m + 3, m - 2)], B2)
    c.poly([(m + 2, m + 10), (m + 11, m - 3), (m + 3, m)], B2)
    return c


def guard():
    """Small, and only against missiles and craft. Turns around its middle."""
    c = canvas(32, 44)
    for x in (9, 19):
        c.rect(x, 3, 4, 20, X0)
        c.rect(x + 1, 4, 2, 18, S4)
        c.rect(x + 1, 4, 2, 3, HOT)
    ball(c, 16, 22, 11)
    crystal(c, 16, 32, 16, 42, 7, 1.2, 1)
    return c


def spike():
    """Their missile: a long stone with a crystal at its tip. It only hits, it doesn't explode."""
    c = canvas(20, 52)
    crystal(c, 6, 36, 2, 49, 5, 1.2)
    crystal(c, 14, 36, 18, 49, 5, 1.2)
    crystal(c, 10, 30, 10, 2, 11, 1.5, 1)
    rock(c, [(5, 19), (10, 23), (15, 19), (16, 32), (13, 42), (7, 42), (4, 32)], 0.6, 1.6)
    c.rect(8.4, 40, 3.2, 6, HOT)
    c.rect(9.2, 41, 1.6, 4, PALE)
    return c


def slug():
    """What their guns fire: a splinter of stone, still hot at the back. Points right, like all shots."""
    c = canvas(26, 10)
    c.poly([(0, 5), (7, 2), (9, 5), (7, 8)], HOT)
    c.poly([(7, 1), (17, 0.5), (26, 5), (17, 9.5), (7, 9)], X0)
    c.poly([(8, 2.2), (16.5, 1.8), (23.6, 5), (16.5, 8.2), (8, 7.8)], S3)
    c.poly([(8, 2.2), (16.5, 1.8), (23.6, 5), (12, 4.4)], S5)
    return c


PICTURES = {
    "Shard": shard, "Flint": flint, "Basalt": basalt, "Obelisk": obelisk, "Monolith": monolith, "Monolith_plate": monolith_plate,
    "Geode": geode, "Cairn": cairn, "Colossus": colossus,
    "Lithoid_gun": small_gun, "Lithoid_cannon": cannon, "Lithoid_turret": turret, "Lithoid_guard": guard, "Lithoid_slug": slug,
    "Spike": spike,
}


if __name__ == "__main__":
    for name, draw in PICTURES.items():
        draw().save(name)
    print(" ".join(PICTURES))
