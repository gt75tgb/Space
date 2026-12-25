"""Draws The Flagship, The Kraken and The Ring, the second bosses of the three sectors.

Run it again after changing something here: python tools/make_new_bosses.py
And then their Workshop versions: python tools/make_workshop.py with the names it has printed.
All of them point up. Where the parts of a boss are is in its scripts: Flagship.cs, Kraken.cs
and RingHull.cs, and for the turrets of the ring in data/EncounterDatabase.tres.
"""

import math
import random

import make_boss
import make_pictures
from make_boss import HOLE, plate, block
from make_pictures import (
    BLACK, D1, D2, D3, D4, L1, L2, L3, R1, R2, R3, HOT, WARM, PALE, GOLD, GRAY, K2, WHITE,
    both, both_rect, both_circle, middle, outlined, on_hull, engine)

# The skin of the Hive, and what glows in the deep
FIRST = len(make_boss.COLORS)
make_boss.COLORS.extend([
    (18, 15, 17), (28, 37, 20), (40, 52, 26), (66, 84, 40), (90, 112, 52), (120, 150, 60),
    (150, 140, 96), (196, 186, 140), (92, 20, 18), (200, 60, 40), (245, 92, 62),
    (74, 30, 52), (120, 48, 70), (176, 84, 96), (226, 142, 132),
    (16, 30, 34), (26, 48, 52), (38, 70, 72), (58, 98, 94),
    (58, 24, 104), (110, 48, 190), (176, 96, 255), (226, 190, 255), (12, 6, 22),
])
(X0, X1, X2, X3, X4, X5, BONE1, BONE2, F0, F1, F2, W1, W2, W3, W4, A1, A2, A3, A4,
 V1, V2, V3, V4, V0) = range(FIRST, len(make_boss.COLORS))


def canvas(w, h):
    # Asked every time, because the Workshop style exchanges it
    return make_boss.Canvas(w, h)


def both_plate(c, points, *look):
    plate(c, points, *look)
    plate(c, [(c.w - x, y) for x, y in points], *look)


def seams(c, lines, color=D2, width=2):
    """Lines between plates, only where there is hull."""
    on_hull(c, lambda p: [p.line(a, b, width, color) for a, b in lines])


def both_seams(c, lines, color=D2, width=2):
    seams(c, lines + [((c.w - a[0], a[1]), (c.w - b[0], b[1])) for a, b in lines], color, width)


def windows(c, x, y, count, step=7, color=WARM, down=False):
    for i in range(count):
        if (i * 7 + int(x)) % 5 != 3:
            c.rect(x + (0 if down else i * step), y + (i * step if down else 0), 3, 3, color)


def lamp(c, x, y, r, dark, normal, bright):
    c.circle(x, y, r, BLACK)
    c.circle(x, y, r * 0.78, dark)
    c.circle(x, y, r * 0.54, normal)
    c.circle(x, y, r * 0.26, bright)


def turret_ring(c, x, y, r):
    c.circle(x, y, r, BLACK)
    c.circle(x, y, r - 3, L1)
    c.circle(x, y, r - 6, D2)
    c.circle(x, y, r - 10, BLACK)
    c.circle(x, y, r - 12, D1)


def smooth(points, steps=6, is_open=False):
    """A soft curve through all points, for everything that has grown."""
    result, n = [], len(points)
    for i in range(n - 1 if is_open else n):
        if is_open:
            a, b, c, d = points[max(i - 1, 0)], points[i], points[i + 1], points[min(i + 2, n - 1)]
        else:
            a, b, c, d = points[i - 1], points[i], points[(i + 1) % n], points[(i + 2) % n]
        for step in range(steps):
            t = step / steps
            result.append(tuple(0.5 * (2 * q + (r - p) * t + (2 * p - 5 * q + 4 * r - s) * t * t + (3 * q - p - 3 * r + s) * t ** 3)
                                for p, q, r, s in zip(a, b, c, d)))
    if is_open:
        result.append(points[-1])
    return result


def skin(c, points, colors, outline=5, steps=6):
    """Rings from dark to light inside of a black line. Each color is one more step to the inside."""
    ring = smooth(points, steps)
    f = getattr(c, "f", 1)
    left, top = min(x for x, _ in ring) - 2, min(y for _, y in ring) - 2
    w, h = math.ceil(max(x for x, _ in ring) - left) + 3, math.ceil(max(y for _, y in ring) - top) + 3
    ring = [(x - left, y - top) for x, y in ring]
    shape, paint = canvas(w, h), canvas(w, h)
    shape.poly(ring, 1)
    paint.poly(ring, colors[-1][0])
    # Every line covers the inner part of the one before
    depths, depth = [(X0, outline)], outline
    for color, width in colors[:-1]:
        depth += width
        depths.append((color, depth))
    for color, depth in reversed(depths):
        for start, end in zip(ring, ring[1:] + ring[:1]):
            paint.line(start, end, depth * 2, color)
            paint.circle(*start, depth, color)
    x0, y0 = round(left * f), round(top * f)
    for y in range(h * f):
        if not 0 <= y + y0 < c.h * f:
            continue
        target, mask, source = c.rows[y + y0], shape.rows[y], paint.rows[y]
        for x in range(max(-x0, 0), min(w * f, c.w * f - x0)):
            if mask[x]:
                target[x + x0] = source[x]


def mirrored(c, half):
    """Half is the right side from top to bottom, seen from the middle."""
    m = c.w / 2
    return [(m + x, y) for x, y in half] + [(m - x, y) for x, y in half[::-1] if x]


def both_skin(c, points, colors, outline=5):
    skin(c, points, colors, outline)
    skin(c, [(c.w - x, y) for x, y in points], colors, outline)


# =========================
# THE FLAGSHIP
# =========================


def flagship():
    """Three hulls next to each other, each with a hangar of its own. The game draws the craft."""
    c = canvas(480, 620)
    # What holds the three together
    for top, h in ((232, 74), (420, 64)):
        plate(c, block(92, top, 296, h, 10), D2, L1, D1, 5)
        for x in range(150, 330, 12):
            c.rect(x, top + 16, 5, h - 32, BLACK)
        both_rect(c, 138, top + 10, 40, 6, R2)
    both(c, [(150, 306), (176, 306), (176, 420), (150, 420)], BLACK)
    both(c, [(155, 306), (171, 306), (171, 420), (155, 420)], D1)
    for y in range(312, 420, 18):
        both(c, [(155, y), (171, y + 8), (171, y + 12), (155, y + 4)], D4)

    # The two outer hulls
    side = [(84, 118), (118, 132), (142, 176), (146, 250), (146, 470), (132, 524), (112, 566), (54, 566), (34, 520), (18, 452),
            (18, 214), (34, 154)]
    both_plate(c, side, D3, L1, D1, 6)
    both_plate(c, [(84, 128), (108, 140), (124, 170), (44, 170), (60, 140)], L1, L3, D2, 4)
    both(c, [(72, 146), (96, 146), (102, 158), (66, 158)], BLACK)
    both(c, [(75, 149), (93, 149), (97, 155), (71, 155)], HOT)
    both_seams(c, [((18, 250), (44, 250)), ((18, 320), (44, 320)), ((18, 390), (44, 390)), ((122, 330), (146, 330)), ((122, 400), (146, 400))])
    # Their decks, open to the front
    both_rect(c, 40, 176, 88, 262, BLACK)
    both_rect(c, 45, 181, 78, 252, D1)
    both_rect(c, 45, 181, 78, 6, HOT)
    both_rect(c, 45, 427, 78, 6, WARM)
    for y in range(198, 420, 26):
        both_rect(c, 82, y, 4, 14, GRAY)
    both_rect(c, 47, 190, 3, 236, R2)
    both_rect(c, 118, 190, 3, 236, R2)
    for y in (196, 262, 332):
        windows(c, 26, y, 6, 8, WARM, True)
        windows(c, c.w - 29, y, 6, 8, WARM, True)
    on_hull(c, lambda p: both(p, [(18, 440), (44, 440), (40, 452), (18, 456)], R2))
    on_hull(c, lambda p: both(p, [(18, 464), (40, 460), (38, 472), (18, 478)], R1))
    # Behind the decks
    both_plate(c, block(48, 450, 72, 60, 10), D4, L2, D2, 4)
    for y in (464, 478, 492):
        both_rect(c, 58, y, 52, 6, BLACK)
        both_rect(c, 60, y + 1, 48, 3, R2)
    for x in (62, 92):
        engine(c, x + 7, 560, 26, 18)
        engine(c, c.w - x - 7, 560, 26, 18)

    # The long hull in the middle
    half = [(0, 6), (22, 18), (40, 58), (62, 92), (72, 140), (72, 500), (58, 560), (46, 598), (0, 598)]
    outlined(c, half, D3, L1, D1, 7)
    outlined(c, [(0, 22), (14, 32), (28, 66), (46, 100), (54, 140), (54, 252), (0, 252)], D4, L2, D2, 4)
    # The bow, where the captain wants everybody to look
    middle(c, [(0, 32), (9, 40), (16, 62), (0, 74)], BLACK)
    middle(c, [(0, 38), (6, 44), (11, 60), (0, 68)], R3)
    middle(c, [(0, 44), (3, 48), (6, 58), (0, 62)], PALE)
    # Its deck, for the bombers
    middle(c, [(0, 84), (34, 92), (46, 116), (46, 244), (0, 244)], BLACK)
    middle(c, [(0, 90), (31, 97), (41, 118), (41, 239), (0, 239)], D1)
    middle(c, [(0, 90), (31, 97), (34, 103), (0, 97)], HOT)
    middle(c, [(0, 233), (41, 233), (41, 239), (0, 239)], WARM)
    for y in range(106, 230, 24):
        c.rect(238, y, 4, 12, GRAY)
    # The tower of the admiral
    outlined(c, [(0, 262), (40, 270), (60, 300), (60, 398), (44, 432), (0, 440)], D4, L2, D2, 5)
    outlined(c, [(0, 278), (28, 284), (42, 308), (42, 376), (26, 402), (0, 408)], L1, L3, D3, 4)
    middle(c, [(0, 296), (24, 300), (32, 314), (0, 310)], BLACK)
    windows(c, 212, 303, 8, 7, PALE)
    lamp(c, 240, 350, 26, R1, R3, PALE)
    for i in range(6):
        angle = i * math.tau / 6
        c.line((240 + math.cos(angle) * 28, 350 + math.sin(angle) * 28), (240 + math.cos(angle) * 36, 350 + math.sin(angle) * 36), 6, GOLD)
    middle(c, [(0, 390), (12, 392), (12, 398), (0, 398)], GOLD)
    # Masts, one for each hangar
    for x, top in ((188, 268), (292, 268), (240, 252)):
        c.rect(x - 3, top, 6, 42, BLACK)
        c.rect(x - 1, top + 2, 2, 38, K2)
        c.circle(x, top, 6, BLACK)
        c.circle(x, top, 4, HOT)
    # The stern
    middle(c, [(0, 452), (44, 456), (50, 476), (44, 548), (0, 552)], BLACK)
    middle(c, [(0, 456), (40, 460), (45, 476), (40, 544), (0, 548)], D2)
    for y in range(466, 544, 13):
        middle(c, [(0, y), (32, y + 1), (32, y + 7), (0, y + 8)], D1)
        middle(c, [(0, y + 3), (20, y + 3), (20, y + 5), (0, y + 5)], WARM)
    on_hull(c, lambda p: both(p, [(166, 130), (184, 130), (184, 160), (166, 174)], R2))
    on_hull(c, lambda p: both(p, [(166, 182), (184, 168), (184, 178), (166, 192)], R1))
    for x in (212, 240, 268):
        engine(c, x, 592, 24, 20)
    # Four small guns
    for x, y in ((186, 222), (190, 470)):
        turret_ring(c, x, y, 15)
        turret_ring(c, c.w - x, y, 15)
    return c


def flagship_part(x, y, w, h):
    """Only one of its hangars, for the list before the fight."""
    c = canvas(w, h)
    c.paste(flagship(), -x, -y)
    return c


def flagship_wreck(w, h, seed):
    """What is left of one of its decks."""
    c = canvas(w, h)
    c.rect(4, 4, w - 8, h - 8, BLACK)
    c.rect(10, 10, w - 20, h - 20, HOLE)
    rng = random.Random(seed)
    for _ in range(h // 10):
        x, y, r = rng.randrange(14, w - 14), rng.randrange(16, h - 18), rng.randrange(6, 19)
        c.ngon(x, y, r, rng.choice((5, 6, 7)), rng.choice((D1, D1, D2, BLACK, HOLE)), rng.random() * 3)
    # Beams that hang in from both sides
    for i in range(h // 50):
        y, left = 24 + i * 50, i % 2 == 0
        a = (10 if left else w - 10, y)
        b = (w * (0.6 if left else 0.4), y + rng.randrange(-24, 30))
        for width, color in ((9, BLACK), (5, D4), (2, L2)):
            c.line(a, b, width, color)
    for i, r in enumerate((12, 15, 10)):
        x, y = w * (0.44, 0.64, 0.34)[i], h * (0.22, 0.5, 0.77)[i]
        for part, sides, color, turn in ((1, 7, R1, 0.4), (0.62, 6, R3, 0.8), (0.3, 5, WARM, 0)):
            c.ngon(x, y, r * part, sides, color, turn)
    for x in range(8, w - 8, 14):
        c.poly([(x, 2), (x + 8, 2), (x + 4, 12 + x % 9)], D3)
        c.poly([(x, h - 2), (x + 9, h - 2), (x + 4, h - 14 - x % 7)], D3)
    return c


# =========================
# THE KRAKEN
# =========================


GREEN = [(X2, 5), (X3, 16), (X4, 0)]
KRAKEN_JOINTS = ((104, 74), (66, 108), (50, 156))


def kraken_body():
    """Points at its prey with the mouth, the arms sit around that."""
    c = canvas(330, 450)
    # Fins at the end of its body
    both_skin(c, [(92, 300), (40, 330), (12, 392), (30, 408), (72, 392), (120, 410), (140, 360)], [(X1, 5), (X2, 9), (X3, 0)])
    for a, b in (((92, 336), (34, 392)), ((104, 356), (70, 386))):
        both_seams(c, [(a, b)], X1, 4)
    # The body, soft and full of plates
    skin(c, mirrored(c, [(0, 120), (60, 130), (104, 190), (112, 262), (92, 340), (54, 402), (22, 436), (0, 442)]), GREEN, 7)
    for y, half in ((236, 84), (278, 82), (318, 70), (354, 52), (384, 32)):
        middle(c, [(0, y - 24), (half * 0.6, y - 14), (half, y + 2), (half - 4, y + 12), (half * 0.6, y), (0, y - 10)], X2)
        middle(c, [(0, y - 24), (half * 0.6, y - 14), (half, y + 2), (half, y + 5), (half * 0.6, y - 10), (0, y - 20)], X5)
    # Glowing spots along the sides
    for x, y, r in ((84, 232, 9), (78, 272, 8), (88, 310, 7), (102, 344, 6)):
        both_circle(c, x, y, r, X0)
        both_circle(c, x, y, r - 2.5, F1)
        both_circle(c, x, y, r - 5, WARM)
    # Where the arms begin
    for x, y in KRAKEN_JOINTS:
        both_circle(c, x, y, 25, X0)
        both_circle(c, x, y, 20, X2)
        both_circle(c, x, y, 14, W1)
        both_circle(c, x, y, 8, W2)
    # The head
    skin(c, mirrored(c, [(0, 44), (40, 52), (68, 88), (70, 134), (46, 176), (0, 190)]), [(X2, 5), (X3, 11), (X4, 0)], 6)
    both_skin(c, [(112, 58), (92, 30), (96, 6), (110, 26), (132, 54)], [(BONE1, 4), (BONE2, 0)], 4)
    both(c, [(118, 122), (150, 136), (146, 152), (114, 144)], X0)
    both(c, [(121, 126), (145, 138), (143, 147), (118, 140)], F1)
    both(c, [(126, 131), (138, 137), (136, 142), (124, 137)], WARM)
    # The mouth
    skin(c, mirrored(c, [(0, 34), (28, 46), (38, 72), (24, 98), (0, 106)]), [(F0, 5), (W1, 8), (X0, 0)], 6)
    for i in range(12):
        angle = i * math.tau / 12 + 0.26
        x, y = 165 + math.cos(angle) * 31, 71 + math.sin(angle) * 30
        c.poly([(x - math.sin(angle) * 6, y + math.cos(angle) * 6), (x + math.sin(angle) * 6, y - math.cos(angle) * 6),
                (165 + math.cos(angle) * 13, 71 + math.sin(angle) * 12)], BONE2)
    c.circle(165, 71, 8, F1)
    c.circle(165, 71, 4, WARM)
    return c


def kraken_arm():
    """One piece of an arm. The game puts them in a row, see KrakenArms.cs."""
    c = canvas(70, 78)
    skin(c, mirrored(c, [(0, 2), (20, 6), (31, 26), (32, 52), (22, 72), (0, 76)]), [(X2, 5), (X3, 9), (X4, 0)], 5)
    middle(c, [(0, 14), (18, 24), (22, 36), (0, 26)], X5)
    middle(c, [(0, 19), (18, 29), (22, 36), (0, 28)], X3)
    middle(c, [(0, 42), (17, 50), (20, 60), (0, 52)], X2)
    for y in (30, 50):
        both_circle(c, 8, y, 6, X0)
        both_circle(c, 8, y, 3.5, W3)
    return c


def kraken_claw():
    """The end of an arm, and the only part of it that can be hit."""
    c = canvas(132, 150)
    both_skin(c, [(48, 92), (14, 70), (6, 34), (22, 4), (28, 14), (24, 42), (40, 62), (62, 76)], [(BONE1, 5), (BONE2, 0)], 5)
    skin(c, [(58, 84), (56, 40), (66, 10), (76, 40), (74, 84)], [(BONE1, 4), (BONE2, 0)], 5)
    skin(c, mirrored(c, [(0, 62), (26, 68), (40, 96), (34, 128), (18, 146), (0, 148)]), [(X2, 5), (X3, 10), (X4, 0)], 6)
    lamp(c, 66, 104, 19, F0, F2, PALE)
    both(c, [(34, 118), (44, 126), (40, 134), (32, 126)], X1)
    return c


# =========================
# THE RING
# =========================


# The ring is so big that everybody is inside of it. One section is an eighth.
RING_IN, RING_OUT, RING_HALF = 1860, 2210, math.radians(22.1)
RING_SIZE = (1704, 516)


def ring_section(is_lost=False):
    """The outside is up. The middle of the ring is far below the picture. Its turrets and its
    generator are enemies with pictures of their own, the same ones as on the Capital ship."""
    c = canvas(*RING_SIZE)
    rng = random.Random(3)
    cx, cy = c.w / 2, RING_OUT + 12

    def at(r, a):
        return cx + r * math.sin(a), cy - r * math.cos(a)

    def band(r1, r2, a1, a2, steps=14):
        turns = [a1 + (a2 - a1) * i / steps for i in range(steps + 1)]
        return [at(r2, a) for a in turns] + [at(r1, a) for a in reversed(turns)]

    def deg(value):
        return math.radians(value)

    # The hull, darker toward the outside
    c.poly(band(RING_IN, RING_OUT, -RING_HALF, RING_HALF, 40), BLACK)
    c.poly(band(RING_IN + 9, RING_OUT - 9, -RING_HALF + 0.004, RING_HALF - 0.004, 40), D2)
    c.poly(band(RING_IN + 9, RING_IN + 16, -RING_HALF + 0.004, RING_HALF - 0.004, 40), L2)
    # Thick plates on the outside
    for i in range(9):
        left = -21.45 + i * 4.767
        plate(c, band(2106, 2194, deg(left + 0.13), deg(left + 4.63), 6), (D3, L1, D4)[i % 3], (L1, L3, L2)[i % 3], D1, 5)
        plate(c, band(2126, 2170, deg(left + 0.93), deg(left + 3.83), 5), (D2, D4, D3)[i % 3], None, L1, 3)
    # Long decks
    for r1, r2, count, shades in ((2020, 2098, 8, (D3, D4)), (1946, 2014, 11, (D2, D3, D4))):
        wide = 42.8 / count
        for i in range(count):
            left = -21.4 + i * wide
            shade = rng.choice(shades)
            plate(c, band(r1, r2, deg(left + 0.1), deg(left + wide - 0.1), 6), shade, shade + 1, D1, 3)
    for r, start, end in ((2002, -20.7, 20.7), (2086, -20, 20), (2036, -20.7, 20.7)):
        a = start
        while a < end:
            for _ in range(rng.randrange(3, 8)):
                x, y = at(r, deg(a))
                if rng.random() < 0.8:
                    c.rect(x - 2, y - 2, 5, 5, WARM if rng.random() < 0.8 else PALE)
                a += 0.25
            a += rng.uniform(0.8, 2.7)
    # The trench along the inside, where the power runs
    c.poly(band(1896, 1938, -RING_HALF + 0.004, RING_HALF - 0.004, 40), BLACK)
    c.poly(band(1902, 1932, -RING_HALF + 0.004, RING_HALF - 0.004, 40), D1)
    c.poly(band(1913, 1921, -RING_HALF + 0.004, RING_HALF - 0.004, 40), R2)
    c.poly(band(1915, 1919, -RING_HALF + 0.004, RING_HALF - 0.004, 40), HOT)
    for i in range(43):
        c.poly(band(1899, 1935, deg(-21 + i - 0.095), deg(-21 + i + 0.095), 1), D4)
    # Red paint
    for left in (-20.4, -19.3, 17.6, 18.75):
        on_hull(c, lambda p: p.poly([at(2012, deg(left)), at(2012, deg(left + 0.8)), at(1950, deg(left + 1.47)), at(1950, deg(left + 0.67))], R2))
    # Couplings on both ends
    for side in (-1, 1):
        a1, a2 = sorted((side * 22.0, side * 20.83))
        plate(c, band(1882, 2186, deg(a1), deg(a2), 2), L1, L3, D3, 5)
        for r in range(1900, 2170, 38):
            c.poly([at(r, deg(a1 + 0.17)), at(r + 18, deg(a1 + 0.17)), at(r + 30, deg(a2 - 0.17)), at(r + 12, deg(a2 - 0.17))], GOLD if r % 76 else BLACK)
    # Beds for two turrets and a generator
    for a, r, size in ((-11.5, 1950, 88), (11.5, 1950, 88), (0, 1986, 96)):
        x, y = at(r, deg(a))
        c.ngon(x, y, size + 8, 8, BLACK, math.pi / 8)
        c.ngon(x, y, size, 8, L1, math.pi / 8)
        c.ngon(x, y, size - 9, 8, D2, math.pi / 8)
        c.ngon(x, y, size - 20, 8, D1, math.pi / 8)
    if is_lost:
        # Burnt out, with a hole that goes through nearly all of it
        hole = smooth([at(r, deg(a)) for r, a in ((2210, -8), (2120, -9.5), (2050, -13), (1970, -12), (1860, -15), (1852, 0), (1856, 13), (1950, 15),
                                                  (2030, 11), (2100, 12), (2180, 7), (2130, 3), (2150, -1), (2100, -4))], 5)
        for width, color in ((26, D1), (15, BLACK)):
            for a, b in zip(hole, hole[1:] + hole[:1]):
                on_hull(c, lambda p: p.line(a, b, width * 2, color))
        c.poly(hole, 0)
        for (r1, a1), (r2, a2) in (((2120, -10), (2090, -3)), ((2060, -13), (2030, -4)), ((1970, -13), (1990, -5)), ((2090, 12), (2120, 5)),
                                   ((2020, 12), (2040, 4)), ((1940, 15), (1960, 7))):
            for width, color in ((15, BLACK), (9, D4), (3, L2)):
                c.line(at(r1, deg(a1)), at(r2, deg(a2)), width, color)
        for r, a, size in ((2040, -12.6, 26), (1950, 14.4, 30), (2110, 11, 20), (1920, -14, 20)):
            x, y = at(r, deg(a))
            for part, color in ((1, R1), (0.66, R3), (0.36, WARM)):
                c.ngon(x, y, size * part, 7, color, r)
    return c


def ring_eye():
    """In the middle of the ring. Its beam comes out at the top and turns with it."""
    c = canvas(440, 470)
    m, y0 = 220, 250
    # Four arms with plates
    for i in range(4):
        angle = math.pi / 4 + i * math.pi / 2
        dx, dy = math.cos(angle), math.sin(angle)
        for width, reach, color in ((92, 206, BLACK), (78, 199, D4), (50, 190, D2)):
            c.line((m, y0), (m + dx * (reach - width / 2), y0 + dy * (reach - width / 2)), width, color)
        x, y = m + dx * 162, y0 + dy * 162
        lamp(c, x, y, 21, R1, R3, WARM)
    for radius, color in ((166, BLACK), (159, L1), (150, D3), (128, BLACK), (122, D4)):
        c.ngon(m, y0, radius, 12, color, math.pi / 12)
    for i in range(24):
        angle = i * math.tau / 24
        c.line((m + math.cos(angle) * 134, y0 + math.sin(angle) * 134), (m + math.cos(angle) * 146, y0 + math.sin(angle) * 146), 6, D1 if i % 2 else R2)
    # What the beam comes out of
    plate(c, [(m - 52, 34), (m - 30, 6), (m - 20, 6), (m - 20, 60), (m + 20, 60), (m + 20, 6), (m + 30, 6), (m + 52, 34), (m + 66, 132), (m - 66, 132)],
          L1, L3, D2, 6)
    c.rect(m - 14, 40, 28, 90, BLACK)
    c.rect(m - 9, 42, 18, 88, R3)
    c.rect(m - 4, 42, 8, 88, PALE)
    for y in (70, 90, 110):
        both_rect(c, m - 46, y, 24, 8, BLACK)
        both_rect(c, m - 44, y + 2, 20, 4, R2)
    # The eye itself
    for radius, color in ((112, BLACK), (106, R1), (92, R2), (74, R3), (56, HOT), (40, WARM)):
        c.circle(m, y0, radius, color)
    for i in range(20):
        angle = i * math.tau / 20 + 0.1
        c.line((m + math.cos(angle) * 60, y0 + math.sin(angle) * 60), (m + math.cos(angle) * 98, y0 + math.sin(angle) * 98), 4, R1)
    c.poly([(m, y0 - 58), (m + 17, y0), (m, y0 + 58), (m - 17, y0)], BLACK)
    c.poly([(m, y0 - 40), (m + 7, y0), (m, y0 + 40), (m - 7, y0)], HOLE)
    c.circle(m - 22, y0 - 26, 9, WHITE)
    # Lids that can shut
    for side in (1, -1):
        lid = [(m + side * 118, y0 - 70), (m + side * 88, y0 - 88), (m + side * 66, y0), (m + side * 88, y0 + 88), (m + side * 118, y0 + 70)]
        plate(c, lid, L1, L3, D2, 6)
        for y in (-48, -16, 16, 48):
            c.rect(m + side * 98 - 9, y0 + y - 4, 18, 8, BLACK)
            c.rect(m + side * 98 - 6, y0 + y - 2, 12, 4, HOT)
    return c


PICTURES = {
    "Flagship": flagship, "Flagship_hangar": lambda: flagship_part(32, 168, 104, 278),
    "Flagship_deck": lambda: flagship_part(190, 80, 100, 170),
    "Flagship_hangar_lost": lambda: flagship_wreck(100, 274, 8), "Flagship_deck_lost": lambda: flagship_wreck(96, 166, 5),
    "Kraken_body": kraken_body, "Kraken_arm": kraken_arm, "Kraken_claw": kraken_claw,
    "Ring_section": ring_section, "Ring_section_lost": lambda: ring_section(True), "Ring_eye": ring_eye,
}


if __name__ == "__main__":
    for name, draw in PICTURES.items():
        draw().save(name)
