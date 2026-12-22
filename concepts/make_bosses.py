"""Draws the ideas for a second boss in every sector. None of them is in the game.

What each one does is in bosses/BOSSES.md. This folder has a .gdignore, so Godot doesn't
import any of it. Run it again after changing something: python concepts/make_bosses.py
With names it only draws those: python concepts/make_bosses.py Ironclad Bloom

Every picture is as big as it would be in the game and points up. bosses/workshop has the
same ones as pencil on paper.
"""

import math
import os
import random
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "tools"))

import make_boss
import make_pictures
from make_boss import HOLE, plate, block
from make_pictures import (
    BLACK, D1, D2, D3, D4, L1, L2, L3, R1, R2, R3, HOT, WARM, PALE, GOLD, B1, B2, B3, M1, M2, M3,
    T1, T2, T3, GRAY, SMOKE1, SMOKE2, SMOKE3, E0, K1, K2, K3, WHITE, U1, U2, U3, U4, P1, P2,
    both, both_rect, both_circle, middle, outlined, on_hull, rivets, grate, engine)

OUT = os.path.join(HERE, "bosses")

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


def fighter(c, x, y):
    craft = make_pictures.enemy_fighter()
    c.paste(craft, round(x - craft.w / 2), round(y - craft.h / 2))


def bomber(c, x, y):
    craft = make_pictures.enemy_bomber()
    c.paste(craft, round(x - craft.w / 2), round(y - craft.h / 2))


def gun_barrels(c, x, y, length, side):
    """A heavy gun that sticks out to one side."""
    left = x if side > 0 else x - length
    c.rect(left, y - 7, length, 14, BLACK)
    c.rect(left, y - 4, length, 8, L1)
    c.rect(left, y - 4, length, 3, L3)
    end = x + side * (length - 7) - (0 if side > 0 else 7)
    c.rect(end, y - 8, 7, 16, BLACK)
    c.rect(end + 1, y - 5, 5, 10, D4)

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


def tube(c, points, start, end, colors, steps=14):
    """Something long that gets thinner. Colors are (color, share of the width)."""
    way = smooth(points, steps, True)
    for color, share in colors:
        for i, (x, y) in enumerate(way):
            c.circle(x, y, max((start + (end - start) * i / len(way)) * share, 1), color)


def stamp(c, other, x, y, angle=0.0, size=1.0):
    """Another picture on top, with its middle at this place and turned."""
    f, cos, sin = getattr(c, "f", 1), math.cos(angle), math.sin(angle)
    w, h, reach = other.w * f, other.h * f, math.hypot(other.w, other.h) * size / 2 + 1
    for row in range(max(int((y - reach) * f), 0), min(int((y + reach) * f), c.h * f)):
        target, dy = c.rows[row], (row + 0.5) / f - y
        for column in range(max(int((x - reach) * f), 0), min(int((x + reach) * f), c.w * f)):
            dx = (column + 0.5) / f - x
            sx, sy = int(((dx * cos + dy * sin) / size + other.w / 2) * f), int(((dy * cos - dx * sin) / size + other.h / 2) * f)
            if 0 <= sx < w and 0 <= sy < h and other.rows[sy][sx]:
                target[column] = other.rows[sy][sx]


# =========================
# SECTOR 1, THE BORDER
# =========================


def flagship(is_full=True):
    """1A. Three hulls next to each other, each with a hangar of its own."""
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
    for y in (250, 330) if is_full else ():
        for x in (65, 103):
            fighter(c, x, y)
            fighter(c, c.w - x, y)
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
    for x, y in ((218, 140), (262, 140), (218, 196), (262, 196)) if is_full else ():
        bomber(c, x, y)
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


def flagship_hangar():
    """What is left of one of its decks."""
    c = canvas(100, 274)
    c.rect(4, 4, 92, 266, BLACK)
    c.rect(10, 10, 80, 254, HOLE)
    rng = random.Random(8)
    for i in range(26):
        x, y, r = rng.randrange(14, 86), rng.randrange(16, 256), rng.randrange(6, 19)
        c.ngon(x, y, r, rng.choice((5, 6, 7)), rng.choice((D1, D1, D2, BLACK, HOLE)), rng.random() * 3)
    for a, b in (((10, 40), (52, 74)), ((90, 98), (40, 128)), ((12, 170), (70, 150)), ((88, 220), (36, 200)), ((22, 254), (60, 226))):
        c.line(a, b, 9, BLACK)
        c.line(a, b, 5, D4)
        c.line(a, b, 2, L2)
    for x, y, r in ((44, 60, 12), (66, 138, 15), (30, 210, 10)):
        c.ngon(x, y, r, 7, R1, 0.4)
        c.ngon(x, y, r * 0.62, 6, R3, 0.8)
        c.ngon(x, y, r * 0.3, 5, WARM)
    for x in range(8, 92, 14):
        c.poly([(x, 2), (x + 8, 2), (x + 4, 12 + x % 9)], D3)
        c.poly([(x, 272), (x + 9, 272), (x + 4, 260 - x % 7)], D3)
    return c


def flight_deck(is_full=True):
    """1B. Another Flagship: one long deck with the tower on one side."""
    c = canvas(430, 680)
    # Below the deck, what sticks out on both sides
    for x, y, w, h in ((14, 200, 60, 86), (14, 430, 60, 96), (340, 130, 74, 80), (352, 500, 64, 74)):
        plate(c, block(x, y, w, h, 14), D2, L1, D1, 5)
    hull = [(176, 8), (262, 8), (300, 44), (330, 118), (370, 196), (388, 250), (388, 520), (356, 612), (330, 660), (92, 660), (58, 600),
            (40, 520), (40, 262), (70, 150), (128, 52)]
    plate(c, hull, D3, L1, D1, 8)
    # The deck is one flat plate
    deck = [(182, 22), (254, 22), (280, 52), (292, 120), (292, 624), (276, 644), (100, 644), (76, 594), (58, 514), (58, 268), (86, 160), (138, 62)]
    plate(c, deck, D4, L2, D2, 5)
    seams(c, [((58, y), (292, y)) for y in (150, 236, 330, 424, 518, 600)], D3, 2)
    seams(c, [((x, 150), (x, 600)) for x in (118, 236)], D3, 2)
    # The strip where they land runs at an angle
    on_hull(c, lambda p: p.poly([(96, 640), (170, 640), (150, 170), (92, 190)], D2))
    for x1, x2 in ((96, 92), (170, 150)):
        on_hull(c, lambda p: p.line((x1, 640), (x2, 180), 4, SMOKE3))
    for i in range(12):
        y = 624 - i * 38
        x = 133 - i * 1.0
        c.poly([(x - 3, y), (x + 3, y), (x + 2, y - 20), (x - 4, y - 20)], SMOKE3)
    for y in (500, 520, 540, 560):
        c.line((99, y), (164, y - 2), 2, K3)
    # Two catapults on the bow
    for x in (196, 240):
        c.rect(x - 6, 40, 12, 150, BLACK)
        c.rect(x - 3, 43, 6, 144, R1)
        c.rect(x - 1, 43, 2, 144, HOT)
        c.poly([(x - 15, 192), (x + 15, 192), (x + 15, 200), (x - 15, 200)], GOLD)
        for left in range(int(x) - 13, int(x) + 13, 10):
            c.poly([(left, 192), (left + 5, 192), (left + 2, 200), (left - 3, 200)], BLACK)
    # Three lifts out of the hangar below, each with a light of its own
    for x, y in ((24, 214), (24, 446), (352, 144)):
        c.rect(x, y, 48, 60, BLACK)
        c.rect(x + 4, y + 4, 40, 52, R1)
        c.rect(x + 4, y + 4, 40, 5, HOT)
        c.poly([(x + 24, y + 16), (x + 34, y + 44), (x + 24, y + 37), (x + 14, y + 44)], WARM)
    # The strike that waits for its order
    for row in range(6 if is_full else 0):
        for column in range(2):
            (bomber if row < 3 else fighter)(c, 200 + column * 34, 262 + row * 44)
    for y in range(240, 560, 44):
        c.rect(178, y, 5, 3, GOLD)
        c.rect(250, y, 5, 3, GOLD)
    on_hull(c, lambda p: p.poly([(190, 580), (250, 580), (250, 588), (190, 588)], SMOKE2))
    c.poly([(204, 596), (236, 596), (244, 620), (220, 634), (196, 620)], R2)
    c.poly([(211, 602), (229, 602), (234, 617), (220, 626), (206, 617)], WARM)

    # The tower
    plate(c, [(300, 226), (346, 226), (372, 262), (372, 470), (346, 498), (300, 498)], D2, L1, BLACK, 6)
    plate(c, [(306, 244), (342, 244), (360, 270), (360, 350), (306, 350)], L1, L3, D3, 4)
    plate(c, [(314, 256), (338, 256), (348, 272), (348, 300), (314, 300)], L2, L3, D4, 3)
    c.poly([(316, 262), (337, 262), (343, 272), (316, 272)], BLACK)
    windows(c, 318, 265, 4, 6, PALE)
    lamp(c, 332, 324, 15, R1, R3, PALE)
    for y in (366, 404):
        plate(c, block(308, y, 52, 32, 8), D3, L2, D1, 3)
        c.rect(316, y + 9, 36, 14, BLACK)
        c.rect(318, y + 11, 32, 10, R3)
        c.rect(322, y + 13, 24, 5, WARM)
    # Its antenna
    c.circle(334, 464, 25, BLACK)
    c.circle(334, 464, 21, L1)
    c.circle(334, 464, 15, D3)
    c.line((334, 464), (350, 446), 6, BLACK)
    c.line((334, 464), (349, 447), 3, L3)
    c.circle(334, 464, 5, GOLD)
    # Guns on the edges
    for x, y in ((66, 340), (66, 390), (384, 540), (370, 226)):
        turret_ring(c, x, y, 16)
    on_hull(c, lambda p: p.poly([(330, 590), (376, 560), (366, 590), (340, 640)], R2))
    windows(c, 312, 520, 8, 9, WARM, True)
    for x in (120, 168, 216, 264, 312):
        engine(c, x, 654, 32, 20)
    return c


def ironclad():
    """1C. No craft at all. Five heavy guns on each side."""
    c = canvas(360, 700)
    # The guns come out of its sides
    places = [218, 284, 350, 416, 482]
    for y in places:
        gun_barrels(c, 306, y, 48, 1)
        gun_barrels(c, 54, y, 48, -1)
    half = [(0, 60), (30, 74), (60, 112), (92, 156), (112, 196), (116, 240), (116, 500), (104, 560), (80, 620), (66, 672), (0, 672)]
    outlined(c, half, D3, L1, D1, 8)
    # A belt of thick plates, one for each gun
    for y in places:
        both_plate(c, [(58, y - 28), (98, y - 32), (98, y + 32), (58, y + 28)], L1, L3, D2, 5)
        both_rect(c, 58, y - 12, 26, 24, BLACK)
        both_rect(c, 58, y - 9, 22, 18, R1)
        both_rect(c, 58, y - 5, 16, 10, HOT)
        rivets(c, [(90, y - 24), (90, y - 8), (90, y + 8), (90, y + 22), (268, y - 24), (268, y - 8), (268, y + 8), (268, y + 22)], D2)
    # The ram
    outlined(c, [(0, 4), (12, 40), (26, 84), (44, 118), (44, 150), (0, 166)], L1, L3, D2, 6)
    middle(c, [(0, 12), (7, 38), (14, 62), (0, 70)], K3)
    c.poly([(180, 12), (180, 70), (194, 62), (187, 38)], K2)
    for y in (92, 108, 124):
        middle(c, [(0, y), (22 + (y - 92) * 0.5, y + 8), (22 + (y - 92) * 0.5, y + 13), (0, y + 5)], R2)
    # Two guns that look ahead
    both_plate(c, block(100, 150, 34, 58, 8), D4, L2, D2, 4)
    both_rect(c, 111, 122, 12, 48, BLACK)
    both_rect(c, 114, 124, 6, 44, L2)
    both_circle(c, 117, 184, 10, BLACK)
    both_circle(c, 117, 184, 7, R3)
    # The citadel in the middle
    outlined(c, [(0, 184), (36, 194), (58, 224), (66, 262), (66, 474), (54, 516), (30, 540), (0, 546)], D4, L2, D2, 6)
    both_seams(c, [((114, 300), (246, 300)), ((114, 366), (246, 366)), ((114, 432), (246, 432))], D3, 3)
    outlined(c, [(0, 200), (26, 208), (42, 236), (42, 268), (0, 278)], L1, L3, D3, 4)
    middle(c, [(0, 222), (26, 226), (34, 242), (0, 238)], BLACK)
    windows(c, 156, 229, 7, 7, PALE)
    # Three chimneys for the heat of the guns
    for y in (306, 366, 426):
        c.ngon(180, y + 14, 36, 8, BLACK, math.pi / 8)
        c.ngon(180, y + 14, 31, 8, L1, math.pi / 8)
        c.ngon(180, y + 14, 25, 8, BLACK, math.pi / 8)
        c.circle(180, y + 14, 19, R1)
        c.circle(180, y + 14, 13, R3)
        c.circle(180, y + 14, 7, WARM)
        for x in range(162, 200, 9):
            c.rect(x, y - 8, 3, 44, BLACK)
    both_rect(c, 122, 300, 12, 170, BLACK)
    both_rect(c, 125, 303, 6, 164, U3)
    for y in range(312, 464, 18):
        both_rect(c, 122, y, 12, 5, BLACK)
        both_rect(c, 123, y + 1, 10, 2, U4)
    middle(c, [(0, 486), (22, 488), (28, 506), (18, 524), (0, 528)], BLACK)
    middle(c, [(0, 490), (18, 492), (23, 506), (14, 520), (0, 523)], GOLD)
    middle(c, [(0, 496), (10, 498), (14, 506), (8, 515), (0, 517)], R1)
    # Old paint, scars and the stern
    on_hull(c, lambda p: both(p, [(66, 530), (110, 544), (114, 562), (72, 548)], R2))
    on_hull(c, lambda p: both(p, [(74, 556), (118, 570), (120, 580), (80, 568)], R1))
    both_plate(c, block(108, 566, 50, 70, 10), D2, L1, D1, 4)
    for y in range(578, 630, 11):
        both_rect(c, 115, y, 36, 5, BLACK)
        both_rect(c, 117, y + 1, 32, 2, R2)
    middle(c, [(0, 560), (16, 562), (16, 640), (0, 642)], BLACK)
    middle(c, [(0, 564), (12, 566), (12, 636), (0, 638)], D1)
    for x in (134, 164, 196, 226):
        engine(c, x, 666, 26, 22)
    for x, y in ((250, 250), (92, 446), (232, 590)):
        for i in range(5):
            angle = i * 1.3 + x
            on_hull(c, lambda p: p.line((x, y), (x + math.cos(angle) * 15, y + math.sin(angle) * 12), 3, D1))
    return c


# =========================
# SECTOR 2, THE DEEP
# =========================

GREEN = [(X2, 5), (X3, 16), (X4, 0)]


KRAKEN_JOINTS = ((104, 74), (66, 108), (50, 156))


def kraken_body():
    """2A. Points at its prey with the mouth, the arms sit around that."""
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
    """One piece of an arm. The game puts them in a row and makes them smaller toward the end."""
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


# Each arm: the way of its middle line, seen from the middle of the body, for the right side
KRAKEN_ARMS = (
    [(61, -151), (104, -290), (64, -420), (112, -545)],
    [(99, -117), (220, -210), (330, -205), (420, -310), (404, -430)],
    [(115, -69), (250, -64), (370, 10), (470, -14), (556, 60)],
)


def kraken():
    """All of it together."""
    c = canvas(1340, 970)
    piece, claw, body = kraken_arm(), kraken_claw(), kraken_body()
    x0, y0 = 670, 720
    for number, half in enumerate(KRAKEN_ARMS):
        for side in (1, -1):
            # Both sides are not quite the same, because it moves
            bend = 1 if side > 0 else (0.84, 1.08, 0.9)[number]
            way = smooth([(x0 + side * x * (bend if i > 1 else 1), y0 + y * (1 if side > 0 else 1.06)) for i, (x, y) in enumerate(half)], 40, True)
            spots, gone = [way[0]], 0.0
            for a, b in zip(way, way[1:]):
                gone += math.dist(a, b)
                if gone >= 47 - len(spots) * 1.4:
                    gone = 0.0
                    spots.append(b)
            for i in range(len(spots) - 1):
                a, b = spots[i], spots[i + 1]
                stamp(c, piece, *a, math.atan2(b[1] - a[1], b[0] - a[0]) + math.pi / 2, 1.0 - 0.042 * i)
            a, b = spots[-2], way[-1]
            stamp(c, claw, *b, math.atan2(b[1] - a[1], b[0] - a[0]) + math.pi / 2, 0.92)
    stamp(c, body, x0, y0)
    return c


def lantern():
    """What the Angler lets hang in front of its mouth."""
    c = canvas(76, 76)
    c.circle(38, 38, 37, X0)
    c.circle(38, 38, 32, A3)
    c.circle(38, 38, 27, T1)
    c.circle(38, 38, 21, T2)
    c.circle(38, 38, 14, T3)
    c.circle(35, 34, 7, WHITE)
    for i in range(7):
        angle = i * math.tau / 7 + 0.3
        c.line((38 + math.cos(angle) * 25, 38 + math.sin(angle) * 25), (38 + math.cos(angle) * 35, 38 + math.sin(angle) * 35), 5, X0)
    return c


def angler(is_open=True):
    """2B. Nearly all of it is mouth."""
    c = canvas(500, 600)
    m = 250
    dark = [(A1, 7), (A2, 18), (A3, 0)]
    # Tail and fins
    skin(c, mirrored(c, [(0, 470), (22, 500), (74, 560), (84, 592), (40, 580), (0, 560)]), [(A1, 5), (A2, 8), (A3, 0)], 6)
    both_skin(c, [(96, 300), (40, 316), (8, 370), (18, 420), (44, 408), (62, 432), (92, 408), (122, 420), (140, 350)], [(A1, 5), (A2, 9), (A3, 0)], 6)
    for a, b in (((104, 340), (26, 396)), ((112, 352), (64, 416)), ((122, 360), (108, 410))):
        both_seams(c, [(a, b)], A1, 5)
    # The body
    skin(c, mirrored(c, [(0, 150), (110, 160), (166, 220), (164, 300), (120, 380), (62, 460), (26, 520), (0, 530)]), dark, 8)
    for y, half in ((316, 118), (358, 98), (398, 76), (436, 54), (472, 34)):
        middle(c, [(0, y - 16), (half * 0.5, y - 10), (half, y + 6), (half - 6, y + 16), (half * 0.5, y + 2), (0, y - 4)], A1)
        middle(c, [(0, y - 16), (half * 0.5, y - 10), (half, y + 6), (half, y + 9), (half * 0.5, y - 6), (0, y - 12)], A4)
    # A row of thorns on its back
    for y, size in ((330, 13), (372, 12), (412, 10), (448, 8), (480, 7)):
        skin(c, [(m, y - size * 1.6), (m + size * 0.7, y), (m, y + size), (m - size * 0.7, y)], [(BONE1, 3), (BONE2, 0)], 3)
    # Spots that glow
    for x, y, r in ((112, 268, 8), (124, 306, 7), (142, 344, 7), (164, 380, 6), (184, 414, 5), (202, 448, 5), (96, 236, 6)):
        both_circle(c, x, y, r, X0)
        both_circle(c, x, y, r - 2, T1)
        both_circle(c, x, y, r - 4, T3)

    wide = 1.0 if is_open else 0.74
    if is_open:
        # What is inside of the mouth
        skin(c, mirrored(c, [(0, 40), (104, 52), (172, 116), (166, 206), (90, 262), (0, 276)]), [(F0, 24), (W1, 18), (F0, 16), (X0, 0)], 5)
        c.circle(m, 176, 38, F0)
        c.circle(m, 176, 29, F1)
        c.circle(m, 176, 19, F2)
        c.circle(m, 176, 9, PALE)
        for i in range(8):
            angle = i * math.tau / 8 + 0.4
            c.line((m + math.cos(angle) * 42, 176 + math.sin(angle) * 38), (m + math.cos(angle) * 66, 176 + math.sin(angle) * 58), 6, W2)

    # The upper jaw, which is the head
    head = [(0, 262), (64, 252), (124, 214), (156, 150), (182, 160), (188, 232), (150, 292), (84, 318), (0, 326)]
    if not is_open:
        head = [(0, 176), (70, 164), (124, 128), (150, 132), (176, 176), (182, 240), (150, 292), (84, 318), (0, 326)]
    # And the lower one around it, in two halves
    def jaw(side):
        def x(value):
            return m + side * value * wide
        top = 22 if is_open else 74
        outside = [(x(178), 196), (x(206), 130), (x(170), top + 40), (x(96), top), (x(8), top - 8)]
        inside = [(x(8), top + 34), (x(82), top + 42), (x(134), top + 74), (x(158), 136), (x(150), 190)]
        skin(c, outside + inside, [(A1, 6), (A2, 9), (A3, 0)], 7)
        # Long teeth that point to the inside
        for share, length in ((0.12, 48), (0.3, 66), (0.48, 54), (0.66, 70), (0.84, 46)):
            at = share * (len(inside) - 1)
            i, t = int(at), at % 1
            tx, ty = (inside[i][j] + (inside[i + 1][j] - inside[i][j]) * t for j in (0, 1))
            dx, dy = m - tx, (180 if is_open else 210) - ty
            d = math.hypot(dx, dy)
            dx, dy = dx / d, dy / d
            tx, ty = tx - dx * 7, ty - dy * 7
            for width, reach, color in ((11, length, X0), (7, length - 8, BONE1), (3.5, length - 11, BONE2)):
                c.poly([(tx - dy * width, ty + dx * width), (tx + dy * width, ty - dx * width), (tx + dx * reach, ty + dy * reach)], color)
    if not is_open:
        skin(c, mirrored(c, [(0, 96), (84, 102), (128, 150), (120, 200), (0, 230)]), [(F0, 10), (X0, 0)], 5)
    jaw(1)
    jaw(-1)
    skin(c, mirrored(c, head), [(A1, 6), (A2, 13), (A3, 0)], 8)
    # Teeth of the head
    for share, length in ((0.1, 44), (0.3, 58), (0.52, 40), (0.74, 52)):
        for side in (1, -1):
            x = m + side * (12 + share * 150)
            y = head[0][1] + 6 - share * share * (112 if is_open else 56)
            tip = (x - side * share * 26, y - length)
            for width, down, color in ((10, 0, X0), (6.5, 8, BONE1), (3, 12, BONE2)):
                c.poly([(x - width, y + 6), (x + width, y + 6), (tip[0], tip[1] + down)], color)
    skin(c, mirrored(c, [(0, head[0][1] + 6), (60, head[0][1] - 2), (118, head[2][1] + 14), (140, head[2][1] + 12), (150, 246), (120, 284), (70, 304), (0, 310)]),
         [(A2, 8), (A3, 22), (A4, 0)], 4)
    # Small eyes, because it finds everything with its light
    for x, y in ((144, 252), (170, 270)):
        both_circle(c, x, y, 11, X0)
        both_circle(c, x, y, 7.5, F1)
        both_circle(c, x, y, 4, WARM)
    # The stalk of its lantern
    way = [(m, 296), (m + 26, 250), (m + 18, 180), (m - 20, 110), (m - 6, 50)]
    tube(c, way, 13, 6, ((X0, 1.0), (A3, 0.62), (A4, 0.3)))
    lamp(c, m, 298, 19, A1, A3, A4)
    light = lantern()
    c.paste(light, round(m - 6 - light.w / 2), round(42 - light.h / 2))
    return c


def bloom_petal(is_open=True):
    """Points away from the middle. Open it shows its soft inside, shut its plates."""
    if not is_open:
        c = canvas(190, 230)
        skin(c, mirrored(c, [(0, 4), (22, 30), (62, 74), (86, 132), (74, 190), (40, 222), (0, 226)]), [(X1, 6), (X2, 12), (X3, 0)], 7)
        for y, half in ((74, 30), (112, 52), (150, 60), (188, 50)):
            middle(c, [(0, y - 30), (half * 0.6, y - 16), (half, y + 8), (half * 0.55, y), (0, y - 12)], X4)
            middle(c, [(0, y - 30), (half * 0.6, y - 16), (half, y + 8), (half * 0.6, y - 10), (0, y - 24)], X5)
        middle(c, [(0, 40), (5, 60), (5, 210), (0, 216)], X1)
        skin(c, mirrored(c, [(0, 2), (12, 28), (16, 46), (0, 52)]), [(BONE1, 4), (BONE2, 0)], 4)
        return c
    c = canvas(240, 350)
    skin(c, mirrored(c, [(0, 4), (26, 36), (82, 96), (110, 170), (100, 240), (60, 306), (30, 344), (0, 346)]),
         [(X2, 8), (W1, 9), (W2, 17), (W3, 0)], 7)
    # Veins
    for y, half in ((110, 48), (152, 66), (196, 70), (240, 58), (280, 36)):
        both(c, [(120, y + 22), (120 - half, y - 18), (120 - half, y - 13), (120, y + 31)], W2)
    middle(c, [(0, 50), (6, 90), (9, 200), (12, 330), (0, 336)], W1)
    middle(c, [(0, 64), (2, 90), (4, 200), (5, 320), (0, 326)], W4)
    # Pores that shoot thorns
    for x, y, r in ((84, 132, 11), (62, 180, 13), (88, 220, 12), (76, 262, 9)):
        both_circle(c, x, y, r, X0)
        both_circle(c, x, y, r - 3, F0)
        both_circle(c, x, y, r - 6, F2)
    skin(c, mirrored(c, [(0, 2), (15, 34), (18, 54), (0, 62)]), [(BONE1, 4), (BONE2, 0)], 5)
    return c


def bloom_core():
    c = canvas(270, 270)
    m = 135
    ring = [(m + math.cos(i * math.tau / 24) * (128 if i % 2 else 116), m + math.sin(i * math.tau / 24) * (128 if i % 2 else 116)) for i in range(24)]
    skin(c, ring, [(X1, 6), (X2, 10), (X3, 0)], 6, 4)
    for i in range(12):
        angle = (i + 0.5) * math.tau / 12
        x, y = m + math.cos(angle) * 96, m + math.sin(angle) * 96
        c.circle(x, y, 13, X0)
        c.circle(x, y, 9, X5 if i % 3 else BONE1)
        c.circle(x, y, 5, WARM if i % 3 else BONE2)
    for radius, color in ((80, X0), (74, W1), (64, W2), (52, X0), (47, F0), (38, F1), (28, F2), (17, WARM), (8, WHITE)):
        c.circle(m, m, radius, color)
    for i in range(9):
        angle = i * math.tau / 9
        c.line((m + math.cos(angle) * 44, m + math.sin(angle) * 44), (m + math.cos(angle) * 72, m + math.sin(angle) * 72), 6, W3)
        c.circle(m + math.cos(angle) * 70, m + math.sin(angle) * 70, 5, W4)
    return c


def bloom_pod():
    """Hangs at the end of a root and is full of gas."""
    c = canvas(110, 120)
    skin(c, mirrored(c, [(0, 10), (32, 18), (50, 52), (44, 92), (20, 112), (0, 116)]), [(X2, 6), (X3, 12), (X4, 0)], 6)
    skin(c, mirrored(c, [(0, 30), (20, 38), (30, 60), (22, 86), (0, 94)]), [(X5, 5), (GOLD, 7), (WARM, 7), (PALE, 0)], 4)
    for y in (46, 64, 80):
        middle(c, [(0, y), (28, y - 4), (28, y), (0, y + 4)], X2)
    both_skin(c, [(30, 26), (14, 10), (16, 2), (40, 14)], [(BONE1, 3), (BONE2, 0)], 3)
    return c


def bloom(is_open=True, lost=()):
    """2C. Six petals around a core, and four roots with pods."""
    c = canvas(1120, 1120)
    m, pod = 560, bloom_pod()
    for i in range(4):
        angle = math.pi / 4 + i * math.pi / 2 + (0.1 if i % 2 else -0.08)
        def at(r, turn):
            return m + math.cos(angle + turn) * r, m + math.sin(angle + turn) * r
        way = [at(90, 0), at(230, 0.2), at(350, -0.12), at(480, 0.1), at(590, -0.02)]
        tube(c, way, 27, 12, ((X0, 1.0), (X2, 0.76), (X3, 0.5), (X4, 0.2)), 50)
        x, y = at(612, 0)
        stamp(c, pod, x, y, angle + math.pi / 2, 1.0)
    petal = bloom_petal(is_open)
    for i in (0, 2, 4, 1, 3, 5):
        angle = i * math.tau / 6
        away = 262 if is_open else 128
        x, y = m + math.sin(angle) * away, m - math.cos(angle) * away
        if i in lost:
            # A burnt stump is left
            x, y = m + math.sin(angle) * 112, m - math.cos(angle) * 112
            stump = canvas(110, 90)
            skin(stump, mirrored(stump, [(0, 22), (18, 8), (30, 26), (46, 20), (48, 60), (30, 84), (0, 86)]), [(D1, 6), (F0, 9), (F1, 0)], 5)
            stamp(c, stump, x, y, angle)
            continue
        stamp(c, petal, x, y, angle)
    if is_open:
        stamp(c, bloom_core(), m, m)
    elif lost:
        turn = sum(lost) / len(lost) * math.tau / 6
        stamp(c, bloom_core(), m + math.sin(turn) * 40, m - math.cos(turn) * 40, 0, 0.62)
    return c


# =========================
# SECTOR 3, THE CORE
# =========================

# The ring is so big that everybody is inside of it. One section is an eighth.
RING_IN, RING_OUT, RING_HALF = 1240, 1590, math.radians(22.1)
RING_SIZE = (1236, 470)


def ring_section(is_lost=False):
    """3A. The outside is up. The middle of the ring is far below the picture."""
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
    c.poly(band(RING_IN + 9, RING_OUT - 9, -RING_HALF + 0.006, RING_HALF - 0.006, 40), D2)
    c.poly(band(RING_IN + 9, RING_IN + 16, -RING_HALF + 0.006, RING_HALF - 0.006, 40), L2)
    # Thick plates on the outside
    for i in range(6):
        left = -21.4 + i * 7.15
        plate(c, band(1486, 1574, deg(left + 0.2), deg(left + 6.9), 6), (D3, L1, D4)[i % 3], (L1, L3, L2)[i % 3], D1, 5)
        plate(c, band(1506, 1550, deg(left + 1.4), deg(left + 5.7), 5), (D2, D4, D3)[i % 3], None, L1, 3)
    # Long decks
    for r1, r2, count, shades in ((1400, 1478, 5, (D3, D4)), (1326, 1394, 7, (D2, D3, D4))):
        wide = 42.8 / count
        for i in range(count):
            left = -21.4 + i * wide
            shade = rng.choice(shades)
            plate(c, band(r1, r2, deg(left + 0.15), deg(left + wide - 0.15), 6), shade, shade + 1, D1, 3)
    for r, start, end in ((1382, -20, 20), (1466, -19, 19), (1416, -20, 20)):
        a = start
        while a < end:
            for _ in range(rng.randrange(3, 8)):
                x, y = at(r, deg(a))
                if rng.random() < 0.8:
                    c.rect(x - 2, y - 2, 5, 5, WARM if rng.random() < 0.8 else PALE)
                a += 0.38
            a += rng.uniform(1.2, 4)
    # The trench along the inside, where the power runs
    c.poly(band(1276, 1318, -RING_HALF + 0.006, RING_HALF - 0.006, 40), BLACK)
    c.poly(band(1282, 1312, -RING_HALF + 0.006, RING_HALF - 0.006, 40), D1)
    c.poly(band(1293, 1301, -RING_HALF + 0.006, RING_HALF - 0.006, 40), R2)
    c.poly(band(1295, 1299, -RING_HALF + 0.006, RING_HALF - 0.006, 40), HOT)
    for i in range(29):
        c.poly(band(1279, 1315, deg(-21 + i * 1.5 - 0.14), deg(-21 + i * 1.5 + 0.14), 1), D4)
    # Red paint
    for left in (-19.6, -17.9, 15.4, 17.1):
        on_hull(c, lambda p: p.poly([at(1392, deg(left)), at(1392, deg(left + 1.2)), at(1330, deg(left + 2.2)), at(1330, deg(left + 1))], R2))
    # Couplings on both ends
    for side in (-1, 1):
        a1, a2 = sorted((side * 21.95, side * 20.2))
        plate(c, band(1262, 1566, deg(a1), deg(a2), 2), L1, L3, D3, 5)
        for r in range(1280, 1550, 38):
            c.poly([at(r, deg(a1 + 0.25)), at(r + 18, deg(a1 + 0.25)), at(r + 30, deg(a2 - 0.25)), at(r + 12, deg(a2 - 0.25))], GOLD if r % 76 else BLACK)
    # Beds for two turrets and a generator
    for a, r, size in ((-11.5, 1330, 88), (11.5, 1330, 88), (0, 1366, 96)):
        x, y = at(r, deg(a))
        c.ngon(x, y, size + 8, 8, BLACK, math.pi / 8)
        c.ngon(x, y, size, 8, L1, math.pi / 8)
        c.ngon(x, y, size - 9, 8, D2, math.pi / 8)
        c.ngon(x, y, size - 20, 8, D1, math.pi / 8)
    if is_lost:
        # Burnt out, with a hole that goes through nearly all of it
        hole = smooth([at(r, deg(a)) for r, a in ((1590, -8), (1500, -9.5), (1430, -13), (1350, -12), (1240, -15), (1232, 0), (1236, 13), (1330, 15),
                                                  (1410, 11), (1480, 12), (1560, 7), (1510, 3), (1530, -1), (1480, -4))], 5)
        for width, color in ((26, D1), (15, BLACK)):
            for a, b in zip(hole, hole[1:] + hole[:1]):
                on_hull(c, lambda p: p.line(a, b, width * 2, color))
        c.poly(hole, 0)
        for (r1, a1), (r2, a2) in (((1500, -10), (1470, -3)), ((1440, -13), (1410, -4)), ((1350, -13), (1370, -5)), ((1470, 12), (1500, 5)),
                                   ((1400, 12), (1420, 4)), ((1320, 15), (1340, 7))):
            for width, color in ((15, BLACK), (9, D4), (3, L2)):
                c.line(at(r1, deg(a1)), at(r2, deg(a2)), width, color)
        for r, a, size in ((1420, -12.6, 26), (1330, 14.4, 30), (1490, 11, 20), (1300, -14, 20)):
            x, y = at(r, deg(a))
            for part, color in ((1, R1), (0.66, R3), (0.36, WARM)):
                c.ngon(x, y, size * part, 7, color, r)
    else:
        for a in (-11.5, 11.5):
            x, y = at(1330, deg(a))
            stamp(c, make_boss.turret(), x, y)
            stamp(c, make_boss.turret_gun(), x - math.sin(deg(a)) * 26, y + 26, math.pi + deg(a))
        stamp(c, make_boss.generator(), *at(1366, 0))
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


def lance_reactor():
    """Feeds the gun. Two of them are at the back of the Lance."""
    c = canvas(196, 196)
    m = 98
    for radius, color in ((97, BLACK), (90, D4), (78, D2)):
        c.ngon(m, m, radius, 8, color, math.pi / 8)
    for i in range(8):
        angle = i * math.tau / 8
        c.line((m + math.cos(angle) * 50, m + math.sin(angle) * 50), (m + math.cos(angle) * 84, m + math.sin(angle) * 84), 17, BLACK)
        c.line((m + math.cos(angle) * 50, m + math.sin(angle) * 50), (m + math.cos(angle) * 81, m + math.sin(angle) * 81), 10, L2)
    for radius, color in ((60, BLACK), (55, M1), (45, BLACK), (41, M2), (27, M3), (14, WHITE)):
        c.circle(m, m, radius, color)
    for i in range(3):
        angle = i * math.tau / 3 + 0.5
        c.line((m, m), (m + math.cos(angle) * 56, m + math.sin(angle) * 56), 7, BLACK)
    c.circle(m, m, 9, BLACK)
    c.circle(m, m, 6, M3)
    return c


def lance_thruster():
    """Turns the ship. The nozzles are at the top, which is away from the hull."""
    c = canvas(130, 112)
    outlined(c, [(0, 34), (56, 34), (60, 60), (50, 106), (0, 106)], D4, L2, D2, 5)
    for x in (18, 53, 88):
        c.poly([(x + 4, 40), (x + 20, 40), (x + 26, 6), (x - 2, 6)], BLACK)
        c.poly([(x + 7, 38), (x + 17, 38), (x + 22, 14), (x + 2, 14)], L1)
        c.poly([(x + 2, 7), (x + 22, 7), (x + 21, 15), (x + 3, 15)], HOT)
        c.rect(x + 6, 8, 12, 4, PALE)
    middle(c, [(0, 56), (38, 56), (34, 78), (0, 78)], BLACK)
    middle(c, [(0, 60), (33, 60), (30, 74), (0, 74)], R2)
    middle(c, [(0, 64), (22, 64), (20, 70), (0, 70)], WARM)
    return c


# From the middle of the picture to the side, and from the top
LANCE_REACTORS = (176, 1500)
LANCE_THRUSTERS = ((268, 850), (318, 1600))
LANCE_TURRETS = ((150, 760), (196, 1010), (232, 1250))


def lance():
    """3B. A ship that was built around a single gun."""
    c = canvas(800, 1900)
    m, rng = 400, random.Random(12)
    # The thrusters stick out behind the armor
    for x, y in LANCE_THRUSTERS:
        for side in (1, -1):
            stamp(c, lance_thruster(), m + side * (x + 4), y, side * math.pi / 2)

    # Behind everything, so that there is no hole between the parts
    c.rect(m - 90, 1290, 180, 500, D1)
    # The big flanks
    flank = [(62, 470), (110, 452), (150, 520), (196, 660), (226, 800), (262, 960), (286, 1130), (300, 1330), (314, 1480), (304, 1660), (256, 1770),
             (190, 1812), (60, 1812)]
    both_plate(c, [(m + x, y) for x, y in flank], D3, L1, D1, 9)
    # Armor in steps
    for points, shade in (
            ([(82, 500), (106, 484), (140, 560), (168, 660), (82, 660)], D4),
            ([(82, 672), (172, 672), (204, 800), (218, 880), (82, 880)], L1),
            ([(82, 892), (222, 892), (248, 1000), (264, 1120), (82, 1120)], D4),
            ([(82, 1132), (266, 1132), (280, 1330), (282, 1372), (82, 1372)], L1),
            ([(82, 1384), (286, 1384), (296, 1490), (290, 1640), (82, 1640)], D4),
            ([(82, 1652), (286, 1652), (246, 1750), (186, 1790), (82, 1790)], D3)):
        both_plate(c, [(m + x, y) for x, y in points], shade, shade + 2, max(shade - 2, 1), 5)
    both_seams(c, [((m + 126, 700), (m + 126, 870)), ((m + 170, 910), (m + 184, 1110)), ((m + 120, 910), (m + 120, 1110)), ((m + 180, 1150), (m + 180, 1360)),
                   ((m + 92, 1250), (m + 270, 1250)), ((m + 92, 1010), (m + 240, 1010)), ((m + 92, 780), (m + 194, 780))], D2, 3)
    # Red stripes, worn
    for y, x1, x2 in ((694, 92, 176), (1154, 92, 266)):
        for side in (1, -1):
            on_hull(c, lambda p: p.poly([(m + side * x1, y), (m + side * x2, y), (m + side * (x2 + 3), y + 26), (m + side * x1, y + 26)], R2))
    for _ in range(90):
        x, y = rng.randrange(-280, 280), rng.choice((694, 1154)) + rng.randrange(0, 26)
        if abs(x) > 92:
            on_hull(c, lambda p: p.rect(m + x, y, rng.randrange(4, 16), rng.randrange(2, 6), L1))
    # Hatches, vents and windows
    hatches = []
    for _ in range(40):
        x, y = rng.randrange(98, 250), rng.randrange(700, 1360)
        if x > 60 + (y - 480) * 0.21 or any(math.dist((x, y), t) < 78 for t in LANCE_TURRETS) or 1140 < y < 1190:
            continue
        if any(math.dist((x, y), other) < 54 for other in hatches):
            continue
        hatches.append((x, y))
        w, h = rng.choice(((36, 18), (26, 26), (18, 40)))
        both_plate(c, block(m + x, y, w, h, 4), D2, L2, None, 3)
        for slit in range(int(y) + 6, int(y + h) - 4, 6):
            both_rect(c, m + x + 5, slit, w - 10, 2, BLACK)
    for x, y, count in ((264, 1190, 14), (244, 930, 12), (290, 1400, 12), (196, 720, 8)):
        windows(c, m + x - 14, y, count, 11, WARM, True)
        windows(c, m - x + 11, y, count, 11, WARM, True)
    # Beds of the turrets
    for x, y in LANCE_TURRETS:
        for side in (1, -1):
            c.ngon(m + side * x, y, 50, 8, BLACK, math.pi / 8)
            c.ngon(m + side * x, y, 44, 8, D2, math.pi / 8)
            c.ngon(m + side * x, y, 35, 8, D1, math.pi / 8)
            stamp(c, make_boss.turret(), m + side * x, y, 0, 0.5)
            stamp(c, make_boss.turret_gun(), m + side * x + side * 9, y - 7, side * 0.9, 0.56)

    # The gun: two rails, what glows between them, and rings that hold it together
    both_plate(c, [(m + 20, 24), (m + 40, 8), (m + 58, 26), (m + 64, 90), (m + 70, 1300), (m + 20, 1300)], D4, L2, D2, 7)
    both_rect(c, m - 52, 100, 7, 1180, D2)
    both_rect(c, m - 40, 60, 5, 1240, L1)
    c.rect(m - 20, 30, 40, 1290, BLACK)
    c.rect(m - 14, 34, 28, 1286, M1)
    c.rect(m - 8, 34, 16, 1286, M2)
    c.rect(m - 3, 34, 6, 1286, M3)
    for i, y in enumerate(range(120, 1290, 106)):
        half = 82 + min(i, 5) * 3
        plate(c, block(m - half, y, half * 2, 42, 11), L1, L3, D2, 5)
        plate(c, block(m - half + 14, y + 11, half * 2 - 28, 20, 5), D2, None, L2, 3)
        both_rect(c, m - half + 20, y + 16, 24, 9, M1)
        both_rect(c, m - half + 24, y + 18, 16, 5, M3)
        c.rect(m - 14, y + 13, 28, 16, M2)
        c.rect(m - 7, y + 15, 14, 12, WHITE)
    # The muzzle
    both_plate(c, [(m + 20, 4), (m + 62, 4), (m + 88, 34), (m + 88, 84), (m + 62, 104), (m + 20, 92)], L1, L3, D2, 6)
    both_rect(c, m - 76, 40, 34, 9, BLACK)
    both_rect(c, m - 73, 42, 28, 5, HOT)
    both_rect(c, m - 76, 60, 34, 9, BLACK)
    both_rect(c, m - 73, 62, 28, 5, HOT)

    # Cables from the reactors into the gun
    for side in (1, -1):
        for offset in (0, 26, 52):
            way = [(m + side * (LANCE_REACTORS[0] - 20), LANCE_REACTORS[1] - 40 + offset), (m + side * 110, 1400 + offset), (m + side * 60, 1330 + offset * 0.6),
                   (m, 1290 + offset * 0.4)]
            tube(c, way, 11, 11, ((BLACK, 1.0), (M1, 0.62), (M2, 0.26)), 60)
    # The bridge, behind the gun
    outlined(c, [(0, 1296), (44, 1310), (78, 1360), (84, 1470), (62, 1560), (0, 1590)], D4, L2, D2, 7)
    outlined(c, [(0, 1320), (32, 1332), (56, 1372), (58, 1440), (34, 1486), (0, 1496)], L1, L3, D3, 5)
    middle(c, [(0, 1346), (30, 1354), (44, 1378), (0, 1370)], BLACK)
    windows(c, m - 34, 1361, 10, 7, PALE)
    lamp(c, m, 1430, 24, R1, R3, PALE)
    for y in (1508, 1528, 1548):
        middle(c, [(0, y), (42, y - 4), (40, y + 6), (0, y + 10)], BLACK)
        middle(c, [(0, y + 2), (34, y - 1), (32, y + 4), (0, y + 7)], R2)
    for side in (1, -1):
        x, y = m + side * LANCE_REACTORS[0], LANCE_REACTORS[1]
        c.ngon(x, y, 112, 8, BLACK, math.pi / 8)
        c.ngon(x, y, 104, 8, L1, math.pi / 8)
        stamp(c, lance_reactor(), x, y)
    # Engines
    outlined(c, [(0, 1610), (70, 1620), (120, 1660), (150, 1740), (150, 1822), (0, 1822)], D3, L2, D1, 7)
    for y in range(1640, 1800, 24):
        middle(c, [(0, y), (52 + (y - 1640) * 0.3, y + 8), (52 + (y - 1640) * 0.3, y + 18), (0, y + 12)], D1)
        middle(c, [(0, y + 4), (30 + (y - 1640) * 0.3, y + 9), (30 + (y - 1640) * 0.3, y + 14), (0, y + 9)], R2)
    for x, w in ((0, 86), (100, 74), (190, 64)):
        for side in ((1, -1) if x else (1,)):
            left = m + side * x - w / 2
            c.poly([(left + 8, 1800), (left + w - 8, 1800), (left + w, 1866), (left, 1866)], BLACK)
            c.poly([(left + 13, 1806), (left + w - 13, 1806), (left + w - 6, 1856), (left + 6, 1856)], L1)
            c.poly([(left + 15, 1806), (left + w - 15, 1806), (left + w - 14, 1816), (left + 14, 1816)], L3)
            c.rect(left + 5, 1850, w - 10, 14, HOT)
            c.rect(left + 14, 1853, w - 28, 7, PALE)
    return c


def gate_ring():
    """3C. The gate that all of them came through. The hole itself is drawn by the game."""
    c = canvas(1040, 1040)
    m, rng = 520, random.Random(9)

    def at(r, a):
        return m + r * math.cos(a), m + r * math.sin(a)

    def band(r1, r2, a1, a2, steps=8):
        turns = [a1 + (a2 - a1) * i / steps for i in range(steps + 1)]
        return [at(r2, a) for a in turns] + [at(r1, a) for a in reversed(turns)]

    # Both halves, because one shape can't have a hole
    for r1, r2, color in ((352, 512, BLACK), (360, 504, D2), (360, 366, L2), (496, 504, L1), (376, 402, BLACK), (380, 398, V0)):
        for start in (0, math.pi):
            c.poly(band(r1, r2, start - 0.01, start + math.pi + 0.01, 70), color)
    for i in range(16):
        a = i * math.tau / 16
        plate(c, band(412, 490, a + 0.02, a + math.tau / 16 - 0.02, 5), (D3, D4)[i % 2], (L1, L2)[i % 2], D1, 5)
        plate(c, band(430, 470, a + 0.07, a + math.tau / 16 - 0.07, 4), (D4, D2)[i % 2], None, (D2, L1)[i % 2], 3)
        for j in range(5):
            x, y = at(480, a + 0.09 + j * 0.045)
            if rng.random() < 0.7:
                c.rect(x - 2, y - 2, 5, 5, WARM)
    # Coils around the inside
    for i in range(48):
        a = i * math.tau / 48
        c.line(at(372, a), at(406, a), 15, BLACK)
        c.line(at(374, a), at(404, a), 9, L1 if i % 2 else D4)
        x, y = at(388, a + math.tau / 96)
        c.circle(x, y, 5, V2)
        c.circle(x, y, 2.5, V4)
    # Beds of the pylons
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        plate(c, band(356, 508, a - 0.2, a + 0.2, 6), L1, L3, D2, 6)
        for side in (-0.17, 0.17):
            for r in range(376, 500, 30):
                c.poly([at(r, a + side - 0.018), at(r + 15, a + side - 0.018), at(r + 21, a + side + 0.018), at(r + 6, a + side + 0.018)], GOLD)
    for a in (0, math.pi / 2, math.pi, -math.pi / 2):
        for turn in (-0.05, 0.03):
            on_hull(c, lambda p: p.poly(band(416, 486, a + turn, a + turn + 0.04, 2), R2))
    return c


def gate_pylon():
    """Holds the gate open. The claw is at the top, which is toward the hole."""
    c = canvas(250, 360)
    # Claws that hold the light between them
    both_plate(c, [(74, 150), (40, 120), (32, 62), (58, 14), (76, 4), (84, 16), (68, 60), (76, 98), (104, 126)], L1, L3, D2, 6)
    both(c, [(52, 60), (62, 34), (68, 38), (59, 64)], V2)
    both(c, [(54, 72), (60, 72), (68, 102), (62, 104)], V2)
    c.poly([(125, 6), (134, 60), (142, 118), (108, 118), (116, 60)], BLACK)
    c.poly([(125, 20), (131, 62), (137, 114), (113, 114), (119, 62)], V1)
    c.poly([(125, 34), (128, 64), (131, 112), (119, 112), (122, 64)], V3)
    # The body
    outlined(c, [(0, 112), (58, 120), (92, 160), (100, 220), (92, 300), (60, 346), (0, 350)], D3, L2, D1, 7)
    outlined(c, [(0, 132), (44, 138), (70, 170), (76, 220), (68, 284), (44, 318), (0, 322)], D4, L2, D2, 5)
    for i in range(8):
        a = i * math.tau / 8 + math.pi / 8
        c.line((125 + math.cos(a) * 44, 216 + math.sin(a) * 44), (125 + math.cos(a) * 66, 216 + math.sin(a) * 66), 12, BLACK)
        c.line((125 + math.cos(a) * 44, 216 + math.sin(a) * 44), (125 + math.cos(a) * 63, 216 + math.sin(a) * 63), 6, L2)
    for radius, color in ((53, BLACK), (48, V1), (39, V0), (34, V2), (23, V3), (12, V4), (6, WHITE)):
        c.circle(125, 216, radius, color)
    for y in (286, 300):
        middle(c, [(0, y), (36, y), (33, y + 7), (0, y + 7)], BLACK)
        middle(c, [(0, y + 2), (30, y + 2), (28, y + 5), (0, y + 5)], V3)
    both_rect(c, 34, 190, 11, 74, BLACK)
    both_rect(c, 37, 194, 5, 66, R2)
    on_hull(c, lambda p: both(p, [(40, 272), (62, 284), (70, 306), (50, 304)], R2))
    # Cables into the ring
    for x in (92, 112):
        both_rect(c, x, 338, 11, 22, BLACK)
        both_rect(c, x + 3, 340, 5, 20, V2)
    return c


def gate_hole(size=720):
    """Only for these pictures: about what wormhole.gdshader draws."""
    c = canvas(size, size)
    f, m, rng = getattr(c, "f", 1), size / 2, random.Random(4)
    dots = [[rng.random() for _ in range(64)] for _ in range(64)]
    for y in range(size * f):
        for x in range(size * f):
            dx, dy = (x / f - m) / m, (y / f - m) / m
            r = math.hypot(dx, dy)
            if r >= 1:
                continue
            a = math.atan2(dy, dx)
            arms = (0.5 + 0.5 * math.sin(a * 3 + 8 * math.log(max(r, 0.02)))) ** 2
            thin = (0.5 + 0.5 * math.sin(a * 7 + 11 * math.log(max(r, 0.02)))) ** 5
            glow = math.exp(-((r - 0.42) / 0.045) ** 2)
            value = 0 if r < 0.4 else (1 - r) * (0.9 + 2.6 * arms + 1.4 * thin) + glow * 3.4 + (dots[y // 2 % 64][x // 2 % 64] - 0.5) * 0.5
            level = min(int(max(value, 0) * 1.55), 5)
            if r > 0.95 and level < 1:
                continue
            c.rows[y][x] = HOLE if r < 0.39 else (V0, V1, V2, V3, V4, WHITE)[level]
    return c


def gate_bow():
    """What comes through at the end: the front of a dreadnought, pointing up."""
    c = canvas(520, 860)
    rng = random.Random(21)
    half = [(0, 6), (30, 22), (66, 96), (120, 210), (170, 330), (206, 470), (236, 640), (250, 860), (0, 860)]
    outlined(c, half, D3, L1, D1, 9)
    for points, shade in (([(18, 40), (56, 110), (96, 200), (18, 200)], L1), ([(18, 214), (104, 214), (150, 330), (18, 330)], D4),
                          ([(18, 344), (156, 344), (190, 470), (200, 520), (18, 520)], L1), ([(18, 534), (204, 534), (226, 680), (18, 680)], D4),
                          ([(18, 694), (228, 694), (240, 860), (18, 860)], D3)):
        both_plate(c, [(260 + x, y) for x, y in points], shade, shade + 2, max(shade - 2, 1), 5)
    for y, x2 in ((226, 100), (556, 200)):
        for side in (1, -1):
            on_hull(c, lambda p: p.poly([(260 + side * 26, y), (260 + side * x2, y), (260 + side * (x2 + 8), y + 26), (260 + side * 26, y + 26)], R2))
    # Teeth like a ram, and two guns that look through the gate first
    middle(c, [(0, 12), (18, 32), (38, 84), (0, 104)], K2)
    middle(c, [(0, 12), (8, 32), (14, 84), (0, 100)], K3)
    for x, y in ((66, 300), (112, 440), (150, 610)):
        for side in (1, -1):
            c.ngon(260 + side * x, y, 52, 8, BLACK, math.pi / 8)
            c.ngon(260 + side * x, y, 45, 8, D2, math.pi / 8)
            stamp(c, make_boss.turret(), 260 + side * x, y, 0, 0.56)
            stamp(c, make_boss.turret_gun(), 260 + side * x + side * 4, y - 12, side * 0.28, 0.62)
    c.rect(246, 120, 28, 740, BLACK)
    c.rect(251, 124, 18, 736, D1)
    for y in range(140, 860, 34):
        c.rect(251, y, 18, 6, D4)
        c.rect(255, y + 14, 10, 8, HOT if y % 68 else R2)
    for y in (380, 480, 640, 740, 800):
        for side in (1, -1):
            windows(c, 260 + (34 if side > 0 else -34 - 11 * 9), y + rng.randrange(-8, 9), 9, 11, WARM)
    return c


def gate(is_coming=False):
    c = canvas(1060, 1060)
    m = 530
    stamp(c, gate_hole(), m, m, 0, 1.08)
    if is_coming:
        # Only what has come out of the hole so far
        bow, inside = gate_bow(), canvas(c.w, c.h)
        stamp(inside, bow, m, m + 210, math.pi, 0.6)
        f = getattr(c, "f", 1)
        for y in range(round((m - 150) * f), c.h * f):
            source, target = inside.rows[y], c.rows[y]
            for x in range(c.w * f):
                # The edge of the black hole cuts it off
                if source[x] and (y / f > m or math.hypot(x / f - m, y / f - m) < 151):
                    target[x] = source[x]
        ring = gate_ring()
        stamp(c, ring, m, m)
        for y in range(round((m + 330) * f), c.h * f):
            source, target = inside.rows[y], c.rows[y]
            for x in range(c.w * f):
                if source[x]:
                    target[x] = source[x]
    else:
        stamp(c, gate_ring(), m, m)
    for i in range(4):
        angle = math.pi / 4 + i * math.pi / 2
        # Points to the middle
        stamp(c, gate_pylon(), m + math.sin(angle) * 500, m - math.cos(angle) * 500, angle + math.pi)
    return c


PICTURES = {
    "Flagship": flagship, "Flagship_empty": lambda: flagship(False), "Flight_deck_empty": lambda: flight_deck(False),
    "Flagship_hangar_lost": flagship_hangar, "Flight_deck": flight_deck, "Ironclad": ironclad,
    "Kraken": kraken, "Kraken_body": kraken_body, "Kraken_arm": kraken_arm, "Kraken_claw": kraken_claw,
    "Angler": lambda: angler(False), "Angler_open": angler, "Angler_lantern": lantern,
    "Bloom_open": bloom, "Bloom_shut": lambda: bloom(False), "Bloom_two_lost": lambda: bloom(False, (0, 1)),
    "Bloom_petal": bloom_petal, "Bloom_petal_shut": lambda: bloom_petal(False), "Bloom_core": bloom_core, "Bloom_pod": bloom_pod,
    "Ring_section": ring_section, "Ring_section_lost": lambda: ring_section(True), "Ring_eye": ring_eye,
    "Lance": lance, "Lance_reactor": lance_reactor, "Lance_thruster": lance_thruster,
    "Gate": gate, "Gate_last_seconds": lambda: gate(True), "Gate_ring": gate_ring, "Gate_pylon": gate_pylon, "Gate_bow": gate_bow,
}


# =========================
# THE SAME ONES AS PENCIL ON PAPER
# =========================


def merge(counts):
    """Like the one in make_workshop.py, but these pictures have more colors, and black must
    never end up in one group with a dark deck."""
    groups, number = [], {}
    for color in sorted(counts, key=counts.get, reverse=True):
        near = next((i for i, other in enumerate(groups) if math.dist(color, other) < 11), None)
        if near is None:
            groups.append(color)
            near = len(groups) - 1
        number[color] = near + 1
    return groups, number


NORMAL = make_boss.Canvas


def draw(name):
    make_boss.SPRITES = OUT
    # The Workshop style of the picture before has exchanged it
    make_boss.Canvas = make_pictures.Canvas = NORMAL
    PICTURES[name]().save(name)

    import make_workshop

    make_workshop.merge = merge
    # So that the black of the lines never counts as what the ship is made of
    make_workshop.light = lambda color: (color[0] * 0.3 + color[1] * 0.59 + color[2] * 0.11) * 0.9
    make_workshop.SPRITES, make_workshop.OUT = OUT, os.path.join(OUT, "workshop")
    make_pictures.PICTURES.update(PICTURES)
    done = make_workshop.draw_picture(name + ".png")
    make_workshop.save(name + ".png", *done)
    # Only the game needs that file
    os.remove(os.path.join(make_workshop.OUT, name + ".png.import"))


if __name__ == "__main__":
    from multiprocessing import Pool

    os.makedirs(os.path.join(OUT, "workshop"), exist_ok=True)
    with Pool(8) as pool:
        pool.map(draw, sys.argv[1:] or list(PICTURES), 1)
