"""Draws the precursors: the Relic, the three Echo weapons, the Caretakers and the clues.

Run it after changing something: python tools/make_precursors.py
With names it only draws those. Then run tools/make_workshop.py with the same names.
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import make_boss
import make_pictures
from make_pictures import both, both_circle, both_rect, middle, BLACK, HOT, WARM
from make_pictures import PALE as GLOW

# Pale like old china, and never quite white, or it would be the brightest thing in a fight.
# The light of the Relic is cold. Whatever is hostile glows red, like all other enemies.
FIRST = len(make_boss.COLORS)
make_boss.COLORS.extend([
    (14, 16, 20), (44, 48, 55), (78, 83, 90), (116, 121, 124), (158, 161, 158), (206, 206, 196),
    (24, 84, 98), (84, 196, 214), (222, 252, 255), (25, 27, 33), (36, 39, 47)])
P0, P1, P2, P3, P4, P5, L1, L2, L3, K1, K2 = range(FIRST, len(make_boss.COLORS))


def canvas(w, h):
    # Asked every time, because the large pictures exchange it
    return make_boss.Canvas(w, h)


# =========================
# SHAPES
# =========================


def around(x, y, r, degrees):
    """0 is up, and it goes clockwise."""
    a = math.radians(degrees)
    return x + math.sin(a) * r, y - math.cos(a) * r


def arc(c, x, y, inner, outer, start, end, color):
    steps = max(int(abs(end - start) / 3), 2)
    turns = [start + (end - start) * i / steps for i in range(steps + 1)]
    c.poly([around(x, y, outer, t) for t in turns] + [around(x, y, inner, t) for t in turns[::-1]], color)


def shell(c, x, y, inner, outer, start, end, colors=(P2, P3, P5)):
    """A piece of a ring: dark edge, body, and a lit rim outside."""
    body, light, rim = colors
    edge = math.degrees(2.5 / outer)
    arc(c, x, y, inner, outer, start, end, P0)
    arc(c, x, y, inner + 2, outer - 2, start + edge, end - edge, body)
    arc(c, x, y, (inner + outer) / 2, outer - 2, start + edge, end - edge, light)
    arc(c, x, y, outer - 4, outer - 2, start + edge * 2, end - edge * 2, rim)


def shells(c, x, y, inner, outer, start, end, colors=(P2, P3, P5)):
    shell(c, x, y, inner, outer, start, end, colors)
    shell(c, x, y, inner, outer, -end, -start, colors)


def blade(c, half, colors=(P2, P3, P5)):
    """A long plate in the middle, brighter toward its ridge."""
    top, bottom = half[0][1], half[-1][1]
    middle(c, half, P0)
    for part, color in zip((0.8, 0.5, 0.12), colors):
        middle(c, [(x * part, top + 4 + (y - top) * (bottom - top - 8) / (bottom - top)) for x, y in half], color)


def side_plate(c, points, colors=(P2, P3, P5)):
    x0, y0 = sum(x for x, _ in points) / len(points), sum(y for _, y in points) / len(points)
    both(c, points, P0)
    for part, color in zip((0.84, 0.52), colors):
        both(c, [(x0 + (x - x0) * part, y0 + (y - y0) * part) for x, y in points], color)


def eye(c, x, y, r, dark, normal, bright):
    c.circle(x, y, r, P0)
    c.circle(x, y, r * 0.8, dark)
    c.circle(x, y, r * 0.55, normal)
    c.circle(x, y, r * 0.28, bright)


# =========================
# THE SHIP
# =========================


def relic():
    """Pieces that belong together and don't touch each other."""
    c = canvas(210, 330)
    m, y = 105, 192
    # The bow, as thin as a needle at the tip
    blade(c, [(0, 3), (7, 26), (17, 66), (22, 100), (15, 122), (0, 130)])
    middle(c, [(0, 40), (2, 48), (2, 84), (0, 92)], L2)
    # Two crescents carry the medium guns
    shells(c, m, y, 66, 99, 38, 142)
    shells(c, m, y, 71, 74, 46, 134, (L1, L2, L2))
    # A broken ring around the large one
    shells(c, m, y, 42, 58, 16, 164)
    c.circle(m, y, 35, P0)
    c.circle(m, y, 32, P1)
    c.circle(m, y, 27, P0)
    c.circle(m, y, 25, P2)
    # The stern, two blades that end in light
    side_plate(c, [(m + 24, 252), (m + 44, 250), (m + 62, 272), (m + 52, 306), (m + 34, 322), (m + 26, 296)])
    blade(c, [(0, 256), (9, 266), (12, 292), (0, 316)])
    for at, low in ((44, 310), (0, 312)):
        for side in (1, -1):
            c.circle(m + at * side, low, 6, L1)
            c.circle(m + at * side, low, 4.2, L2)
            c.circle(m + at * side, low, 2, L3)
    return c


# =========================
# THE WEAPONS
# =========================


def fork(size, bars):
    """A tuning fork. It has as many lights as its shot has lives."""
    c, m, y = make_pictures.weapon(size, L2, L3)
    s = {"small": 1, "medium": 1.3, "large": 1.72}[size]
    both(c, [(m + 2 * s, y - 2 * s), (m + 6.6 * s, y - 7 * s), (m + 6.2 * s, 2 * s), (m + 4.4 * s, 1), (m + 2.6 * s, 4 * s), (m + 2.6 * s, y - 9 * s)], P0)
    both(c, [(m + 3.2 * s, y - 5 * s), (m + 5.6 * s, y - 8 * s), (m + 5.3 * s, 3.4 * s), (m + 4.4 * s, 2.6 * s), (m + 3.6 * s, 5 * s)], P4)
    both(c, [(m + 4.7 * s, y - 8 * s), (m + 5.6 * s, y - 8 * s), (m + 5.3 * s, 3.4 * s), (m + 4.7 * s, 3 * s)], P5)
    # The light hangs between the prongs
    top, room = 4 * s, (y - 13 * s) / bars
    for i in range(bars):
        at = top + room * i
        middle(c, [(0, at), (1.7 * s, at + room * 0.2), (1.7 * s, at + room * 0.6), (0, at + room * 0.78)], L2)
        middle(c, [(0, at + room * 0.12), (0.8 * s, at + room * 0.25), (0.8 * s, at + room * 0.5), (0, at + room * 0.62)], L3)
    return c


# =========================
# THE CARETAKERS
# =========================

HULL = (K2, P1, P4)


def tick():
    c = canvas(46, 46)
    shell(c, 23, 23, 13, 21, -150, -30, HULL)
    shell(c, 23, 23, 13, 21, 30, 150, HULL)
    middle(c, [(0, 1), (3, 8), (0, 15)], P4)
    eye(c, 23, 23, 8, make_boss.R1, HOT, GLOW)
    return c


def pendulum():
    """A bob on a long arm."""
    c = canvas(130, 190)
    blade(c, [(0, 60), (8, 70), (12, 150), (5, 186), (0, 186)], HULL)
    shells(c, 65, 56, 34, 53, 22, 128, HULL)
    shells(c, 65, 56, 20, 28, 10, 170, (K1, K2, P2))
    eye(c, 65, 56, 15, make_boss.R1, HOT, GLOW)
    middle(c, [(0, 2), (5, 14), (3, 30), (0, 34)], P4)
    side_plate(c, [(80, 126), (104, 140), (96, 164), (78, 158)], HULL)
    both_rect(c, 84, 164, 9, 5, HOT)
    return c


def sundial():
    """Flat and round, with one blade that throws a shadow."""
    c = canvas(180, 180)
    for i in range(8):
        shell(c, 90, 90, 62, 86, i * 45 + 4, i * 45 + 41, HULL)
    for i in range(8):
        x, y = around(90, 90, 74, i * 45 + 22.5)
        c.circle(x, y, 3, HOT if i % 2 else make_boss.R2)
    c.circle(90, 90, 54, P0)
    c.circle(90, 90, 51, K1)
    arc(c, 90, 90, 40, 43, 0, 359, P1)
    c.poly([(90, 90), around(90, 90, 47, 128), around(90, 90, 47, 152)], P0)
    middle(c, [(0, 40), (5, 84), (9, 100), (0, 108)], P0)
    middle(c, [(0, 46), (3, 84), (6, 98), (0, 104)], P4)
    eye(c, 90, 96, 9, make_boss.R1, HOT, GLOW)
    return c


def hourglass():
    c = canvas(170, 230)
    for up in (1, -1):
        def at(points):
            return [(x, 115 - up * y) for x, y in points]
        middle(c, at([(0, 104), (52, 98), (60, 82), (30, 40), (9, 8), (0, 8)][::up]), P0)
        middle(c, at([(0, 98), (48, 93), (54, 82), (26, 40), (6, 10), (0, 10)][::up]), K2)
        middle(c, at([(0, 84), (38, 80), (22, 48), (0, 40)][::up]), K1)
        middle(c, at([(0, 107), (62, 100), (66, 90), (0, 97)][::up]), P4)
    # What has already run through
    middle(c, [(0, 160), (14, 178), (34, 197), (0, 201)], make_boss.R2)
    middle(c, [(0, 170), (8, 182), (20, 195), (0, 198)], HOT)
    middle(c, [(0, 44), (26, 40), (12, 62), (0, 68)], make_boss.R1)
    shells(c, 85, 115, 60, 76, 62, 118, HULL)
    eye(c, 85, 115, 12, make_boss.R1, HOT, GLOW)
    return c


def escapement():
    """A wheel with teeth, and four guns like the hands of a clock."""
    c = canvas(270, 270)
    for i in range(12):
        a = i * 30 + 15
        c.poly([around(135, 135, 88, a - 9), around(135, 135, 112, a - 2), around(135, 135, 112, a + 5), around(135, 135, 88, a + 9)], P0)
        c.poly([around(135, 135, 88, a - 6), around(135, 135, 109, a - 0.5), around(135, 135, 109, a + 3.5), around(135, 135, 88, a + 6)], P2)
    for i in range(4):
        shell(c, 135, 135, 62, 94, i * 90 + 12, i * 90 + 78, HULL)
        for turn, r1, r2, half, color in ((0, 34, 133, 9, P0), (0, 38, 130, 6, P3), (0, 60, 126, 2.4, HOT)):
            a = i * 90
            c.poly([around(135, 135, math.hypot(r1, half), a + math.degrees(math.atan2(half, r1))), around(135, 135, math.hypot(r2, half * 0.55), a + math.degrees(math.atan2(half * 0.55, r2))),
                    around(135, 135, math.hypot(r2, half * 0.55), a - math.degrees(math.atan2(half * 0.55, r2))), around(135, 135, math.hypot(r1, half), a - math.degrees(math.atan2(half, r1)))], color)
    c.circle(135, 135, 46, P0)
    c.circle(135, 135, 42, K2)
    arc(c, 135, 135, 32, 35, 0, 359, P4)
    eye(c, 135, 135, 22, make_boss.R1, HOT, GLOW)
    return c


def midnight(lit=0):
    """Twelve lamps. The game lights them by itself, see Midnight.cs."""
    c = canvas(400, 440)
    m, y = 200, 205
    blade(c, [(0, 250), (26, 270), (34, 350), (14, 432), (0, 436)], HULL)
    side_plate(c, [(248, 330), (296, 340), (318, 380), (276, 424), (252, 392)], HULL)
    for at in (74, 100):
        both_rect(c, m + at - 6, 398, 14, 6, HOT)
    for i in range(12):
        shell(c, m, y, 134, 178, i * 30 + 3, i * 30 + 27, HULL)
        x, z = around(m, y, 156, i * 30 + 15)
        c.circle(x, z, 10, P0)
        c.circle(x, z, 7.5, HOT if i < lit else K1)
        if i < lit:
            c.circle(x, z, 3.6, GLOW)
    shells(c, m, y, 88, 122, 20, 160, HULL)
    c.circle(m, y, 78, P0)
    c.circle(m, y, 74, K1)
    arc(c, m, y, 60, 64, 0, 359, P2)
    # Both hands point up
    middle(c, [(0, y - 200), (9, y - 176), (6, y - 30), (0, y - 24)], P0)
    middle(c, [(0, y - 192), (5, y - 174), (3, y - 30), (0, y - 28)], P5)
    eye(c, m, y, 32, make_boss.R1, HOT, GLOW)
    return c


def midnight_echo():
    """What Midnight leaves behind: a small dial of light with one hand."""
    c = canvas(44, 44)
    arc(c, 22, 22, 15, 21, 12, 348, make_boss.R1)
    arc(c, 22, 22, 16.5, 19.5, 16, 344, HOT)
    c.circle(22, 22, 6, make_boss.R1)
    c.circle(22, 22, 4, HOT)
    c.circle(22, 22, 2, GLOW)
    middle(c, [(0, 1), (3, 8), (1.5, 20), (0, 20)], HOT)
    middle(c, [(0, 4), (1.2, 9), (0.6, 18), (0, 18)], GLOW)
    return c


# =========================
# SHOTS
# =========================


def echo_ammo(w, h):
    """A wave of light, round in front."""
    c, m = canvas(w, h), w / 2
    middle(c, [(0, 0), (m * 0.75, h * 0.16), (m, h * 0.42), (m * 0.5, h * 0.34), (0, h * 0.3)], L2)
    middle(c, [(0, h * 0.07), (m * 0.5, h * 0.17), (m * 0.4, h * 0.26), (0, h * 0.24)], L3)
    middle(c, [(0, h * 0.4), (m * 0.55, h * 0.48), (m * 0.6, h * 0.66), (m * 0.25, h * 0.6), (0, h * 0.58)], L2)
    middle(c, [(0, h * 0.72), (m * 0.3, h * 0.78), (0, h)], L1)
    return c


def hand():
    """What the Escapement throws: the hand of a clock."""
    c = canvas(12, 46)
    middle(c, [(0, 0), (6, 12), (3, 40), (0, 46)], make_boss.R1)
    middle(c, [(0, 2), (4, 12), (1.8, 38), (0, 42)], HOT)
    middle(c, [(0, 5), (1.8, 13), (0.8, 32), (0, 36)], GLOW)
    return c


# =========================
# CLUES
# =========================


def clue_site():
    """A piece of something pale and round, with a cold light in it."""
    c = canvas(150, 150)
    m = 75
    shell(c, m, m, 46, 70, 24, 128)
    shell(c, m, m, 46, 70, 150, 206)
    shell(c, m, m, 46, 70, 232, 338, (P1, P2, P4))
    shell(c, m, m, 30, 40, -70, 60, (P1, P2, P4))
    shell(c, m, m, 30, 40, 100, 215)
    arc(c, m, m, 57, 60, 32, 120, L1)
    arc(c, m, m, 57, 60, 240, 300, L1)
    c.circle(m, m, 19, P0)
    c.circle(m, m, 16, L1)
    c.circle(m, m, 11, L2)
    c.circle(m, m, 5.5, L3)
    return c


PICTURES = {
    "Relic": relic,
    "Echo_blaster": lambda: fork("small", 1), "Echo_cannon": lambda: fork("medium", 2), "Echo_battery": lambda: fork("large", 3),
    "Tick": tick, "Pendulum": pendulum, "Sundial": sundial, "Hourglass": hourglass, "Escapement": escapement, "Midnight": midnight,
    "Midnight_echo": midnight_echo, "Echo_ammo": lambda: echo_ammo(9, 17), "Echo_cannon_ammo": lambda: echo_ammo(17, 34),
    "Echo_battery_ammo": lambda: echo_ammo(29, 58), "Hand": hand, "Clue_site": clue_site,
}


if __name__ == "__main__":
    wanted = sys.argv[1:] or PICTURES
    for name in wanted:
        PICTURES[name]().save(name)
    print(" ".join(wanted))
