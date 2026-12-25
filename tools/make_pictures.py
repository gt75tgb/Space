"""Draws the ships, enemies, weapons and items that were added together in packs.

Run it again after changing something: python tools/make_pictures.py
With a folder it only makes one big picture of everything in there, to look at.

Weapons: the middle of the round base is where they turn. Small ones are 19 × 38,
medium ones 25 × 50 and large ones 33 × 65, each 30% bigger than the one before.
"""

import math
import random
import sys

import make_boss
from make_boss import (
    BLACK, D1, D2, D3, D4, L1, L2, L3, R1, R2, R3, HOT, WARM, PALE, GOLD, B1, B2, B3, M1, M2, M3,
    Canvas, block, plate)

# More colors, for the ships of the players and for energy
FIRST = len(make_boss.COLORS)
make_boss.COLORS.extend([
    (13, 12, 13), (21, 18, 18), (29, 25, 25), (39, 34, 35), (52, 46, 48),
    (24, 70, 86), (36, 104, 124), (70, 160, 176), (24, 23, 48), (40, 38, 78),
    (34, 10, 18), (96, 24, 44), (150, 40, 66),
    (20, 66, 40), (40, 130, 74), (110, 220, 140), (200, 255, 214),
    (20, 74, 90), (44, 170, 200), (190, 245, 255),
    (96, 92, 30), (74, 70, 72), (112, 110, 116), (152, 150, 158), (196, 194, 202),
])
S0, S1, S2, S3, S4, C1, C2, C3, N1, N2, E0, E1, E2, G1, G2, G3, G4, T1, T2, T3, OLIVE, GRAY, SMOKE1, SMOKE2, SMOKE3 = range(
    FIRST, len(make_boss.COLORS))


def both(c, points, color):
    """The same shape on both sides."""
    c.poly(points, color)
    c.poly([(c.w - x, y) for x, y in points], color)


def both_rect(c, x, y, w, h, color):
    c.rect(x, y, w, h, color)
    c.rect(c.w - x - w, y, w, h, color)


def both_circle(c, x, y, r, color):
    c.circle(x, y, r, color)
    c.circle(c.w - x, y, r, color)


def middle(c, half, color):
    """A shape around the middle. Half is its right side from top to bottom."""
    m = c.w / 2
    c.poly([(m + x, y) for x, y in half] + [(m - x, y) for x, y in half[::-1]], color)


# =========================
# SHIPS OF THE PLAYERS
# =========================


def engines(c, places, y, w=26):
    for x in places:
        both_rect(c, x - w / 2, y, w, 6, E1)
        both_rect(c, x - w / 2 + 3, y + 1, w - 6, 3, E2)


def broadside():
    c = Canvas(170, 310)
    middle(c, [(0, 4), (16, 10), (34, 44), (62, 70), (74, 92), (74, 232), (58, 262), (50, 300), (0, 300)], S1)
    middle(c, [(0, 12), (10, 18), (26, 50), (40, 80), (40, 250), (30, 290), (0, 290)], S2)
    both(c, [(92, 24), (102, 46), (98, 60), (88, 60)], C1)
    middle(c, [(0, 18), (8, 28), (14, 48), (10, 58), (0, 58)], C2)
    for y in (84, 180):
        both_rect(c, 14, y, 34, 56, S0)
        both_rect(c, 17, y + 3, 28, 50, S3)
        both_rect(c, 11, y + 16, 5, 24, S4)
    middle(c, [(0, 96), (22, 104), (22, 168), (0, 176)], S0)
    middle(c, [(0, 102), (16, 108), (16, 162), (0, 168)], N1)
    for y in range(112, 162, 12):
        middle(c, [(0, y), (10, y), (10, y + 4), (0, y + 4)], N2)
    both_rect(c, 46, 246, 14, 34, S3)
    c.circle(85, 226, 15, E0)
    c.circle(85, 226, 9, E1)
    engines(c, (54, 76), 298, 18)
    return c


def nest():
    c = Canvas(190, 290)
    middle(c, [(0, 6), (30, 10), (44, 40), (80, 70), (90, 96), (90, 214), (66, 244), (60, 280), (0, 280)], S1)
    middle(c, [(0, 12), (24, 16), (36, 44), (44, 70), (44, 236), (38, 272), (0, 272)], S2)
    middle(c, [(0, 18), (16, 22), (22, 40), (0, 46)], C2)
    # The bays of the fighters
    for y in (92, 148):
        both_rect(c, 10, y, 38, 46, S0)
        both_rect(c, 14, y + 4, 30, 38, N1)
        both(c, [(29, y + 10), (40, y + 34), (29, y + 28), (18, y + 34)], N2)
        both_rect(c, 14, y + 4, 30, 3, C1)
    middle(c, [(0, 130), (26, 136), (26, 214), (0, 220)], S3)
    for y in range(144, 212, 14):
        middle(c, [(0, y), (20, y), (20, y + 5), (0, y + 5)], S0)
    both_rect(c, 40, 216, 16, 30, S3)
    engines(c, (50, 78), 278, 20)
    return c


def juggernaut():
    c = Canvas(200, 310)
    middle(c, [(0, 8), (52, 8), (72, 30), (92, 60), (92, 250), (78, 272), (70, 300), (0, 300)], S1)
    middle(c, [(0, 16), (44, 16), (58, 36), (58, 280), (0, 280)], S2)
    # Heavy plates
    for y, h in ((64, 54), (126, 54), (188, 54)):
        both(c, [(10, y), (36, y - 6), (36, y + h), (10, y + h - 6)], S3)
        both_rect(c, 12, y + 2, 4, h - 10, S4)
    middle(c, [(0, 14), (38, 14), (46, 26), (46, 34), (0, 34)], C2)
    middle(c, [(0, 18), (32, 18), (36, 24), (0, 24)], C3)
    c.circle(100, 136, 42, S0)
    c.circle(100, 136, 37, S3)
    c.circle(100, 136, 30, S1)
    middle(c, [(0, 200), (30, 206), (30, 262), (0, 268)], S0)
    for y in range(212, 262, 12):
        middle(c, [(0, y), (24, y), (24, y + 5), (0, y + 5)], E0)
    engines(c, (46, 76), 298, 26)
    return c


def engineer():
    c = Canvas(160, 250)
    middle(c, [(0, 6), (26, 14), (40, 40), (40, 70), (64, 84), (72, 108), (72, 170), (52, 196), (44, 238), (0, 238)], S1)
    middle(c, [(0, 14), (20, 20), (30, 46), (30, 226), (0, 226)], S2)
    middle(c, [(0, 18), (14, 24), (18, 46), (0, 52)], C2)
    both_rect(c, 12, 104, 30, 54, OLIVE)
    both_rect(c, 15, 107, 24, 48, S1)
    both_rect(c, 24, 116, 6, 28, OLIVE)
    both_rect(c, 18, 126, 18, 6, OLIVE)
    # Arms for repairs
    both(c, [(20, 40), (28, 34), (40, 74), (32, 80)], S3)
    both(c, [(14, 22), (24, 18), (30, 38), (18, 42)], S4)
    both_circle(c, 18, 22, 6, OLIVE)
    middle(c, [(0, 170), (18, 174), (18, 214), (0, 218)], S0)
    middle(c, [(0, 178), (10, 180), (10, 208), (0, 210)], G1)
    engines(c, (58,), 236, 26)
    return c


def guardian():
    c = Canvas(190, 270)
    middle(c, [(0, 26), (40, 14), (84, 40), (92, 70), (88, 190), (70, 226), (58, 258), (0, 258)], S1)
    middle(c, [(0, 34), (34, 24), (66, 46), (70, 72), (60, 210), (48, 246), (0, 246)], S2)
    # What makes the shield in front
    both(c, [(95, 10), (58, 4), (12, 34), (8, 52), (54, 24), (95, 28)], T1)
    both(c, [(95, 14), (60, 9), (20, 36), (18, 44), (58, 20), (95, 23)], T2)
    middle(c, [(0, 46), (18, 50), (22, 74), (0, 82)], C2)
    both_rect(c, 16, 84, 26, 92, S0)
    both_rect(c, 19, 87, 20, 86, S3)
    c.circle(95, 180, 24, S0)
    c.circle(95, 180, 18, T1)
    c.circle(95, 180, 10, T2)
    c.circle(95, 180, 4, T3)
    engines(c, (52, 78), 256, 22)
    return c


def wraith():
    c = Canvas(130, 250)
    middle(c, [(0, 2), (8, 22), (20, 70), (30, 120), (58, 176), (60, 204), (34, 208), (28, 238), (0, 238)], S0)
    middle(c, [(0, 12), (5, 28), (14, 74), (20, 124), (22, 226), (0, 226)], S1)
    both(c, [(38, 128), (12, 184), (12, 196), (34, 192), (42, 150)], S2)
    middle(c, [(0, 40), (7, 56), (9, 84), (0, 92)], N2)
    middle(c, [(0, 48), (4, 58), (5, 78), (0, 84)], M1)
    both(c, [(44, 98), (48, 98), (50, 220), (46, 220)], M1)
    middle(c, [(0, 160), (14, 166), (14, 214), (0, 220)], S0)
    for y in range(172, 214, 10):
        middle(c, [(0, y), (10, y), (10, y + 3), (0, y + 3)], N1)
    engines(c, (52,), 236, 18)
    return c


def arsenal():
    c = Canvas(180, 290)
    middle(c, [(0, 8), (24, 12), (36, 40), (74, 52), (82, 70), (82, 226), (62, 244), (56, 280), (0, 280)], S1)
    middle(c, [(0, 14), (18, 18), (28, 44), (30, 270), (0, 270)], S2)
    middle(c, [(0, 20), (12, 24), (16, 44), (0, 50)], C2)
    # Magazines
    for x in (12, 34):
        both_rect(c, x, 66, 18, 152, S0)
        for y in range(72, 212, 18):
            both_rect(c, x + 3, y, 12, 13, S3)
            both_rect(c, x + 3, y, 12, 3, GOLD if x == 12 else R2)
    middle(c, [(0, 150), (20, 156), (20, 226), (0, 232)], S3)
    middle(c, [(0, 160), (13, 164), (13, 218), (0, 222)], S0)
    both_rect(c, 40, 232, 16, 30, S3)
    engines(c, (48, 72), 278, 20)
    return c


def reactor():
    c = Canvas(160, 270)
    middle(c, [(0, 4), (18, 12), (32, 44), (38, 90), (66, 110), (70, 190), (44, 214), (38, 258), (0, 258)], S1)
    middle(c, [(0, 12), (12, 18), (24, 48), (28, 246), (0, 246)], S2)
    middle(c, [(0, 18), (9, 26), (14, 48), (0, 56)], C2)
    c.circle(80, 152, 42, S0)
    c.circle(80, 152, 37, T1)
    c.circle(80, 152, 28, S0)
    c.circle(80, 152, 23, T2)
    c.circle(80, 152, 12, T3)
    for i in range(6):
        angle = i * math.tau / 6
        c.line((80 + math.cos(angle) * 25, 152 + math.sin(angle) * 25),
               (80 + math.cos(angle) * 41, 152 + math.sin(angle) * 41), 7, S3)
    both_rect(c, 14, 122, 10, 60, S3)
    both_rect(c, 17, 126, 4, 52, T2)
    middle(c, [(0, 206), (14, 208), (14, 236), (0, 238)], T1)
    engines(c, (56,), 256, 26)
    return c


def mothership():
    c = Canvas(216, 400)
    # Two hulls with the deck between them
    middle(c, [(0, 40), (30, 34), (30, 12), (48, 6), (62, 22), (70, 74), (98, 104), (98, 292), (80, 322), (74, 386), (0, 386)], S1)
    both(c, [(108, 48), (74, 42), (74, 20), (62, 14), (52, 26), (46, 80), (20, 112), (20, 284), (40, 312), (44, 374), (108, 374)], S2)
    # Glass at the end of both bows
    both(c, [(60, 20), (70, 26), (70, 40), (54, 40)], C2)
    both_rect(c, 57, 30, 12, 3, C3)
    # The ledges for the small guns
    for y in (112, 174, 236):
        both(c, [(14, y), (38, y + 4), (38, y + 38), (14, y + 42)], S0)
        both(c, [(17, y + 4), (35, y + 7), (35, y + 35), (17, y + 38)], S3)
        both_rect(c, 17, y + 18, 3, 7, G3)
    # The bridge below the big gun
    middle(c, [(0, 72), (24, 80), (30, 100), (30, 138), (20, 152), (0, 152)], S0)
    middle(c, [(0, 77), (20, 84), (25, 102), (25, 135), (17, 147), (0, 147)], S3)
    # The flight deck, with a runway in the middle
    middle(c, [(0, 158), (56, 158), (62, 168), (62, 300), (54, 310), (0, 310)], S0)
    middle(c, [(0, 162), (53, 162), (58, 170), (58, 298), (52, 306), (0, 306)], N1)
    middle(c, [(0, 162), (11, 162), (11, 306), (0, 306)], S1)
    for y in range(168, 302, 16):
        middle(c, [(0, y), (1.5, y), (1.5, y + 8), (0, y + 8)], S4)
        both_rect(c, 97, y + 2, 2, 3, G3)
    # The way out between the bows
    middle(c, [(0, 46), (9, 46), (9, 70), (0, 70)], N1)
    for y in (50, 58):
        middle(c, [(0, y + 5), (7, y + 7), (7, y + 4), (0, y)], G3)
    # Stern
    middle(c, [(0, 318), (28, 318), (28, 366), (0, 366)], S0)
    for y in range(323, 362, 10):
        middle(c, [(0, y), (22, y), (22, y + 4), (0, y + 4)], N2)
    both_rect(c, 44, 326, 26, 34, S3)
    engines(c, (50, 82), 384, 26)
    return c


def dreadnought():
    c = Canvas(184, 420)
    middle(c, [(0, 4), (10, 12), (24, 56), (44, 92), (64, 112), (80, 126), (80, 176), (62, 194), (62, 230),
               (80, 248), (80, 298), (64, 314), (56, 350), (48, 404), (0, 404)], S1)
    middle(c, [(0, 14), (7, 20), (18, 62), (34, 98), (34, 340), (30, 392), (0, 392)], S2)
    # The ram, and plates that lie over each other like scales
    middle(c, [(0, 4), (10, 12), (18, 38), (0, 30)], S4)
    for y in (70, 88):
        both(c, [(92, y), (92, y + 8), (70 - (y - 70) * 0.4, y + 20), (70 - (y - 70) * 0.4, y + 12)], S3)
    # A deep ring below every big gun, and the lift that brings its shells
    for y in (148, 272):
        both(c, [(14, y - 18), (28, y - 32), (58, y - 32), (66, y - 22), (66, y + 22), (58, y + 32), (28, y + 32), (14, y + 18)], S0)
        both(c, [(17, y - 17), (30, y - 28), (56, y - 28), (62, y - 20), (62, y + 20), (56, y + 28), (30, y + 28), (17, y + 17)], S3)
        both_circle(c, 42, y, 19, S0)
        both_circle(c, 42, y, 16.5, GRAY)
        both_circle(c, 42, y, 14.5, S1)
        both_rect(c, 66, y - 7, 10, 14, E0)
        both_rect(c, 68, y - 5, 8, 3, R2)
        both_rect(c, 68, y + 2, 8, 3, R2)
    # Armor along the waist
    both(c, [(33, 196), (46, 190), (46, 234), (33, 228)], S4)
    # The tower
    middle(c, [(0, 112), (14, 122), (17, 160), (17, 262), (12, 296), (0, 302)], S0)
    middle(c, [(0, 118), (10, 126), (13, 162), (13, 260), (9, 291), (0, 296)], S3)
    middle(c, [(0, 174), (10, 180), (12, 200), (0, 206)], C1)
    middle(c, [(0, 179), (7, 184), (8, 195), (0, 199)], C2)
    c.circle(92, 236, 12, S0)
    c.circle(92, 236, 9, E0)
    c.circle(92, 236, 5, E1)
    middle(c, [(0, 312), (20, 316), (20, 332), (0, 336)], S0)
    middle(c, [(0, 380), (24, 380), (24, 388), (0, 388)], S0)
    engines(c, (56, 80), 402, 20)
    return c


# =========================
# ENEMIES
# =========================


def outlined(c, half, fill, light=None, dark=None, outline=3):
    m = c.w / 2
    plate(c, [(m + x, y) for x, y in half] + [(m - x, y) for x, y in half[::-1]], fill, light, dark, outline)


def escort_carrier():
    c = Canvas(84, 124)
    outlined(c, [(0, 4), (12, 10), (20, 34), (38, 48), (38, 96), (26, 112), (14, 120), (0, 120)], D3, None, D2, 2)
    middle(c, [(0, 12), (7, 16), (11, 34), (0, 40)], R2)
    middle(c, [(0, 16), (3, 19), (5, 30), (0, 34)], WARM)
    # The hangar is open on both sides
    both_rect(c, 8, 54, 22, 38, BLACK)
    both_rect(c, 11, 57, 16, 32, R1)
    both(c, [(19, 62), (24, 80), (19, 76), (14, 80)], WARM)
    middle(c, [(0, 50), (9, 54), (9, 100), (0, 106)], D4)
    for y in (62, 74, 86):
        middle(c, [(0, y), (6, y), (6, y + 4), (0, y + 4)], D1)
    both_rect(c, 24, 116, 10, 5, HOT)
    return c


def breacher():
    c = Canvas(36, 42)
    outlined(c, [(0, 10), (9, 12), (12, 20), (12, 32), (6, 38), (0, 38)], D4, None, D2, 2)
    # Claws in front
    both(c, [(6, 14), (2, 4), (8, 0), (10, 4), (8, 8), (12, 13)], BLACK)
    both(c, [(7, 12), (4, 5), (8, 2), (9, 4), (7, 8), (10, 12)], L2)
    c.circle(18, 24, 6, BLACK)
    c.circle(18, 24, 4, R3)
    c.circle(18, 24, 2, WARM)
    both_rect(c, 9, 37, 5, 4, HOT)
    return c


def leech():
    c = Canvas(30, 34)
    outlined(c, [(0, 8), (8, 12), (11, 20), (7, 29), (0, 31)], D3, None, None, 2)
    for i in range(3):
        y = 10 + i * 6
        both(c, [(6, y), (1, y - 4 - i), (1, y - 1 - i), (7, y + 4)], L1)
    c.circle(15, 20, 6, M1)
    c.circle(15, 20, 4, M2)
    c.circle(15, 20, 2, M3)
    return c


def screener():
    c = Canvas(72, 82)
    outlined(c, [(0, 4), (12, 12), (16, 34), (32, 46), (32, 62), (14, 66), (10, 76), (0, 76)], D3, L1, D1)
    middle(c, [(0, 10), (5, 16), (5, 30), (0, 34)], R2)
    c.circle(36, 46, 13, BLACK)
    c.circle(36, 46, 10, L1)
    c.circle(36, 46, 6, B2)
    c.circle(36, 46, 3, B3)
    both_rect(c, 6, 46, 4, 14, B2)
    both_rect(c, 24, 76, 7, 5, HOT)
    return c


def veil():
    c = Canvas(78, 88)
    outlined(c, [(0, 8), (10, 10), (20, 24), (34, 32), (34, 58), (20, 70), (14, 80), (0, 80)], D2, D4, D1)
    # Nozzles for the smoke
    for y in (34, 48):
        both_rect(c, 3, y, 12, 9, BLACK)
        both_rect(c, 5, y + 2, 8, 5, GRAY)
    c.circle(39, 44, 14, BLACK)
    c.circle(39, 44, 11, D4)
    c.circle(39, 44, 7, GRAY)
    middle(c, [(0, 14), (4, 18), (4, 26), (0, 28)], HOT)
    both_rect(c, 26, 80, 7, 5, HOT)
    return c


def fire_ship():
    c = Canvas(54, 88)
    outlined(c, [(0, 3), (10, 14), (18, 34), (18, 64), (12, 80), (0, 80)], D2, L1, D1)
    for y, w in ((26, 8), (40, 12), (54, 12)):
        middle(c, [(0, y), (w, y + 3), (w, y + 9), (0, y + 9)], R1)
        middle(c, [(0, y + 2), (w - 3, y + 4), (w - 3, y + 7), (0, y + 7)], HOT)
        middle(c, [(0, y + 3), (w - 7, y + 4), (w - 7, y + 6), (0, y + 6)], PALE)
    both(c, [(9, 40), (2, 58), (2, 70), (9, 66)], BLACK)
    both(c, [(8, 46), (4, 58), (4, 66), (8, 63)], R2)
    both_rect(c, 17, 79, 9, 6, HOT)
    return c


def vanguard():
    """The boss of the first sector: two hangars in the sides, two launchers in front."""
    c = Canvas(280, 430)
    outlined(c, [(0, 8), (26, 20), (44, 70), (96, 96), (124, 140), (124, 300), (98, 348), (78, 412), (0, 412)], D3, L1, D1, 6)
    outlined(c, [(0, 28), (14, 40), (30, 84), (48, 124), (48, 340), (36, 392), (0, 392)], D4, L2, D2, 4)
    middle(c, [(0, 44), (9, 54), (14, 84), (0, 94)], HOT)
    middle(c, [(0, 52), (4, 58), (7, 78), (0, 84)], PALE)
    # The launchers
    both_rect(c, 44, 92, 36, 60, BLACK)
    both_rect(c, 47, 95, 30, 54, L1)
    both_circle(c, 62, 112, 11, BLACK)
    both_circle(c, 62, 112, 8, R2)
    both_circle(c, 62, 112, 4, HOT)
    both_rect(c, 52, 130, 20, 4, R3)
    both_rect(c, 52, 138, 20, 4, R3)
    # The hangars, open to the sides
    both_rect(c, 20, 170, 62, 116, BLACK)
    both_rect(c, 24, 174, 54, 108, D1)
    both_rect(c, 24, 174, 54, 5, WARM)
    both_rect(c, 24, 277, 54, 5, WARM)
    for y in (196, 232):
        both(c, [(51, y), (60, y + 24), (51, y + 18), (42, y + 24)], R3)
    for y in range(132, 340, 30):
        middle(c, [(0, y), (30, y + 4), (30, y + 18), (0, y + 22)], D2)
        middle(c, [(0, y + 8), (18, y + 10), (18, y + 13), (0, y + 15)], WARM)
    both_rect(c, 36, 300, 40, 26, L1)
    both_rect(c, 40, 304, 32, 6, R2)
    for x in (72, 104):
        both_rect(c, x, 404, 24, 16, BLACK)
        both_rect(c, x + 3, 408, 18, 10, HOT)
    return c


def cruiser():
    c = Canvas(190, 350)
    outlined(c, [(0, 6), (14, 22), (34, 70), (64, 100), (74, 130), (74, 260), (54, 290), (46, 336), (0, 336)],
             D3, L1, D1, 5)
    outlined(c, [(0, 24), (8, 34), (22, 78), (34, 110), (34, 280), (26, 318), (0, 318)], D4, L2, D2, 4)
    middle(c, [(0, 40), (5, 48), (8, 70), (0, 76)], HOT)
    for y in range(112, 270, 26):
        both_rect(c, 26, y, 24, 18, BLACK)
        both_rect(c, 28, y + 2, 20, 14, D2)
        both_rect(c, 28, y + 2, 20, 3, R2)
    for y in (126, 160, 194, 228):
        middle(c, [(0, y), (18, y + 4), (18, y + 20), (0, y + 24)], D2)
        middle(c, [(0, y + 8), (10, y + 10), (10, y + 14), (0, y + 16)], WARM)
    both(c, [(44, 92), (54, 92), (34, 118), (28, 118)], R2)
    return c


def cruiser_engine():
    c = Canvas(112, 62)
    plate(c, [(8, 4), (104, 4), (110, 22), (100, 46), (12, 46), (2, 22)], L1, L3, D3, 4)
    for x in (16, 44, 72):
        c.rect(x, 12, 24, 36, BLACK)
        c.rect(x + 3, 15, 18, 30, D2)
        c.rect(x + 2, 44, 20, 12, BLACK)
        c.rect(x + 4, 46, 16, 9, HOT)
        c.rect(x + 8, 48, 8, 5, PALE)
    return c


def aegis():
    c = Canvas(170, 170)
    m = 85
    c.ngon(m, m, 84, 12, BLACK)
    c.ngon(m, m, 80, 12, D3)
    c.ngon(m, m, 66, 12, BLACK)
    c.ngon(m, m, 63, 12, D4)
    for i in range(6):
        angle = i * math.tau / 6 + math.tau / 12
        out = (m + math.cos(angle) * 72, m + math.sin(angle) * 72)
        c.line((m, m), out, 18, BLACK)
        c.line((m, m), out, 12, L1)
        c.circle(*out, 10, BLACK)
        c.circle(*out, 7, B2)
        c.circle(*out, 3, B3)
    for radius, color in ((34, BLACK), (30, B1), (22, B2), (12, B3)):
        c.circle(m, m, radius, color)
    return c


def monitor():
    c = Canvas(100, 200)
    outlined(c, [(0, 60), (20, 64), (40, 92), (44, 120), (40, 170), (26, 190), (0, 190)], D3, L1, D1, 4)
    # One long gun over the whole ship
    c.rect(39, 4, 22, 128, BLACK)
    c.rect(42, 7, 16, 122, L1)
    c.rect(44, 7, 4, 122, L3)
    c.rect(37, 4, 26, 14, BLACK)
    c.rect(40, 7, 20, 8, R2)
    for y in (40, 66, 92):
        c.rect(37, y, 26, 8, D2)
    c.circle(50, 134, 24, BLACK)
    c.circle(50, 134, 20, L1)
    c.circle(50, 134, 10, R2)
    c.circle(50, 134, 5, WARM)
    both_rect(c, 12, 108, 8, 44, R1)
    both_rect(c, 28, 189, 12, 8, HOT)
    return c


# =========================
# ELITES
# =========================


def harvester():
    c = Canvas(250, 300)
    outlined(c, [(0, 70), (34, 60), (78, 70), (104, 110), (112, 170), (100, 230), (70, 270), (60, 290), (0, 290)], D3, L1, D1, 6)
    # Two jaws in front
    both(c, [(60, 96), (16, 60), (8, 22), (34, 4), (48, 12), (40, 34), (52, 60), (84, 84)], BLACK)
    both(c, [(60, 90), (22, 58), (14, 26), (34, 10), (42, 16), (34, 36), (48, 62), (78, 82)], D4)
    both(c, [(34, 12), (42, 17), (35, 36), (30, 30)], L2)
    for x, y in ((24, 40), (30, 56), (44, 70)):
        both(c, [(x, y), (x + 16, y + 2), (x + 4, y + 12)], L3)
    c.circle(125, 104, 40, BLACK)
    c.circle(125, 104, 34, T1)
    c.circle(125, 104, 22, T2)
    c.circle(125, 104, 10, T3)
    for y in (150, 184, 218):
        middle(c, [(0, y), (60, y + 6), (60, y + 24), (0, y + 28)], D2)
        middle(c, [(0, y + 8), (44, y + 11), (44, y + 18), (0, y + 20)], OLIVE)
    both_rect(c, 22, 140, 16, 80, R1)
    for x in (72, 96):
        both_rect(c, x, 288, 18, 10, HOT)
    return c


def silent_one():
    c = Canvas(120, 260)
    outlined(c, [(0, 4), (10, 30), (20, 80), (46, 150), (54, 190), (34, 214), (24, 246), (0, 250)], D1, D3, BLACK, 4)
    middle(c, [(0, 24), (5, 50), (10, 110), (10, 200), (0, 220)], D2)
    middle(c, [(0, 52), (5, 62), (5, 84), (0, 92)], M2)
    both(c, [(24, 140), (28, 140), (16, 186), (12, 186)], M1)
    for y in (120, 144, 168):
        middle(c, [(0, y), (6, y + 2), (6, y + 10), (0, y + 12)], M1)
    both_rect(c, 38, 246, 12, 6, M3)
    return c


def mirror():
    c = Canvas(190, 190)
    m = 95
    c.ngon(m, m, 92, 6, BLACK, math.pi / 2)
    c.ngon(m, m, 86, 6, D3, math.pi / 2)
    c.ngon(m, m, 68, 6, L1, math.pi / 2)
    c.ngon(m, m, 60, 6, D2, math.pi / 2)
    for i in range(6):
        angle = i * math.tau / 6 + math.pi / 2
        x, y = m + math.cos(angle) * 74, m + math.sin(angle) * 74
        c.circle(x, y, 9, BLACK)
        c.circle(x, y, 6, B3)
    for radius, color in ((36, BLACK), (31, B2), (22, B3), (12, T3)):
        c.circle(m, m, radius, color)
    return c


def commander():
    c = Canvas(170, 250)
    outlined(c, [(0, 8), (18, 20), (30, 60), (70, 96), (76, 130), (64, 176), (36, 200), (28, 236), (0, 236)], D4, L2, D1, 5)
    outlined(c, [(0, 30), (12, 40), (20, 80), (28, 120), (28, 190), (0, 200)], L1, L3, D2, 3)
    middle(c, [(0, 40), (7, 50), (9, 72), (0, 80)], WARM)
    for y in (100, 128, 156):
        middle(c, [(0, y), (18, y + 3), (18, y + 14), (0, y + 17)], R2)
    both(c, [(22, 112), (40, 104), (40, 150), (26, 150)], R1)
    for x in (30, 44):
        both_rect(c, x, 60, 4, 60, L2)
        both_circle(c, x + 2, 58, 5, GOLD)
    both_rect(c, 62, 234, 14, 9, HOT)
    return c


def antenna():
    c = Canvas(96, 96)
    c.ngon(48, 48, 45, 6, BLACK)
    c.ngon(48, 48, 41, 6, D3)
    for i in range(3):
        angle = i * math.tau / 3 - math.pi / 2
        c.line((48, 48), (48 + math.cos(angle) * 38, 48 + math.sin(angle) * 38), 12, BLACK)
        c.line((48, 48), (48 + math.cos(angle) * 37, 48 + math.sin(angle) * 37), 6, L2)
    c.circle(48, 48, 22, BLACK)
    c.circle(48, 48, 18, L1)
    c.circle(48, 48, 12, D1)
    c.circle(48, 48, 7, GOLD)
    return c


def binary():
    c = Canvas(130, 190)
    outlined(c, [(0, 10), (16, 16), (26, 50), (52, 84), (58, 130), (40, 160), (26, 178), (0, 178)], D3, L1, D1, 5)
    middle(c, [(0, 20), (8, 28), (12, 54), (0, 62)], HOT)
    c.circle(65, 108, 30, BLACK)
    c.circle(65, 108, 25, R2)
    c.circle(65, 108, 17, HOT)
    c.circle(65, 108, 8, PALE)
    both_rect(c, 12, 100, 10, 40, R1)
    both_rect(c, 46, 177, 14, 8, HOT)
    return c


def nemesis():
    c = Canvas(140, 210)
    outlined(c, [(0, 4), (8, 30), (16, 70), (60, 130), (64, 160), (30, 160), (20, 194), (0, 198)], D2, L1, BLACK, 5)
    middle(c, [(0, 24), (5, 40), (8, 80), (0, 92)], M2)
    both(c, [(50, 84), (54, 84), (20, 142), (12, 146)], M2)
    c.circle(70, 120, 16, BLACK)
    c.circle(70, 120, 12, M1)
    c.circle(70, 120, 6, M3)
    both(c, [(6, 150), (20, 138), (40, 150), (30, 158)], R2)
    both_rect(c, 46, 194, 14, 8, M2)
    return c


# =========================
# REAVERS, SHIPS MADE OUT OF WRECKS
# =========================

# Rust, old paint that looks like bone, and bare steel
REAVER_FIRST = len(make_boss.COLORS)
make_boss.COLORS.extend([
    (52, 27, 22), (84, 42, 28), (122, 62, 36), (160, 92, 54),
    (128, 114, 94), (198, 184, 152),
    (84, 82, 86), (136, 134, 138), (190, 188, 190), (255, 250, 232),
])
U1, U2, U3, U4, P1, P2, K1, K2, K3, WHITE = range(REAVER_FIRST, len(make_boss.COLORS))


def on_hull(c, draw):
    """Only paints where there is already a hull, and never over its outlines."""
    paint = Canvas(c.w, c.h)
    draw(paint)
    for target, source in zip(c.rows, paint.rows):
        for x, color in enumerate(source):
            if color and target[x] not in (0, BLACK):
                target[x] = color


def weld(c, a, b, color=P1):
    """A row of short stitches, where two pieces were put together."""
    length = math.hypot(b[0] - a[0], b[1] - a[1])
    dx, dy = (b[0] - a[0]) / length, (b[1] - a[1]) / length
    for i in range(0, int(length), 5):
        x, y = a[0] + dx * i, a[1] + dy * i
        c.line((x - dy * 2, y + dx * 2), (x + dy * 2, y - dx * 2), 2, color)


def rivets(c, points, color=L2):
    for x, y in points:
        c.rect(x, y, 2, 2, color)


def grate(c, x, y, w, h, color=D1, step=6):
    c.rect(x, y, w, h, BLACK)
    for row in range(y + 2, y + h - 2, step):
        c.rect(x + 2, row, w - 4, step - 3, color)


def socket(c, x, y, size):
    """An empty turret slot. The round base of a weapon covers the middle of it."""
    radius = {"small": 11, "medium": 14, "large": 18}[size]
    c.circle(x, y, radius, BLACK)
    c.circle(x, y, radius - 1.5, K1)
    c.circle(x, y - 1, radius - 2.5, GRAY)
    c.circle(x, y, radius - 4, BLACK)
    c.circle(x, y, radius - 6, D2)
    for i in range(4):
        angle = math.pi / 4 + i * math.pi / 2
        c.rect(round(x + math.cos(angle) * (radius - 2.4) - 1), round(y + math.sin(angle) * (radius - 2.4) - 1), 2, 2, K3)


def engine(c, x, y, w, h=12):
    c.rect(x - w / 2, y, w, h, BLACK)
    c.rect(x - w / 2 + 2, y, w - 4, h - 4, L1)
    c.rect(x - w / 2 + 2, y, w - 4, 2, L2)
    c.rect(x - w / 2 + 2, y + h - 5, w - 4, 4, HOT)
    c.rect(x - w / 2 + 5, y + h - 4, w - 10, 2, PALE)


def dart(lit=False):
    """Little more than a warhead on an engine that is too big for it."""
    c = Canvas(48, 60)
    # Wings, which fold back when the afterburner is on
    if lit:
        both(c, [(18, 24), (8, 46), (8, 56), (13, 54), (19, 44)], BLACK)
        both(c, [(17, 30), (10, 47), (10, 53), (13, 51), (18, 42)], U3)
        both(c, [(17, 30), (10, 47), (12, 47), (18, 34)], U4)
    else:
        both(c, [(18, 24), (2, 38), (1, 50), (6, 50), (19, 42)], BLACK)
        both(c, [(17, 28), (4, 39), (3, 48), (6, 47), (18, 40)], U3)
        both(c, [(17, 28), (4, 39), (5, 41), (18, 32)], U4)
        both(c, [(8, 41), (12, 38), (12, 42), (7, 46)], P1)
    outlined(c, [(0, 1), (4, 8), (7, 18), (8, 34), (10, 44), (8, 54), (0, 54)], D4, None, None, 2)
    middle(c, [(0, 22), (3, 23), (4, 44), (0, 44)], D2)
    # The warhead
    middle(c, [(0, 4), (3, 9), (5, 18), (0, 20)], HOT if lit else R2)
    middle(c, [(0, 6), (1, 9), (2, 16), (0, 17)], PALE if lit else R3)
    c.rect(18, 20, 12, 2, BLACK)
    c.rect(19, 22, 10, 2, P2)
    # Vents of the engine
    for y in (29, 34, 39):
        both_rect(c, 18, y, 4, 3, BLACK)
        both_rect(c, 19, y, 3, 2, WARM if lit else R1)
    c.circle(24, 33, 3, BLACK)
    c.circle(24, 33, 2, WHITE if lit else HOT)
    c.rect(16, 50, 16, 8, BLACK)
    c.rect(17, 50, 14, 2, L2)
    c.rect(18, 53, 12, 4, WARM if lit else HOT)
    c.rect(21, 54, 6, 3, WHITE if lit else WARM)
    return c


def flame(frame):
    """The afterburner. Four pictures, drawn below a drone while it dives."""
    c = Canvas(24, 64)
    length = (54, 62, 50, 58)[frame]
    sway = (0, 1, 0, -1)[frame]
    for width, part, color in ((10, 1.0, R3), (8, 0.84, HOT), (6, 0.64, WARM), (4, 0.42, PALE), (2, 0.28, WHITE)):
        end = length * part
        c.poly([(12 - width * 0.6, 0), (12 + width * 0.6, 0), (12 + width, end * 0.22), (12 + width * 0.6, end * 0.6),
                (12 + sway, end), (12 - width * 0.6, end * 0.6), (12 - width, end * 0.22)], color)
    # Bright rings in the flame
    for i in range(3):
        y = 12 + i * 10 + frame
        if y < length * 0.7:
            c.poly([(12, y - 3), (15 - i, y), (12, y + 3), (9 + i, y)], WHITE)
    return c


def afterburner_flame():
    """Four pictures next to each other, drawn behind a Dart while it dives."""
    c = Canvas(96, 64)
    for i in range(4):
        c.paste(flame(i), i * 24, 0)
    return c


def cutter():
    """Holds a saw against a hull. The blade is a picture of its own, so it can turn."""
    c = Canvas(56, 64)
    # Arms that hold the blade at (28, 18)
    both(c, [(20, 46), (5, 36), (6, 14), (13, 14), (13, 32), (24, 38)], BLACK)
    both(c, [(20, 43), (7, 35), (8, 16), (11, 16), (11, 33), (22, 39)], U3)
    both(c, [(8, 16), (10, 16), (9, 34), (7, 34)], U4)
    outlined(c, [(0, 34), (9, 36), (14, 44), (11, 56), (0, 58)], D4, None, D2, 2)
    on_hull(c, lambda p: p.poly([(28, 34), (44, 34), (44, 60), (32, 60)], U2))
    weld(c, (30, 37), (33, 55), P2)
    c.circle(23, 46, 4, BLACK)
    c.circle(23, 46, 2.6, HOT)
    c.circle(23, 46, 1.2, PALE)
    both_rect(c, 17, 56, 8, 6, BLACK)
    both_rect(c, 18, 58, 6, 3, HOT)
    return c


def cutter_blade():
    c = Canvas(40, 40)
    for i in range(12):
        angle = i * math.tau / 12
        points = [(20 + math.cos(angle + turn) * r, 20 + math.sin(angle + turn) * r)
                  for turn, r in ((-0.05, 13), (0.22, 19.5), (0.5, 13))]
        c.poly(points, BLACK)
        points = [(20 + math.cos(angle + turn) * r, 20 + math.sin(angle + turn) * r)
                  for turn, r in ((0.02, 12), (0.22, 18), (0.42, 12))]
        c.poly(points, K3)
    c.circle(20, 20, 14, BLACK)
    c.circle(20, 20, 12.5, K2)
    c.circle(20, 20, 9.5, K1)
    for i in range(3):
        angle = i * math.tau / 3
        c.circle(20 + math.cos(angle) * 7, 20 + math.sin(angle) * 7, 2.2, BLACK)
    c.circle(20, 20, 4, BLACK)
    c.circle(20, 20, 2.6, R3)
    return c


# Where the turret slots are: middle of the slot in the picture, and its size. The
# mounts in enemies/corsair.tscn and enemies/reaver.tscn are at the same places.
CORSAIR_SLOTS = [(59, 98, "medium"), (119, 128, "medium"), (59, 44, "small"), (59, 168, "small")]
REAVER_SLOTS = [(130, 236, "large"), (54, 182, "medium"), (214, 178, "medium"),
                (54, 134, "small"), (212, 124, "small"), (52, 272, "small"), (214, 294, "small")]


def corsair():
    """Half a hull of its own, with a piece of a wreck welded to its side."""
    c = Canvas(150, 236)
    # Beams to the piece at the side
    for y in (104, 136, 164):
        c.rect(76, y, 40, 9, BLACK)
        c.rect(76, y + 2, 40, 5, L1)
        c.rect(76, y + 2, 40, 2, L2)
    hull = [(59, 4), (72, 16), (84, 54), (92, 92), (92, 168), (82, 200), (78, 220), (36, 220), (30, 200),
            (20, 178), (14, 140), (20, 92), (34, 54), (46, 16)]
    plate(c, hull, D3, L1, D1, 4)
    on_hull(c, lambda p: p.poly([(14, 112), (44, 104), (44, 196), (14, 190)], U2))
    on_hull(c, lambda p: p.poly([(14, 112), (44, 104), (44, 108), (14, 116)], U3))
    on_hull(c, lambda p: p.poly([(72, 58), (96, 66), (96, 104), (72, 96)], S3))
    on_hull(c, lambda p: p.poly([(72, 58), (96, 66), (96, 69), (72, 61)], K1))
    weld(c, (38, 112), (38, 188), P1)
    weld(c, (79, 66), (80, 98), P1)
    plate(c, [(59, 18), (66, 28), (74, 74), (76, 120), (76, 186), (70, 206), (48, 206), (42, 186), (42, 120), (44, 74), (52, 28)],
          D4, L2, D2, 3)
    # Painted teeth, and an eye on each side
    on_hull(c, lambda p: [p.poly([(x, 66), (x + 6, 66), (x + 3, 74)], P2) for x in range(44, 74, 6)])
    c.rect(45, 64, 28, 2, BLACK)
    c.poly([(59, 14), (63, 24), (59, 30), (55, 24)], HOT)
    c.rect(58, 19, 2, 7, PALE)
    grate(c, 48, 122, 22, 24, R1, 6)
    for y in (126, 138):
        c.rect(52, y, 14, 2, HOT)
    # How many ships it has taken
    for i in range(4):
        c.rect(22 + i * 4, 140, 2, 10, P2)
    c.line((20, 149), (37, 141), 2, P2)
    rivets(c, [(24, 122), (38, 118), (24, 166), (38, 170), (85, 110), (85, 130), (85, 150)])
    # The piece at the side was once the front of a player's ship
    plate(c, [(112, 70), (124, 68), (136, 90), (142, 120), (142, 176), (132, 196), (108, 196), (102, 176), (102, 110)],
          S3, K1, S1, 4)
    c.poly([(117, 78), (124, 78), (129, 92), (126, 100), (114, 100), (112, 92)], BLACK)
    c.poly([(118, 80), (123, 80), (127, 92), (125, 98), (115, 98), (114, 92)], C1)
    c.line((116, 90), (126, 84), 2, S0)
    c.line((120, 84), (123, 97), 2, S0)
    on_hull(c, lambda p: p.poly([(100, 150), (144, 160), (144, 176), (100, 166)], R1))
    weld(c, (106, 182), (136, 182), P1)
    engine(c, 46, 218, 20)
    engine(c, 70, 218, 20)
    engine(c, 120, 194, 24, 14)
    for x, y, size in CORSAIR_SLOTS:
        socket(c, x, y, size)
    return c


def reaver():
    """As big as the ships of the players, and full of their weapons."""
    c = Canvas(264, 392)
    # A deck and beams that hold the three parts together
    for y in (136, 322):
        c.rect(70, y, 124, 12, BLACK)
        c.rect(70, y + 3, 124, 6, L1)
        c.rect(70, y + 3, 124, 2, L2)
    for a, b in (((82, 112), (104, 150)), ((178, 112), (158, 150))):
        c.line(a, b, 9, BLACK)
        c.line(a, b, 5, U3)
    plate(c, [(70, 160), (194, 160), (194, 312), (70, 312)], D2, L1, D1, 4)
    for y in range(172, 306, 14):
        c.rect(84, y, 94, 5, BLACK)
        c.rect(84, y, 94, 2, U2)

    # Left: the side of a player's ship, still black. Its front was torn off, and
    # the beams inside of it stick out.
    for x, top in ((34, 92), (48, 74), (62, 84), (75, 70)):
        c.rect(x - 4, top, 8, 60, BLACK)
        c.rect(x - 2, top + 2, 4, 58, K1)
        c.rect(x - 2, top + 2, 2, 58, K2)
    c.rect(32, 100, 46, 7, BLACK)
    c.rect(32, 102, 46, 3, K1)
    left = [(20, 124), (29, 110), (36, 120), (44, 104), (53, 114), (61, 98), (70, 110), (78, 96), (88, 112), (90, 322),
            (78, 350), (40, 350), (20, 326), (10, 284), (10, 160)]
    plate(c, left, S3, None, S1, 5)
    on_hull(c, lambda p: p.poly([(10, 196), (90, 206), (90, 258), (10, 244)], S2))
    on_hull(c, lambda p: p.poly([(10, 196), (90, 206), (90, 208), (10, 198)], S4))
    on_hull(c, lambda p: p.poly([(4, 302), (94, 288), (94, 354), (4, 354)], U2))
    on_hull(c, lambda p: p.poly([(4, 302), (94, 288), (94, 292), (4, 306)], U4))
    weld(c, (22, 300), (84, 290), P2)
    # Its old cyan line, scratched, and a hatch that is crossed out
    on_hull(c, lambda p: [p.rect(17, y, 4, h, C1) for y, h in ((150, 26), (182, 10), (214, 22), (258, 14))])
    on_hull(c, lambda p: [p.rect(17, y, 1, h, C2) for y, h in ((150, 26), (214, 22))])
    grate(c, 34, 214, 36, 30, S0, 6)
    c.line((36, 216), (68, 242), 3, R2)
    c.line((68, 216), (36, 242), 3, R2)

    # Right: rusty plates over the front of an old freighter
    right = [(180, 92), (226, 92), (244, 104), (254, 150), (254, 300), (240, 338), (216, 358), (184, 350), (174, 326), (174, 100)]
    plate(c, right, U2, U4, U1, 5)
    plate(c, [(181, 146), (246, 154), (248, 172), (248, 206), (181, 198)], U3, U4, U2, 3)
    plate(c, [(181, 208), (248, 216), (248, 262), (181, 256)], D4, L2, D2, 3)
    plate(c, [(181, 266), (248, 272), (246, 298), (234, 330), (181, 322)], U3, U4, U1, 3)
    on_hull(c, lambda p: [p.poly([(x, 92), (x + 8, 92), (x + 1, 104), (x - 7, 104)], P1) for x in range(184, 250, 16)])
    for i in range(5):
        c.poly([(192 + i * 10, 240), (197 + i * 10, 240), (192 + i * 10, 252), (187 + i * 10, 252)], P1)
    rivets(c, [(187, 154), (240, 160), (187, 190), (240, 198), (187, 216), (240, 222), (187, 274), (240, 280), (187, 314), (230, 320)])
    for y in (222, 230):
        for x in (194, 210):
            c.rect(x, y, 10, 4, BLACK)
            c.rect(x + 1, y + 1, 8, 2, HOT)

    # The middle, with a ram in front
    spine = [(130, 8), (142, 24), (156, 70), (164, 120), (164, 334), (154, 368), (106, 368), (96, 334), (96, 120), (104, 70), (118, 24)]
    plate(c, spine, D3, L1, D1, 5)
    plate(c, [(130, 96), (148, 104), (154, 130), (154, 316), (146, 350), (114, 350), (106, 316), (106, 130), (112, 104)], D4, L2, D2, 4)
    on_hull(c, lambda p: p.poly([(130, 0), (146, 24), (149, 44), (111, 44), (114, 24)], K1))
    on_hull(c, lambda p: p.poly([(130, 0), (130, 44), (111, 44), (114, 24)], K2))
    c.rect(110, 44, 40, 3, BLACK)
    # A mouth full of teeth, below two eyes
    c.poly([(104, 74), (156, 74), (160, 94), (130, 102), (100, 94)], BLACK)
    for i in range(6):
        x = 106 + i * 8
        c.poly([(x, 75), (x + 7, 75), (x + 3.5, 85)], P2)
    for i in range(5):
        x = 110 + i * 8
        c.poly([(x + 3.5, 86), (x + 7, 95), (x, 95)], P2)
    for points in ([(112, 54), (125, 62), (123, 68), (111, 64)], [(148, 54), (135, 62), (137, 68), (149, 64)]):
        c.poly(points, BLACK)
    c.poly([(114, 58), (122, 63), (121, 66), (113, 63)], HOT)
    c.poly([(146, 58), (138, 63), (139, 66), (147, 63)], HOT)
    c.rect(116, 61, 3, 2, PALE)
    c.rect(141, 61, 3, 2, PALE)
    # The bridge and what is behind it
    plate(c, [(118, 120), (142, 120), (148, 132), (142, 150), (118, 150), (112, 132)], L1, L3, D2, 3)
    c.rect(118, 130, 24, 8, BLACK)
    for x in (119, 125, 131, 137):
        c.rect(x, 132, 4, 4, WARM)
    grate(c, 114, 162, 32, 36, R1, 7)
    for y in (168, 182):
        c.rect(120, y, 20, 3, HOT)
    on_hull(c, lambda p: p.poly([(106, 276), (154, 264), (154, 300), (106, 312)], U2))
    on_hull(c, lambda p: p.poly([(106, 276), (154, 264), (154, 267), (106, 279)], U4))
    weld(c, (110, 276), (150, 266), P2)
    weld(c, (110, 310), (150, 300), P2)
    for i in range(4):
        c.rect(116 + i * 5, 322, 2, 13, P2)
    c.line((113, 333), (134, 324), 2, P2)
    c.rect(140, 322, 2, 13, P2)

    # Engines that were never meant for each other
    engine(c, 46, 342, 18, 14)
    engine(c, 68, 342, 18, 14)
    engine(c, 118, 366, 22, 16)
    engine(c, 143, 366, 22, 16)
    engine(c, 211, 352, 38, 20)
    for x, y, size in REAVER_SLOTS:
        socket(c, x, y, size)
    return c


# =========================
# THINGS IN THE ARENA, AND WHAT TWISTS BRING
# =========================


def patrol_ship():
    c = Canvas(110, 190)
    outlined(c, [(0, 4), (12, 14), (22, 50), (38, 78), (44, 110), (44, 144), (30, 166), (26, 182), (0, 182)], S3, S4, S1, 4)
    outlined(c, [(0, 18), (8, 26), (16, 60), (22, 92), (22, 160), (0, 166)], S4, None, S2, 3)
    middle(c, [(0, 26), (5, 32), (9, 52), (0, 60)], T2)
    both_rect(c, 14, 92, 8, 48, G1)
    both_rect(c, 16, 94, 4, 44, G2)
    for y in (84, 108, 132):
        middle(c, [(0, y), (14, y + 3), (14, y + 12), (0, y + 15)], S1)
    both_rect(c, 33, 181, 14, 7, T3)
    return c


def overloaded_reactor():
    c = Canvas(112, 112)
    c.ngon(56, 56, 54, 8, BLACK, math.pi / 8)
    c.ngon(56, 56, 50, 8, D3, math.pi / 8)
    for i in range(4):
        angle = i * math.tau / 4 + math.pi / 4
        c.line((56, 56), (56 + math.cos(angle) * 46, 56 + math.sin(angle) * 46), 14, BLACK)
        c.line((56, 56), (56 + math.cos(angle) * 44, 56 + math.sin(angle) * 44), 8, L1)
    for radius, color in ((30, BLACK), (26, R2), (20, HOT), (13, WARM), (6, PALE)):
        c.circle(56, 56, radius, color)
    for i in range(8):
        angle = i * math.tau / 8 + math.pi / 8
        c.circle(56 + math.cos(angle) * 43, 56 + math.sin(angle) * 43, 4, GOLD)
    return c


def jump_gate():
    c = Canvas(184, 184)
    m = 92
    c.ngon(m, m, 90, 12, BLACK)
    c.ngon(m, m, 86, 12, D3)
    c.ngon(m, m, 78, 12, L1)
    c.ngon(m, m, 70, 12, D2)
    c.ngon(m, m, 64, 12, BLACK)
    c.circle(m, m, 60, 0)
    for i in range(6):
        angle = i * math.tau / 6
        x, y = m + math.cos(angle) * 75, m + math.sin(angle) * 75
        c.ngon(x, y, 17, 6, BLACK, angle)
        c.ngon(x, y, 14, 6, D4, angle)
        c.circle(x, y, 8, B2)
        c.circle(x, y, 4, B3)
    return c


def fuel_tank():
    c = Canvas(64, 92)
    c.poly(block(6, 4, 52, 84, 14), BLACK)
    c.poly(block(9, 7, 46, 78, 12), D4)
    c.rect(13, 14, 8, 64, L2)
    for y in (22, 46, 70):
        c.rect(9, y, 46, 5, D2)
    c.poly([(32, 30), (42, 44), (32, 58), (22, 44)], BLACK)
    c.poly([(32, 34), (39, 44), (32, 54), (25, 44)], HOT)
    c.poly([(32, 39), (36, 44), (32, 49), (28, 44)], PALE)
    c.rect(26, 0, 12, 8, BLACK)
    c.rect(28, 2, 8, 6, L1)
    return c


def old_turret():
    c = Canvas(64, 64)
    for i in range(4):
        angle = i * math.tau / 4 + math.pi / 4
        c.line((32, 32), (32 + math.cos(angle) * 28, 32 + math.sin(angle) * 28), 12, BLACK)
        c.line((32, 32), (32 + math.cos(angle) * 27, 32 + math.sin(angle) * 27), 7, GRAY)
    c.circle(32, 32, 18, BLACK)
    c.circle(32, 32, 15, D4)
    c.circle(32, 32, 8, D2)
    c.rect(28, 2, 8, 26, BLACK)
    c.rect(30, 4, 4, 22, GRAY)
    return c


def repair_buoy():
    c = Canvas(56, 56)
    c.ngon(28, 28, 26, 8, BLACK, math.pi / 8)
    c.ngon(28, 28, 22, 8, S4, math.pi / 8)
    c.ngon(28, 28, 15, 8, G1, math.pi / 8)
    c.rect(24, 16, 8, 24, G3)
    c.rect(16, 24, 24, 8, G3)
    return c


def broken_satellite():
    c = Canvas(150, 80)
    for x in (2, 98):
        c.rect(x, 22, 50, 36, BLACK)
        for i in range(3):
            c.rect(x + 3 + i * 16, 25, 13, 30, B1)
            c.rect(x + 3 + i * 16, 25, 13, 4, B2)
    # One of its panels is torn
    c.poly([(128, 22), (150, 22), (150, 58), (136, 48)], 0)
    c.rect(50, 36, 50, 8, L1)
    c.poly(block(54, 12, 42, 56, 8), BLACK)
    c.poly(block(57, 15, 36, 50, 6), L1)
    c.rect(62, 20, 26, 14, D2)
    c.circle(75, 50, 8, BLACK)
    c.circle(75, 50, 5, WARM)
    return c


def supply_wreck():
    c = Canvas(130, 220)
    plate(c, [(40, 8), (88, 4), (104, 40), (96, 92), (112, 120), (92, 150), (100, 196), (70, 214), (34, 204),
              (40, 168), (18, 140), (30, 96), (22, 48)], D3, L1, D1, 4)
    c.poly([(48, 40), (84, 36), (80, 84), (52, 90)], D1)
    c.poly([(44, 120), (86, 116), (84, 176), (50, 182)], BLACK)
    c.poly(block(52, 128, 30, 44, 4), GOLD)
    c.rect(52, 146, 30, 6, L1)
    c.rect(64, 128, 6, 44, L1)
    for x, y in ((30, 70), (98, 62), (60, 200)):
        c.line((x, y), (x + 10, y + 12), 4, L2)
    return c


def siege_platform():
    c = Canvas(260, 260)
    m = 130
    c.ngon(m, m, 128, 8, BLACK, math.pi / 8)
    c.ngon(m, m, 123, 8, D3, math.pi / 8)
    c.ngon(m, m, 104, 8, BLACK, math.pi / 8)
    c.ngon(m, m, 100, 8, D4, math.pi / 8)
    for i in range(8):
        angle = i * math.tau / 8
        x, y = m + math.cos(angle) * 106, m + math.sin(angle) * 106
        c.ngon(x, y, 16, 6, BLACK, angle)
        c.ngon(x, y, 12, 6, L1, angle)
        c.circle(x, y, 5, R3)
    for radius, color in ((66, BLACK), (61, L1), (48, D2), (40, BLACK)):
        c.circle(m, m, radius, color)
    for i in range(4):
        angle = i * math.tau / 4 + math.pi / 4
        c.line((m + math.cos(angle) * 60, m + math.sin(angle) * 60),
               (m + math.cos(angle) * 96, m + math.sin(angle) * 96), 12, R1)
    return c


def siege_mortar():
    c = Canvas(90, 150)
    c.rect(26, 4, 38, 88, BLACK)
    c.rect(30, 8, 30, 82, L1)
    c.rect(33, 8, 8, 82, L3)
    c.rect(22, 4, 46, 16, BLACK)
    c.rect(26, 8, 38, 9, R2)
    c.circle(45, 105, 40, BLACK)
    c.circle(45, 105, 35, L1)
    c.circle(45, 105, 24, D3)
    c.circle(45, 105, 12, HOT)
    c.circle(45, 105, 6, PALE)
    return c


def flak_turret():
    c = Canvas(96, 96)
    c.ngon(48, 48, 46, 8, BLACK, math.pi / 8)
    c.ngon(48, 48, 42, 8, D3, math.pi / 8)
    c.circle(48, 48, 30, BLACK)
    c.circle(48, 48, 26, L1)
    c.circle(48, 48, 14, D2)
    for i in range(4):
        angle = i * math.tau / 4 + math.pi / 4
        c.circle(48 + math.cos(angle) * 35, 48 + math.sin(angle) * 35, 5, R3)
    return c


def stranded_ship():
    c = Canvas(120, 250)
    outlined(c, [(0, 6), (20, 10), (30, 40), (46, 60), (50, 90), (50, 190), (36, 214), (30, 240), (0, 240)], S3, S4, S1, 4)
    middle(c, [(0, 14), (12, 18), (18, 38), (0, 44)], T1)
    for y in (64, 102, 140):
        both_rect(c, 16, y, 30, 30, S1)
        both_rect(c, 19, y + 3, 24, 24, OLIVE)
    c.poly([(78, 176), (108, 164), (104, 200), (84, 208)], BLACK)
    c.line((84, 178), (100, 196), 4, HOT)
    both_rect(c, 36, 238, 14, 8, GRAY)
    return c


def black_box():
    c = Canvas(44, 44)
    c.poly(block(2, 4, 40, 36, 6), BLACK)
    c.poly(block(5, 7, 34, 30, 5), GOLD)
    c.rect(5, 18, 34, 7, BLACK)
    c.circle(22, 21, 8, BLACK)
    c.circle(22, 21, 5, HOT)
    c.circle(22, 21, 2, PALE)
    return c


# =========================
# CRAFT OF THE PLAYERS
# =========================


def small_fighter(body, glass, flame):
    """12 x 18, with room for the outline around it."""
    c = Canvas(18, 24)
    middle(c, [(0, 3), (2, 7), (3, 12), (6, 17), (6, 19), (2, 18), (0, 20)], BLACK)
    middle(c, [(0, 5), (1, 8), (2, 13), (5, 17), (5, 18), (1, 17), (0, 18)], body)
    middle(c, [(0, 8), (1, 9), (1, 12), (0, 12)], glass)
    both_rect(c, 6, 18, 2, 2, flame)
    return c


def small_bomber(body, glass, flame):
    """14 x 20 and wider in front, so that nobody takes it for a fighter."""
    c = Canvas(22, 26)
    middle(c, [(0, 4), (3, 6), (3, 9), (8, 11), (8, 15), (3, 16), (3, 21), (0, 22)], BLACK)
    middle(c, [(0, 5), (2, 7), (2, 10), (7, 12), (7, 14), (2, 15), (2, 20), (0, 20)], body)
    middle(c, [(0, 7), (1, 8), (1, 11), (0, 11)], glass)
    # One tiny missile below each wing
    both_rect(c, 5, 9, 2, 6, L3)
    both_rect(c, 8, 20, 2, 2, flame)
    return c


def own_fighter():
    return small_fighter(S4, T3, G3)


def own_bomber():
    return small_bomber(SMOKE1, T3, G3)


def enemy_fighter():
    return small_fighter(R2, PALE, HOT)


def enemy_bomber():
    return small_bomber(R1, PALE, HOT)


def sentry():
    c = Canvas(58, 58)
    for i in range(3):
        angle = i * math.tau / 3 + math.pi / 2
        c.line((29, 29), (29 + math.cos(angle) * 24, 29 + math.sin(angle) * 24), 12, BLACK)
        c.line((29, 29), (29 + math.cos(angle) * 23, 29 + math.sin(angle) * 23), 7, S4)
    c.circle(29, 29, 17, BLACK)
    c.circle(29, 29, 14, S3)
    c.circle(29, 29, 9, G1)
    return c


def own_mine():
    c = Canvas(38, 38)
    for i in range(8):
        angle = i * math.tau / 8
        c.line((19, 19), (19 + math.cos(angle) * 17, 19 + math.sin(angle) * 17), 5, BLACK)
        c.line((19, 19), (19 + math.cos(angle) * 16, 19 + math.sin(angle) * 16), 2, S4)
    c.circle(19, 19, 12, BLACK)
    c.circle(19, 19, 10, S3)
    c.circle(19, 19, 6, G2)
    c.circle(19, 19, 3, G4)
    return c


# =========================
# WEAPONS
# =========================

SIZES = {"small": (19, 38, 30.5, 8), "medium": (25, 50, 40.5, 10.5), "large": (33, 65, 52.5, 13.5)}


def weapon(size, accent, bright):
    """The round base that all of them have. Returns the picture and the middle
    of the base."""
    w, h, y, radius = SIZES[size]
    c = Canvas(w, h)
    c.circle(w / 2, y, radius, BLACK)
    c.circle(w / 2, y, radius - 1.5, GRAY)
    c.circle(w / 2, y, radius - 3.5, S1)
    c.circle(w / 2, y, radius * 0.36, accent)
    c.circle(w / 2, y, radius * 0.2, bright)
    return c, w / 2, y


def main_battery():
    c, m, y = weapon("large", R2, WARM)
    c.rect(2, 34, 29, 12, BLACK)
    c.rect(4, 36, 25, 8, GRAY)
    for x in (4, 14, 24):
        c.rect(x, 3, 6, 34, BLACK)
        c.rect(x + 1, 5, 4, 32, L2)
        c.rect(x + 1, 5, 1, 32, L3)
        c.rect(x, 2, 6, 5, D2)
        c.rect(x + 2, 3, 2, 2, HOT)
    return c


def storm_array():
    c, m, y = weapon("large", T2, T3)
    for x, top in ((4, 10), (14, 3), (24, 10)):
        c.rect(x + 1, top, 3, 36 - top + 4, BLACK)
        c.rect(x + 2, top, 1, 36 - top + 4, T2)
        c.circle(x + 2.5, top + 3, 3.4, BLACK)
        c.circle(x + 2.5, top + 3, 2.4, T3)
        for ring in range(top + 10, 36, 7):
            c.rect(x - 1, ring, 7, 3, GRAY)
    c.rect(3, 37, 27, 4, GRAY)
    return c


def parked(c, x, y, craft, size):
    """A small craft from above."""
    if craft == "fighter":
        c.poly([(x, y - 7 * size), (x + 6 * size, y + 6 * size), (x, y + 3 * size), (x - 6 * size, y + 6 * size)], T3)
    else:
        c.poly([(x, y - 6 * size), (x + 2 * size, y - 2 * size), (x + 7 * size, y), (x + 7 * size, y + 3 * size),
                (x + 2 * size, y + 3 * size), (x + 2 * size, y + 7 * size), (x - 2 * size, y + 7 * size), (x - 2 * size, y + 3 * size),
                (x - 7 * size, y + 3 * size), (x - 7 * size, y), (x - 2 * size, y - 2 * size)], WARM)


def hangar(craft, count):
    """An open hatch in the hull, without the round base of the guns, because it never
    turns. All of them have the same size, and its middle is the middle of the mount."""
    w, h, m = 34, 46, 17
    c = Canvas(w, h)
    c.poly([(4, 0), (30, 0), (34, 4), (34, 42), (30, 46), (4, 46), (0, 42), (0, 4)], BLACK)
    c.poly([(5, 1.5), (29, 1.5), (32.5, 5), (32.5, 41), (29, 44.5), (5, 44.5), (1.5, 41), (1.5, 5)], GRAY)
    c.rect(6, 5, 22, 36, BLACK)
    c.rect(7, 6, 20, 34, S0)
    # The two halves of the door, pushed to the sides
    for x in (2.5, 28.5):
        for y in (9, 17, 25, 33):
            c.rect(x, y, 3, 5, S4)
    # Lights along the way out
    for y in (8, 14, 20, 26, 32, 37):
        c.rect(8, y, 1, 2, G3)
        c.rect(25, y, 1, 2, G3)
    if count == 1:
        parked(c, m, 23, craft, 1.05)
    else:
        parked(c, m, 14, craft, 0.85)
        parked(c, m, 32, craft, 0.85)
        c.rect(10, 22.5, 14, 1, GRAY)
    return c


def fighter_hangar():
    return hangar("fighter", 1)


def bomber_hangar():
    return hangar("bomber", 1)


def fighter_deck():
    return hangar("fighter", 2)


def bomber_deck():
    return hangar("bomber", 2)


def salvo_cannon():
    c, m, y = weapon("medium", GOLD, PALE)
    c.rect(4, 14, 17, 20, BLACK)
    c.rect(6, 16, 13, 16, GRAY)
    for x in (4, 8, 12, 16):
        c.rect(x, 4, 4, 14, BLACK)
        c.rect(x + 1, 5, 2, 12, L2)
    for i in range(5):
        c.rect(7 + i * 2.4, 20, 1, 8, GOLD)
    return c


def mine_launcher():
    c, m, y = weapon("medium", G2, G4)
    plate(c, [(5, 10), (20, 10), (22, 30), (3, 30)], GRAY, None, None, 2)
    c.circle(m, 18, 6, BLACK)
    c.circle(m, 18, 4.5, G1)
    c.circle(m, 18, 2.4, G3)
    c.rect(7, 5, 11, 5, BLACK)
    c.rect(9, 6, 7, 3, S4)
    return c


def harpoon():
    c, m, y = weapon("medium", L3, PALE)
    c.rect(9, 14, 7, 20, BLACK)
    c.rect(11, 14, 3, 20, GRAY)
    both(c, [(3, 24), (9, 18), (9, 24), (5, 30)], BLACK)
    both(c, [(5, 24), (9, 20), (9, 23), (6, 27)], L2)
    middle(c, [(0, 1), (5, 11), (2, 10), (2, 16), (0, 16)], L3)
    return c


def burst_emitter():
    """A thin barrel with three coils, which fires little green bolts one after the other."""
    c, m, y = weapon("medium", G2, G4)
    both(c, [(5, 31), (9, 26), (9, 35), (6, 37)], BLACK)
    both(c, [(6, 31), (9, 28), (9, 33), (7, 35)], GRAY)
    c.rect(9, 2, 7, 31, BLACK)
    c.rect(10, 3, 5, 29, GRAY)
    c.rect(11, 3, 1, 29, K3)
    for top in (9, 15, 21):
        c.rect(7, top, 11, 4, BLACK)
        c.rect(8, top + 1, 9, 2, G2)
        c.rect(10, top + 1, 5, 1, G3)
    c.circle(12.5, 4, 3, G3)
    c.circle(12.5, 4, 1.5, G4)
    return c


def burst_ammo():
    c = Canvas(8, 8)
    c.circle(4, 4, 3.6, G3)
    c.circle(4, 4, 2, G4)
    return c


def plasma_spitter():
    c, m, y = weapon("small", G2, G4)
    c.rect(6, 12, 7, 14, BLACK)
    c.rect(7, 13, 5, 12, GRAY)
    c.rect(8, 15, 3, 8, G2)
    c.rect(5, 6, 9, 7, BLACK)
    c.rect(7, 7, 5, 4, G3)
    return c


def micro_missile_rack():
    c, m, y = weapon("small", R2, WARM)
    c.rect(2, 8, 15, 17, BLACK)
    c.rect(3, 9, 13, 15, GRAY)
    for x in (4, 8, 12):
        for top in (10, 17):
            c.rect(x, top, 3, 5, BLACK)
            c.rect(x + 1, top, 1, 3, R3)
    return c


def static_coil():
    c, m, y = weapon("small", T2, T3)
    c.rect(8, 10, 3, 16, BLACK)
    for top in (13, 17, 21):
        c.rect(5, top, 9, 2, T2)
    c.circle(m, 8, 4.5, BLACK)
    c.circle(m, 8, 3.2, T2)
    c.circle(m, 8, 1.6, T3)
    return c


def shield_charger():
    c, m, y = weapon("small", B1, B3)
    c.rect(6, 15, 7, 11, BLACK)
    c.rect(7, 16, 5, 9, GRAY)
    for row in (17, 20, 23):
        c.rect(7, row, 5, 1, B3)
    c.rect(3, 5, 3, 13, BLACK)
    c.rect(13, 5, 3, 13, BLACK)
    c.rect(4, 6, 1, 11, L2)
    c.rect(14, 6, 1, 11, L2)
    c.circle(m, 9, 4.5, BLACK)
    c.circle(m, 9, 3.4, B2)
    c.circle(m, 9, 1.8, B3)
    return c


def target_painter():
    c, m, y = weapon("small", M2, M3)
    c.rect(7, 12, 5, 14, BLACK)
    c.rect(8, 13, 3, 12, GRAY)
    c.circle(m, 9, 5.5, BLACK)
    c.circle(m, 9, 4, M1)
    c.circle(m, 9, 2, M3)
    return c


# =========================
# SHOTS
# =========================


def battery_ammo():
    c = Canvas(16, 16)
    c.circle(8, 8, 7.5, BLACK)
    c.circle(8, 8, 6, L2)
    c.circle(8, 8, 3.5, HOT)
    c.circle(8, 8, 1.6, PALE)
    return c


def salvo_ammo():
    c = Canvas(7, 18)
    middle(c, [(0, 0), (3, 5), (3.5, 17), (0, 17)], WARM)
    c.rect(2, 4, 3, 11, PALE)
    return c


def harpoon_ammo():
    c = Canvas(16, 42)
    c.rect(7, 12, 3, 29, L2)
    middle(c, [(0, 0), (7, 15), (3, 12), (0, 14)], L3)
    both(c, [(7, 14), (1, 22), (3, 24), (8, 18)], L1)
    return c


def spitter_ammo():
    c = Canvas(11, 11)
    c.circle(5.5, 5.5, 5.5, G2)
    c.circle(5.5, 5.5, 3.6, G3)
    c.circle(5.5, 5.5, 1.8, G4)
    return c


def micro_missile():
    c = Canvas(7, 18)
    middle(c, [(0, 0), (2.5, 5), (2.5, 14), (3.5, 17), (0, 17)], L3)
    c.rect(2, 4, 3, 3, R3)
    return c


# =========================
# UTILITY ITEMS
# =========================


def item(accent):
    """The dark disc with lamps around it that all items are drawn on."""
    c = Canvas(48, 48)
    c.circle(24, 24, 23.5, BLACK)
    c.circle(24, 24, 22, S3)
    c.circle(24, 24, 18, S0)
    for i in range(8):
        angle = i * math.tau / 8 + math.tau / 16
        c.circle(24 + math.cos(angle) * 20, 24 + math.sin(angle) * 20, 1.8, accent)
    return c


def fire_at_will():
    c = item(GOLD)
    for i in range(8):
        angle = i * math.tau / 8
        c.line((24 + math.cos(angle) * 6, 24 + math.sin(angle) * 6),
               (24 + math.cos(angle) * 14, 24 + math.sin(angle) * 14), 3, HOT if i % 2 else WARM)
    c.circle(24, 24, 4, PALE)
    return c


def anchor():
    c = item(B3)
    c.rect(22, 12, 4, 23, B3)
    c.circle(24, 12, 4.5, B3)
    c.circle(24, 12, 2, S0)
    c.rect(16, 18, 16, 3, B3)
    both(c, [(24, 37), (12, 30), (10, 24), (14, 26), (17, 31), (24, 33)], B3)
    return c


def smoke_screen():
    c = item(GRAY)
    for x, y, r, color in ((17, 28, 7, SMOKE1), (31, 28, 7, SMOKE1), (24, 20, 8, SMOKE2), (24, 28, 7, SMOKE2), (21, 19, 4, SMOKE3)):
        c.circle(x, y, r, color)
    return c


def reactor_item(core, bright, big=False, rings=1):
    """A vessel with a window, and the light of its core behind that."""
    c = item(core)
    w = 13 if big else 10
    c.rect(24 - w, 11, w * 2, 26, BLACK)
    c.rect(24 - w + 1.5, 12.5, w * 2 - 3, 23, GRAY)
    for x in (24 - w - 3, 24 + w):
        c.rect(x, 17, 3, 14, L2)
    c.circle(24, 24, 9 if big else 7.5, BLACK)
    c.circle(24, 24, 7.5 if big else 6, core)
    c.circle(24, 24, 4 if big else 3, bright)
    for i in range(rings):
        c.rect(24 - w + 3, 13.5 + i * 3, w * 2 - 6, 1, core)
        c.rect(24 - w + 3, 33.5 - i * 3, w * 2 - 6, 1, core)
    return c


def subspace_shield():
    """A shield whose lower half sinks into another space, with nothing that connects it."""
    c = item(T2)
    c.poly([(24, 9), (36, 13), (36, 25), (12, 25), (12, 13)], BLACK)
    c.poly([(24, 11), (34, 14.5), (34, 24), (14, 24), (14, 14.5)], T2)
    c.poly([(24, 14), (31, 16.5), (31, 24), (17, 24), (17, 16.5)], T3)
    for y, half in ((27, 11), (31, 8), (35, 5), (38, 2)):
        c.rect(24 - half, y, half * 2, 2, T2 if y < 34 else T1)
    return c


def fast_charger():
    c = item(T3)
    c.rect(14, 15, 20, 21, BLACK)
    c.rect(15.5, 16.5, 17, 18, GRAY)
    c.rect(20, 11, 8, 4, L2)
    c.poly([(26, 17), (17, 27), (23, 27), (21, 34), (31, 23.5), (25, 23.5)], T3)
    return c


def countermeasures():
    """Tiny missiles that leave a launcher in all directions."""
    c = item(HOT)
    for turn in range(8):
        a = math.tau * turn / 8
        x, y = math.sin(a), -math.cos(a)
        spot = lambda out, side: (24 + x * out - y * side, 24 + y * out + x * side)
        c.poly([spot(16, 0), spot(12, 1.9), spot(8, 1.9), spot(8, -1.9), spot(12, -1.9)], SMOKE3)
        c.poly([spot(16.5, 0), spot(13, 1.7), spot(13, -1.7)], HOT)
    c.circle(24, 24, 5.5, GRAY)
    c.circle(24, 24, 3, HOT)
    return c


def extradimensional_magazine():
    """A magazine with far more room inside than outside: shells fall into a starry hole."""
    c = item(GOLD)
    for x in (17, 22.5, 28):
        c.poly([(x, 14), (x, 10), (x + 1.7, 7.5), (x + 3.4, 10), (x + 3.4, 14)], GOLD)
    c.poly([(14, 13), (34, 13), (34, 36), (30, 40), (14, 40)], GRAY)
    c.rect(14, 13, 20, 2.5, L2)
    c.poly([(17, 18), (31, 18), (31, 34.5), (28.5, 37), (17, 37)], BLACK)
    c.circle(24, 27.5, 6.5, T2)
    c.circle(24, 27.5, 4.6, BLACK)
    c.circle(24, 27.5, 1.8, T3)
    for x, y in ((18.5, 20), (28.5, 21), (19, 34), (27, 34)):
        c.rect(x, y, 1, 1, L3)
    return c


def sentry_turret():
    c = item(G3)
    c.rect(22, 10, 4, 14, G3)
    c.circle(24, 26, 8, G2)
    c.circle(24, 26, 4, S0)
    both(c, [(18, 31), (11, 37), (14, 39), (21, 34)], G2)
    return c


def supply_drone():
    c = item(GOLD)
    plate(c, [(13, 18), (35, 18), (35, 35), (13, 35)], OLIVE, None, None, 2)
    c.rect(22, 18, 4, 17, GOLD)
    c.rect(13, 25, 22, 3, GOLD)
    both(c, [(24, 9), (17, 15), (24, 14)], L3)
    return c


def emergency_bulkheads():
    c = item(L3)
    for x in (12, 25):
        plate(c, [(x, 12), (x + 11, 12), (x + 11, 36), (x, 36)], GRAY, None, None, 2)
    for y in (16, 24, 32):
        both_circle(c, 15, y, 1.4, L3)
    both(c, [(24, 18), (21, 24), (24, 30)], GOLD)
    return c


# =========================
# BUILT ARENAS: THE HULK AND THE WRECK FIELD
# =========================
# Walls are tiles of 160 x 160 that repeat, so whatever touches an edge has to fit
# the other side.


def hull_panel(c, x, y, w, h, fill, seed):
    """One plate of the hull, with a lit top edge, rivets in the corners and a few scratches."""
    source = random.Random(seed)
    c.rect(x, y, w, h, fill)
    c.rect(x, y, w, 2, L1 if fill != D2 else D4)
    c.rect(x, y + h - 2, w, 2, D1)
    for rx, ry in ((x + 5, y + 5), (x + w - 7, y + 5), (x + 5, y + h - 7), (x + w - 7, y + h - 7)):
        c.rect(rx, ry, 2, 2, K1)
    for _ in range(3):
        sx, sy = x + source.randint(8, w - 20), y + source.randint(8, h - 10)
        c.line((sx, sy), (sx + source.randint(6, 14), sy + source.randint(-2, 2)), 1, D2)


def hull_tile():
    c = Canvas(160, 160)
    c.rect(0, 0, 160, 160, BLACK)
    hull_panel(c, 2, 2, 76, 76, D4, 1)
    hull_panel(c, 82, 2, 76, 36, D3, 2)
    hull_panel(c, 82, 42, 76, 36, D4, 3)
    hull_panel(c, 2, 82, 36, 76, D3, 4)
    hull_panel(c, 42, 82, 116, 76, D4, 5)
    grate(c, 94, 104, 52, 34, D2)
    c.rect(14, 26, 30, 4, D2)
    c.rect(14, 34, 22, 4, D2)
    return c


def deck_tile():
    c = Canvas(160, 160)
    c.rect(0, 0, 160, 160, S1)
    for i in range(0, 160, 40):
        c.rect(i, 0, 2, 160, S0)
        c.rect(0, i, 160, 2, S0)
    for x, y in ((40, 40), (120, 120)):
        grate(c, x + 6, y + 6, 28, 28, S2, 5)
    for x, y in ((2, 2), (82, 82), (122, 42), (42, 122)):
        c.rect(x + 3, y + 3, 2, 2, S3)
    return c


def debris_tile():
    """What is between the pieces deep inside the field."""
    source = random.Random(21)
    c = Canvas(160, 160)
    c.rect(0, 0, 160, 160, S1)
    for _ in range(26):
        x, y = source.randint(-20, 150), source.randint(-20, 150)
        w, h = source.randint(16, 46), source.randint(10, 30)
        color = source.choice((S2, S2, D2, U1, S0))
        # Also on the other side, so that the tile repeats
        for dx in (0, -160, 160):
            for dy in (0, -160, 160):
                c.poly([(x + dx, y + dy + 4), (x + dx + w, y + dy), (x + dx + w - 4, y + dy + h), (x + dx + 3, y + dy + h - 3)], color)
    return c


def debris_chunk(seed):
    """A torn piece of a wreck, drawn along the edges of the paths."""
    source = random.Random(seed)
    c = Canvas(200, 200)
    points = []
    corners = source.randint(7, 10)
    for i in range(corners):
        angle = i * math.tau / corners + source.uniform(-0.2, 0.2)
        radius = source.uniform(70, 96)
        points.append((100 + math.cos(angle) * radius, 100 + math.sin(angle) * radius))
    fill = source.choice((D3, D4, K1 if seed % 2 else D3))
    plate(c, points, fill, L1, D1, 4)
    for _ in range(4):
        x, y = source.randint(55, 125), source.randint(55, 125)
        c.poly(block(x, y, source.randint(14, 28), source.randint(10, 22), 3), source.choice((D2, U1, D1)))
    for _ in range(3):
        a = (source.randint(50, 150), source.randint(50, 150))
        c.line(a, (a[0] + source.randint(-30, 30), a[1] + source.randint(-30, 30)), 3, BLACK)
    rivets(c, [(source.randint(50, 150), source.randint(50, 150)) for _ in range(6)], K2)
    return c


def cracks(c, source, x, y, w, h, count):
    """Dark cracks with a glow deep inside, so that it can be seen that this breaks."""
    for _ in range(count):
        px, py = source.randint(x + 20, x + w - 20), source.randint(y + 20, y + h - 20)
        for _ in range(source.randint(3, 5)):
            nx, ny = px + source.randint(-40, 40), py + source.randint(-40, 40)
            c.line((px, py), (nx, ny), 5, BLACK)
            c.line((px, py), (nx, ny), 2, R2)
            px, py = nx, ny


def weak_plate():
    """A part of the hull that is cracked and can be shot away. Up faces the corridor."""
    source = random.Random(31)
    c = Canvas(320, 320)
    c.rect(0, 0, 320, 320, BLACK)
    hull_panel(c, 3, 3, 154, 154, U2, 6)
    hull_panel(c, 163, 3, 154, 154, U1, 7)
    hull_panel(c, 3, 163, 154, 154, U1, 8)
    hull_panel(c, 163, 163, 154, 154, U2, 9)
    for x in range(0, 320, 40):
        c.poly([(x, 0), (x + 20, 0), (x + 4, 18), (x - 16, 18)], R1)
    cracks(c, source, 0, 30, 320, 290, 4)
    for _ in range(5):
        c.circle(source.randint(40, 280), source.randint(60, 280), source.randint(10, 22), D1)
    c.rect(0, 0, 320, 4, BLACK)
    c.rect(0, 316, 320, 4, BLACK)
    c.rect(0, 0, 4, 320, BLACK)
    c.rect(316, 0, 4, 320, BLACK)
    return c


def debris_block():
    """Loose debris that can be shot away, given time."""
    source = random.Random(41)
    c = Canvas(320, 320)
    points = []
    for i in range(12):
        angle = i * math.tau / 12 + source.uniform(-0.12, 0.12)
        radius = source.uniform(138, 158)
        points.append((160 + math.cos(angle) * radius, 160 + math.sin(angle) * radius))
    plate(c, points, U1, U3, D1, 5)
    for _ in range(7):
        x, y = source.randint(60, 220), source.randint(60, 220)
        c.poly(block(x, y, source.randint(26, 50), source.randint(18, 40), 5), source.choice((D3, U2, D2, K1)))
    cracks(c, source, 40, 40, 240, 240, 4)
    return c


def cargo_stack():
    c = Canvas(300, 300)
    for (x, y), color in zip(((6, 6), (154, 6), (6, 154), (154, 154)), (S3, G1, G1, S3)):
        c.rect(x, y, 140, 140, BLACK)
        c.rect(x + 4, y + 4, 132, 132, color)
        c.rect(x + 4, y + 4, 132, 4, GRAY)
        c.rect(x + 62, y + 4, 16, 132, S2)
        c.rect(x + 4, y + 62, 132, 16, S2)
        c.rect(x + 14, y + 14, 30, 8, G3 if color == S3 else GRAY)
    return c


def hulk_core():
    """What still runs in the dead ship. Its guns turn at (±74, 40) from the middle."""
    c = Canvas(240, 240)
    m = 120
    c.ngon(m, m, 118, 8, BLACK, math.pi / 8)
    c.ngon(m, m, 113, 8, D3, math.pi / 8)
    c.ngon(m, m, 96, 8, BLACK, math.pi / 8)
    c.ngon(m, m, 92, 8, D4, math.pi / 8)
    for i in range(8):
        angle = i * math.tau / 8
        c.line((m + math.cos(angle) * 60, m + math.sin(angle) * 60),
               (m + math.cos(angle) * 108, m + math.sin(angle) * 108), 10, BLACK)
        c.line((m + math.cos(angle) * 62, m + math.sin(angle) * 62),
               (m + math.cos(angle) * 104, m + math.sin(angle) * 104), 4, E1)
    for radius, color in ((58, BLACK), (54, K1), (44, BLACK), (40, E0), (30, E1), (20, E2), (10, HOT)):
        c.circle(m, m, radius, color)
    for x in (m - 74, m + 74):
        socket(c, x, m + 40, "large")
    return c


def lifepod():
    c = Canvas(72, 112)
    c.poly(block(10, 8, 52, 92, 16), BLACK)
    c.poly(block(14, 12, 44, 84, 13), GRAY)
    c.rect(14, 12, 44, 4, K3)
    c.poly(block(22, 20, 28, 20, 6), BLACK)
    c.poly(block(25, 23, 22, 14, 4), T2)
    c.rect(26, 24, 8, 3, T3)
    c.rect(14, 56, 44, 6, S2)
    c.rect(14, 70, 44, 6, S2)
    c.rect(24, 98, 24, 10, BLACK)
    c.rect(28, 100, 16, 6, D3)
    c.circle(36, 6, 6, BLACK)
    c.circle(36, 6, 4, G3)
    c.circle(36, 6, 2, G4)
    return c


def blast_door():
    """Drawn standing up: it closes a doorway from top to bottom."""
    c = Canvas(48, 680)
    c.rect(0, 0, 48, 680, BLACK)
    c.rect(4, 4, 40, 672, D4)
    c.rect(4, 4, 6, 672, L1)
    c.rect(38, 4, 6, 672, D2)
    for y in range(20, 660, 56):
        c.poly([(10, y), (38, y + 14), (38, y + 28), (10, y + 14)], R1)
    c.rect(4, 336, 40, 8, BLACK)
    rivets(c, [(8, y) for y in range(12, 670, 30)] + [(38, y) for y in range(26, 670, 30)], K2)
    return c


def salvage_cache():
    c = Canvas(96, 96)
    c.poly(block(6, 10, 84, 76, 10), BLACK)
    c.poly(block(10, 14, 76, 68, 8), S3)
    c.rect(10, 14, 76, 4, K2)
    c.rect(42, 14, 12, 68, S1)
    c.rect(18, 26, 18, 18, G2)
    c.rect(22, 30, 10, 10, G4)
    c.rect(60, 54, 18, 18, G2)
    c.rect(64, 58, 10, 10, G4)
    return c


# =========================
# LATE ENEMIES AND THE RIFT WEAPONS
# =========================

FIRST = len(make_boss.COLORS)
make_boss.COLORS.extend([(44, 22, 70), (104, 56, 168), (186, 128, 255), (232, 208, 255)])
V1, V2, V3, V4 = range(FIRST, FIRST + 4)


def assault_gunship():
    """Its armor is a plate of its own in front, see assault_plate."""
    c = Canvas(94, 130)
    outlined(c, [(0, 4), (22, 8), (30, 26), (30, 44), (44, 58), (44, 92), (30, 104), (24, 122), (0, 122)], D3, L1, D1, 3)
    outlined(c, [(0, 20), (12, 26), (16, 46), (16, 96), (0, 102)], D4, L2, D2, 3)
    middle(c, [(0, 26), (6, 32), (7, 44), (0, 50)], R2)
    middle(c, [(0, 31), (3, 34), (4, 41), (0, 45)], WARM)
    # The gun stands in this ring
    c.circle(47, 70, 15, BLACK)
    c.circle(47, 70, 12, D2)
    # Its sides are open, that is where it can be hurt
    for y in (62, 72, 82):
        both_rect(c, 7, y, 14, 6, BLACK)
        both_rect(c, 9, y + 2, 10, 2, HOT)
    both_rect(c, 24, 10, 8, 22, L1)
    both_rect(c, 26, 119, 14, 9, BLACK)
    both_rect(c, 28, 121, 10, 5, HOT)
    return c


def assault_plate():
    c = Canvas(104, 26)
    m = 52
    plate(c, [(m, 2), (m + 34, 5), (m + 50, 16), (m + 50, 24), (m + 30, 17), (m, 14),
              (m - 30, 17), (m - 50, 24), (m - 50, 16), (m - 34, 5)], L1, L3, None, 3)
    for x in (18, 34):
        both_rect(c, x, 8, 4, 4, D2)
    return c


def swarm_frigate():
    c = Canvas(76, 112)
    outlined(c, [(0, 4), (8, 12), (14, 34), (18, 44), (18, 88), (12, 106), (0, 106)], D3, L1, D1, 3)
    # Five tubes on each side, one behind the other, and all of them point ahead
    both(c, [(20, 34), (6, 44), (3, 50), (3, 88), (20, 94)], BLACK)
    both(c, [(20, 38), (8, 46), (6, 52), (6, 86), (20, 90)], D2)
    for i in range(5):
        y = 48 + i * 8
        both(c, [(8, y), (18, y - 5), (18, y), (8, y + 5)], BLACK)
        both_circle(c, 9.5, y + 1.5, 2.4, HOT)
    middle(c, [(0, 12), (4, 18), (6, 34), (0, 40)], R2)
    middle(c, [(0, 18), (2, 22), (3, 31), (0, 35)], WARM)
    for y in (52, 66, 80):
        middle(c, [(0, y), (10, y + 2), (10, y + 9), (0, y + 11)], D4)
    both_rect(c, 28, 104, 8, 6, HOT)
    return c


def flare_missile():
    """So many of them fly at once that each is very small."""
    c = Canvas(8, 16)
    middle(c, [(0, 0), (3, 5), (3, 12), (4, 16), (0, 16)], BLACK)
    middle(c, [(0, 1), (2, 5), (2, 13), (0, 13)], R3)
    c.rect(3, 2, 2, 3, PALE)
    return c


def tether_ship():
    c = Canvas(58, 62)
    outlined(c, [(0, 4), (10, 12), (14, 26), (26, 38), (26, 48), (12, 50), (8, 58), (0, 58)], D3, L1, D1, 2)
    # The ring that the beam comes out of
    c.circle(29, 32, 13, BLACK)
    c.circle(29, 32, 10.5, L1)
    c.circle(29, 32, 7.5, BLACK)
    c.circle(29, 32, 5.5, HOT)
    c.circle(29, 32, 3, PALE)
    middle(c, [(0, 8), (3, 12), (3, 16), (0, 18)], WARM)
    both_rect(c, 19, 57, 6, 4, HOT)
    return c


def battle_carrier():
    """The places of the turrets are in BattleCarrier.cs, and that of the gun in its scene."""
    c = Canvas(200, 304)
    outlined(c, [(0, 6), (24, 14), (42, 48), (62, 66), (94, 96), (94, 226), (72, 250), (60, 290), (0, 290)], D3, L1, D1, 5)
    outlined(c, [(0, 26), (16, 34), (30, 66), (36, 96), (36, 246), (28, 276), (0, 276)], D4, L2, D2, 4)
    middle(c, [(0, 34), (9, 42), (12, 58), (0, 66)], R2)
    middle(c, [(0, 40), (5, 46), (6, 55), (0, 60)], WARM)
    # The hangar goes from one side to the other
    both_rect(c, 10, 130, 56, 66, BLACK)
    both_rect(c, 14, 134, 48, 58, D1)
    both_rect(c, 14, 134, 48, 4, WARM)
    both_rect(c, 14, 188, 48, 4, WARM)
    both(c, [(38, 146), (49, 174), (38, 167), (27, 174)], R3)
    # Rings for the four turrets
    for y in (108, 218):
        both_circle(c, 32, y, 19, BLACK)
        both_circle(c, 32, y, 16, D2)
    # And for the gun
    c.circle(100, 98, 18, BLACK)
    c.circle(100, 98, 15, D2)
    for y in (128, 156, 184, 212):
        middle(c, [(0, y), (22, y + 3), (22, y + 17), (0, y + 20)], D2)
        middle(c, [(0, y + 7), (13, y + 8), (13, y + 11), (0, y + 12)], WARM)
    both_rect(c, 72, 240, 12, 30, L1)
    for x in (44, 70):
        both_rect(c, x, 286, 20, 14, BLACK)
        both_rect(c, x + 3, 289, 14, 8, HOT)
    return c


def guard_turret():
    """Two thin barrels. The middle of its base is the middle of the picture."""
    c = Canvas(30, 44)
    for x in (9, 17):
        c.rect(x, 1, 5, 22, BLACK)
        c.rect(x + 1, 2, 3, 20, L2)
        c.rect(x + 1, 2, 3, 3, B3)
    c.circle(15, 22, 13, BLACK)
    c.circle(15, 22, 11, L1)
    c.circle(15, 22, 7, BLACK)
    c.circle(15, 22, 5, B2)
    c.circle(15, 22, 2.5, B3)
    return c


def rift_launcher():
    """One tube that is held by two claws, with something violet in it."""
    c, m, y = weapon("medium", V2, V4)
    c.rect(7, 8, 11, 26, BLACK)
    c.rect(8, 9, 9, 24, GRAY)
    c.rect(10, 4, 5, 26, V1)
    middle(c, [(0, 3), (2, 8), (2, 24), (0, 24)], V2)
    middle(c, [(0, 4), (1, 8), (1, 14), (0, 14)], V4)
    both(c, [(3, 26), (3, 12), (8, 5), (9, 9), (6, 14), (6, 26)], BLACK)
    both(c, [(4, 25), (4, 13), (8, 7), (5.5, 14), (5.5, 25)], SMOKE2)
    for top in (17, 24):
        c.rect(6, top, 13, 3, BLACK)
        c.rect(8, top + 1, 9, 1, V3)
    return c


def rift_battery():
    c, m, y = weapon("large", V2, V4)
    c.rect(5, 12, 23, 34, BLACK)
    c.rect(7, 14, 19, 30, GRAY)
    c.rect(13, 4, 7, 34, V1)
    middle(c, [(0, 3), (3, 10), (3, 32), (0, 32)], V2)
    middle(c, [(0, 5), (1.5, 10), (1.5, 20), (0, 20)], V4)
    both(c, [(2, 38), (2, 15), (9, 4), (12, 8), (7, 17), (7, 38)], BLACK)
    both(c, [(3.5, 37), (3.5, 16), (9, 7), (10, 9), (6, 17), (6, 37)], SMOKE2)
    for top in (19, 27, 35):
        c.rect(7, top, 19, 4, BLACK)
        c.rect(9, top + 1, 15, 2, V3)
    both_circle(c, 5, 42, 3, V3)
    return c


def rift_ammo():
    c = Canvas(8, 18)
    middle(c, [(0, 0), (3, 5), (3, 14), (4, 18), (0, 18)], V1)
    middle(c, [(0, 1), (2, 5), (2, 15), (0, 15)], V3)
    c.rect(3, 3, 2, 5, V4)
    return c


def nova_cannon():
    """Two bent arms around an open end, where the ball grows."""
    c, m, y = weapon("medium", G2, G4)
    c.rect(8, 18, 9, 16, BLACK)
    c.rect(9, 19, 7, 14, GRAY)
    c.rect(11, 14, 3, 18, G2)
    c.rect(12, 14, 1, 18, G4)
    both(c, [(3, 32), (3, 22), (8, 15), (9, 4), (12, 9), (11, 20), (7, 32)], BLACK)
    both(c, [(4, 31), (4, 23), (9, 16), (9.5, 7), (11, 10), (10, 19), (6, 31)], SMOKE2)
    both_rect(c, 9, 9, 1, 5, T3)
    for top in (21, 27):
        c.rect(7, top, 11, 3, BLACK)
        c.rect(9, top + 1, 7, 1, T3)
    return c


def nova_ammo():
    c = Canvas(29, 29)
    c.circle(14.5, 14.5, 14.5, G2)
    c.circle(14.5, 14.5, 11.5, G3)
    c.circle(14.5, 14.5, 7.5, G4)
    c.circle(14.5, 14.5, 4, WHITE)
    return c


def proton_launcher():
    """One wide tube between two rails, with the head of the torpedo in its mouth."""
    c, m, y = weapon("medium", G2, G4)
    both(c, [(3, 14), (6, 9), (7, 32), (3, 29)], BLACK)
    both(c, [(4, 15), (6, 12), (6, 30), (4, 28)], SMOKE2)
    c.rect(6, 5, 13, 30, BLACK)
    c.rect(7, 6, 11, 28, GRAY)
    c.rect(8, 6, 1, 28, SMOKE3)
    c.rect(9, 6, 7, 12, BLACK)
    middle(c, [(0, 2), (2.5, 7), (2.5, 17), (0, 17)], G3)
    middle(c, [(0, 4), (1, 7), (1, 15), (0, 15)], G4)
    for top in (20, 25, 30):
        c.rect(8, top, 9, 3, BLACK)
        c.rect(9, top + 1, 7, 1, G3)
    return c


def proton_ammo():
    c = Canvas(11, 28)
    both(c, [(3, 17), (0, 24), (0, 27), (4, 24)], GRAY)
    middle(c, [(0, 0), (4, 7), (4, 23), (2.5, 27), (0, 27)], SMOKE2)
    middle(c, [(0, 2), (2.5, 8), (2.5, 20), (0, 20)], G3)
    middle(c, [(0, 4), (1.2, 9), (1.2, 17), (0, 17)], G4)
    return c


def burst_rockets():
    """Three open tubes beside each other, the middle one in front, with a rocket in each."""
    c, m, y = weapon("medium", R2, WARM)
    for x, top in ((2, 11), (16, 11), (9, 5)):
        c.rect(x, top, 7, 24, BLACK)
        c.rect(x + 1, top + 1, 5, 22, GRAY)
        c.rect(x + 1, top + 1, 1, 22, SMOKE3)
        c.rect(x + 2, top, 3, 9, BLACK)
        c.poly([(x + 3.5, top - 4), (x + 5, top + 1), (x + 5, top + 7), (x + 2, top + 7), (x + 2, top + 1)], R3)
        c.rect(x + 3, top + 2, 1, 5, WARM)
    c.rect(1, 25, 23, 5, BLACK)
    c.rect(2, 26, 21, 3, SMOKE2)
    c.rect(2, 27, 21, 1, R3)
    return c


def burst_rocket():
    c = Canvas(7, 15)
    both(c, [(2, 9), (0, 12), (0, 15), (2, 14)], GRAY)
    c.rect(2, 3, 3, 11, L3)
    c.rect(2, 2, 3, 4, R3)
    c.rect(3, 0, 1, 2, R3)
    return c


# =========================
# THE FREIGHTER OF THE ESCORT
# =========================

# Green like all friendly things, from dark to light, and the paint of its cargo
FREIGHT_FIRST = len(make_boss.COLORS)
make_boss.COLORS.extend([
    (24, 36, 32), (38, 56, 48), (54, 80, 68), (78, 112, 94), (112, 150, 126),
    (150, 92, 34), (204, 136, 52), (34, 88, 98), (58, 134, 142),
])
Q0, Q1, Q2, Q3, Q4, O1, O2, W1, W2 = range(FREIGHT_FIRST, len(make_boss.COLORS))


def container(c, x, y, w, h, dark, light):
    """A box of cargo with ribs, on both sides."""
    both_rect(c, x, y, w, h, BLACK)
    both_rect(c, x + 3, y + 3, w - 6, h - 6, dark)
    for rib in range(x + 5, x + w - 5, 6):
        both_rect(c, rib, y + 5, 3, h - 10, light)
    both_rect(c, x + 3, y + h // 2 - 2, w - 6, 4, dark)


def transport():
    """A long spine with six containers in clamps, a bridge like a hammer, and big engines."""
    c = Canvas(160, 336)
    # The spine that carries everything
    middle(c, [(0, 60), (24, 60), (24, 270), (0, 270)], BLACK)
    middle(c, [(0, 60), (20, 60), (20, 270), (0, 270)], Q1)
    # Cargo, and the clamps between it
    for y, dark, light in ((92, O1, O2), (148, W1, W2), (204, O1, O2)):
        container(c, 13, y, 45, 50, dark, light)
    for y in (84, 141, 197, 253):
        both(c, [(6, y + 2), (12, y - 3), (64, y - 3), (64, y + 11), (12, y + 11), (6, y + 6)], BLACK)
        both_rect(c, 11, y, 53, 8, Q3)
        both_rect(c, 11, y, 53, 2, Q4)
        both_rect(c, 8, y + 2, 3, 4, G3)
    # The bridge: armored cheeks around a long window
    outlined(c, [(0, 6), (14, 9), (26, 24), (46, 38), (51, 47), (56, 56), (56, 78), (42, 88), (0, 88)], Q2, Q4, Q1, 4)
    both(c, [(30, 52), (44, 42), (53, 50), (36, 62)], Q0)
    both(c, [(30, 70), (36, 66), (54, 60), (54, 72), (40, 82), (30, 82)], Q3)
    middle(c, [(0, 14), (9, 17), (18, 32), (18, 46), (10, 54), (0, 54)], BLACK)
    middle(c, [(0, 17), (7, 20), (15, 33), (15, 44), (8, 51), (0, 51)], C1)
    middle(c, [(0, 19), (5, 21), (11, 32), (0, 34)], C3)
    middle(c, [(0, 37), (13, 37), (13, 42), (0, 42)], C2)
    # The back of the ship from above: pipes, hatches, a dish
    both_rect(c, 63, 92, 3, 166, Q3)
    for y in (100, 126, 152, 206, 232):
        middle(c, [(0, y), (10, y), (10, y + 16), (0, y + 16)], BLACK)
        middle(c, [(0, y + 2), (8, y + 2), (8, y + 14), (0, y + 14)], Q2)
        middle(c, [(0, y + 6), (5, y + 6), (5, y + 9), (0, y + 9)], G3)
    c.circle(80, 187, 17, BLACK)
    c.circle(80, 187, 14, Q3)
    c.circle(80, 187, 11, Q4)
    c.circle(80, 187, 7, Q2)
    c.line((80, 187), (87, 179), 3, BLACK)
    c.circle(87, 179, 3, G4)
    # Three engines behind a block of armor
    outlined(c, [(0, 262), (44, 262), (58, 270), (64, 280), (66, 290), (60, 312), (0, 312)], Q2, Q4, Q1, 4)
    both(c, [(20, 272), (42, 268), (44, 300), (24, 304)], Q0)
    for x in (26, 33, 40):
        both(c, [(x, 276), (x + 3, 275), (x + 3, 299), (x, 300)], Q3)
    middle(c, [(0, 270), (12, 270), (16, 280), (16, 302), (0, 302)], Q3)
    middle(c, [(0, 275), (7, 275), (7, 296), (0, 296)], BLACK)
    middle(c, [(0, 277), (5, 277), (5, 294), (0, 294)], G2)
    middle(c, [(0, 280), (2, 280), (2, 291), (0, 291)], G4)
    for x, w in ((40, 32), (80, 28), (120, 32)):
        c.poly([(x - w / 2 + 3, 310), (x + w / 2 - 3, 310), (x + w / 2, 328), (x - w / 2, 328)], BLACK)
        c.poly([(x - w / 2 + 6, 312), (x + w / 2 - 6, 312), (x + w / 2 - 4, 322), (x - w / 2 + 4, 322)], GRAY)
        c.rect(x - w / 2 + 3, 322, w - 6, 8, T2)
        c.rect(x - w / 2 + 7, 323, w - 14, 5, T3)
    return c


PICTURES = {
    "Broadside": broadside, "Nest": nest, "Juggernaut": juggernaut, "Engineer": engineer,
    "Guardian": guardian, "Wraith": wraith, "Arsenal": arsenal, "Reactor": reactor,
    "Mothership": mothership, "Dreadnought": dreadnought,
    "Vanguard": vanguard, "Cruiser": cruiser, "Cruiser_engine": cruiser_engine, "Aegis": aegis, "Monitor": monitor,
    "Escort_carrier": escort_carrier, "Breacher": breacher, "Leech": leech, "Screener": screener,
    "Veil": veil, "Fire_ship": fire_ship,
    "Own_fighter": own_fighter, "Own_bomber": own_bomber,
    "Enemy_fighter": enemy_fighter, "Enemy_bomber": enemy_bomber, "Sentry": sentry, "Own_mine": own_mine,
    "Main_battery": main_battery, "Storm_array": storm_array, "Fighter_hangar": fighter_hangar, "Bomber_hangar": bomber_hangar,
    "Fighter_deck": fighter_deck, "Bomber_deck": bomber_deck,
    "Salvo_cannon": salvo_cannon, "Mine_launcher": mine_launcher, "Harpoon": harpoon,
    "Burst_emitter": burst_emitter, "Burst_ammo": burst_ammo,
    "Plasma_spitter": plasma_spitter, "Micro_missile_rack": micro_missile_rack,
    "Static_coil": static_coil, "Target_painter": target_painter, "Shield_charger": shield_charger,
    "Battery_ammo": battery_ammo, "Salvo_ammo": salvo_ammo, "Harpoon_ammo": harpoon_ammo,
    "Spitter_ammo": spitter_ammo, "Micro_missile": micro_missile,
    "Fire_at_will": fire_at_will, "Anchor": anchor, "Smoke_screen": smoke_screen,
    "Basic_reactor": lambda: reactor_item(SMOKE1, SMOKE3), "Advanced_reactor": lambda: reactor_item(T2, T3),
    "High_capacity_reactor": lambda: reactor_item(G2, G4, True, 2), "Antimatter_reactor": lambda: reactor_item(M2, M3, True),
    "Subspace_shield": subspace_shield,
    "Fast_charger": fast_charger, "Countermeasures": countermeasures,
    "Extradimensional_magazine": extradimensional_magazine, "Sentry_turret": sentry_turret, "Supply_drone": supply_drone,
    "Emergency_bulkheads": emergency_bulkheads,
    "Patrol_ship": patrol_ship,
    "Overloaded_reactor": overloaded_reactor,
    "Jump_gate": jump_gate,
    "Fuel_tank": fuel_tank,
    "Old_turret": old_turret,
    "Repair_buoy": repair_buoy,
    "Broken_satellite": broken_satellite,
    "Supply_wreck": supply_wreck,
    "Siege_platform": siege_platform,
    "Siege_mortar": siege_mortar,
    "Flak_turret": flak_turret,
    "Stranded_ship": stranded_ship,
    "Transport": transport,
    "Black_box": black_box,
    "Harvester": harvester,
    "Silent_one": silent_one,
    "Mirror": mirror,
    "Commander": commander,
    "Antenna": antenna,
    "Binary": binary,
    "Nemesis": nemesis,
    "Dart": dart, "Dart_lit": lambda: dart(True), "Afterburner_flame": afterburner_flame,
    "Cutter": cutter, "Cutter_blade": cutter_blade, "Corsair": corsair, "Reaver": reaver,
    "Hull_tile": hull_tile, "Deck_tile": deck_tile, "Debris_tile": debris_tile,
    "Debris_chunk1": lambda: debris_chunk(51), "Debris_chunk2": lambda: debris_chunk(52),
    "Debris_chunk3": lambda: debris_chunk(53),
    "Weak_plate": weak_plate, "Debris_block": debris_block, "Cargo_stack": cargo_stack,
    "Hulk_core": hulk_core, "Lifepod": lifepod, "Blast_door": blast_door, "Salvage_cache": salvage_cache,
    "Assault_gunship": assault_gunship, "Assault_plate": assault_plate, "Swarm_frigate": swarm_frigate,
    "Flare_missile": flare_missile, "Tether_ship": tether_ship,
    "Battle_carrier": battle_carrier, "Guard_turret": guard_turret,
    "Rift_launcher": rift_launcher, "Rift_battery": rift_battery, "Rift_ammo": rift_ammo,
    "Nova_cannon": nova_cannon, "Nova_ammo": nova_ammo,
    "Proton_launcher": proton_launcher, "Proton_ammo": proton_ammo,
    "Burst_rockets": burst_rockets, "Burst_rocket": burst_rocket,
}


def sheet(pictures):
    """All of them next to each other, small ones three times as big."""
    big = Canvas(1560, 1180)
    for row in big.rows:
        row[:] = bytes([N2]) * big.w
    x, y, height = 10, 10, 0
    for c in pictures:
        zoom = 3 if c.h <= 66 else 1
        if x + c.w * zoom > big.w - 10:
            x, y, height = 10, y + height + 12, 0
        for row in range(c.h):
            for column, color in enumerate(c.rows[row]):
                if color:
                    big.rect(x + column * zoom, y + row * zoom, zoom, zoom, color)
        x += c.w * zoom + 12
        height = max(height, c.h * zoom)
    return big


if __name__ == "__main__":
    drawn = {name: draw() for name, draw in PICTURES.items()}
    if len(sys.argv) > 1:
        make_boss.SPRITES = sys.argv[1]
        sheet(drawn.values()).save("pictures")
    else:
        for name, picture in drawn.items():
            picture.save(name)
