"""Draws every item of the game in two other styles, only to look at.

Nothing here is used by the game, and Godot ignores this folder.
Run it again after changing something: python concepts/make_item_sketches.py

Every item is a square of 100 x 100. The commands are: R x y w h, C x y r, P points,
S the right half of a shape around the middle (distance,y), L line, D curve. With "!"
the mirror image is drawn too. The last letter is the color: k dark, m metal, w light,
a the color of the item, b a brighter one, n nothing. "@" is the round base of a weapon.
"""

import json
import math
import os
import random
import re
import struct
import sys
import zlib
from multiprocessing import Pool

HERE = os.path.dirname(os.path.abspath(__file__))
GAME = os.path.join(HERE, "..")
sys.path.insert(0, os.path.join(GAME, "tools"))

import workshop_items
OUT = os.path.join(HERE, "items")

# Pencil on paper: machines that could work. This style is in the game now.
WORKSHOP_BASE = workshop_items.BASE
WORKSHOP = {number: text for number, _, text in workshop_items.ITEMS.values()}

# Thick ink and flat colors: one simple idea for each
COMIC_BASE = "C 50 80 17 k;C 50 80 8 a"
COMIC = {
    # Weapons
    0: "S 0,4 8,14 8,60 14,66 14,76 0,76 m;S 0,10 4,16 4,62 0,62 b;@",
    1: "S 0,4 9,4 9,12 7,12 7,48 15,52 15,76 0,76 m;R 39 4 22 10 k;R 37 56 26 7 a;@",
    2: "S 0,6 8,6 20,24 20,44 10,56 12,74 0,74 m;C 50 34 15 a;C 45 29 5 b;R 42 4 16 6 k;@",
    3: "S 0,6 28,6 22,20 9,40 11,74 0,74 m;S 0,6 28,6 24,14 0,14 k;C! 30 9 4 a;C 50 9 4 a;C! 40 9 4 a;R 38 46 24 8 a;@",
    4: "C 50 24 21 k;C 50 11 6 m;C! 62 18 6 m;C! 62 31 6 m;C 50 37 6 m;C 50 24 5 a;S 0,44 10,44 14,74 0,74 m;@",
    5: "P! 22,4 32,4 34,30 45,42 45,62 36,62 22,36 m;P 52,4 40,24 49,24 45,40 60,18 51,18 b;R 34 56 32 10 a;@",
    6: "S 0,34 8,34 14,46 14,74 0,74 m;P 50,2 54,10 64,8 60,18 68,24 58,28 56,38 50,32 44,38 42,28 32,24 40,18 36,8 46,10 b;C 50 21 5 w;R 36 50 28 8 a;@",
    7: "S 0,8 22,8 22,22 14,26 14,50 20,54 20,74 0,74 m;R 28 6 44 12 k;P 50,28 53,35 60,34 56,40 60,46 53,45 50,52 47,45 40,46 44,40 40,34 47,35 a;@",
    8: "S 0,12 12,20 12,34 8,40 14,50 14,74 0,74 m;C 50 26 8 b;R 38 46 24 7 a;R 38 58 24 7 a;@",
    9: "R! 32 8 12 48 m;R! 30 6 16 9 k;S 0,44 26,48 22,72 0,76 m;C 50 52 7 a;L 50,52 55,46 w;@",
    10: "P 41,6 59,6 59,18 71,18 71,36 59,36 59,48 41,48 41,36 29,36 29,18 41,18 b;S 0,46 8,46 14,74 0,74 m;@",
    11: "R! 28 2 14 68 k;R! 31 10 8 8 a;R! 31 26 8 8 a;R! 31 42 8 8 a;S 0,2 5,12 5,66 0,66 b;R 28 60 44 12 m;@",
    12: "S 0,2 14,30 8,44 14,74 0,74 m;S 0,8 7,30 4,42 0,42 b;P! 60,24 78,14 74,36 62,42 a;R 34 52 32 9 k;@",
    13: "S 0,2 16,16 18,56 26,72 0,74 m;S 0,2 16,16 0,24 a;L! 34,32 47,37 k;C! 42 41 3.5 b;L 40,53 45,49 50,53 55,49 60,53 k;@",
    14: "P! 63,38 80,62 63,62 a;S 0,2 14,20 14,56 0,62 w;S 0,2 14,20 0,22 a;C 50 34 6 k;R 36 60 28 12 k;@",
    15: "C 50 34 30 k;C 50 34 7 a;C 50 14 6 a;C! 66 22 6 a;C! 70 40 6 a;C! 58 54 6 a;S 0,62 12,62 14,74 0,74 m;@",
    16: "S 0,10 17,10 17,22 9,28 14,48 14,74 0,74 m;R 31 8 38 10 k;C 50 46 9 a;P 50,40 52,45 57,46 52,48 50,53 48,48 43,46 48,45 b;@",
    17: "P! 55,40 72,48 64,58 56,54 a;S 0,0 4,20 5,46 16,56 12,74 0,74 m;S 0,0 4,20 0,44 b;@",
    18: "P 46,44 54,44 58,74 42,74 m;D M22,10 A28,28 0 1 0 78,10 L66,16 A16,16 0 1 1 34,16 Z m;C! 28 12 6 a;C 50 22 9 b;@",
    19: "S 0,14 30,18 34,44 22,64 0,68 m;C 50 38 22 k;C 50 38 16 a;C 44 32 6 b;R! 16 58 14 12 k;@",
    20: "P 50,0 56,12 68,6 68,19 81,21 73,31 82,41 69,44 66,57 56,50 50,61 44,50 34,57 31,44 18,41 27,31 19,21 32,19 32,6 44,12 a;C 50 31 15 b;S 0,58 14,58 14,74 0,74 k;@",
    21: "R! 14 12 16 44 m;R 42 4 16 50 m;R! 12 10 20 10 k;R 40 2 20 10 k;P 12,50 88,50 80,74 20,74 m;R 24 58 52 7 a;@",
    22: "R 44 24 12 44 k;R! 20 34 10 34 k;C 50 16 13 b;C! 25 28 9 b;P 8,60 92,60 84,74 16,74 m;@",
    24: "P! 14,10 24,8 40,54 30,58 m;P! 32,4 42,4 46,54 37,54 m;R 45 2 10 52 m;S 0,50 22,52 18,74 0,74 k;R 34 58 32 7 a;@",
    25: "P 50,0 55,12 45,12 a;P! 18,32 30,27 30,37 a;P! 26,8 38,15 33,20 a;P! 26,56 38,49 33,44 a;C 50 32 22 k;C 50 32 10 b;S 0,56 16,56 16,74 0,74 m;@",
    26: "S 0,0 10,16 4,18 4,56 0,56 w;P! 46,10 22,24 20,42 30,32 46,28 m;S 0,52 16,56 14,74 0,74 k;R 40 50 20 6 a;@",
    27: "S 0,8 6,18 14,32 18,48 10,64 0,68 a;C 43 46 6 b;P! 64,56 76,60 72,74 60,72 k;S 0,62 12,64 12,74 0,74 m;C 68 14 4.5 a;C 31 20 3.5 a;@",
    28: "P 18,14 82,14 78,64 22,64 k;P! 32,18 40,34 24,34 a;P 50,18 58,34 42,34 a;P! 34,40 41,56 27,56 b;P 50,40 58,56 42,56 b;S 0,62 14,62 14,74 0,74 m;@",
    29: "S 0,40 8,40 8,48 16,48 16,56 10,56 10,74 0,74 m;C 50 22 19 b;L 38,24 44,14 49,30 55,14 61,26 k;R 32 46 36 8 a;L! 74,10 84,4 a;L! 76,24 88,26 a;@",
    30: "R 46 0 8 10 k;R! 18 22 10 8 k;C 50 26 24 w;C 50 26 16 a;C 50 26 8 w;C 50 26 3 k;S 0,50 10,50 14,74 0,74 m;@",
    31: "P 14,8 86,8 92,20 92,66 8,66 8,20 m;R 16 18 68 42 k;S 0,18 7,34 26,52 7,50 0,56 a;S 0,28 3,36 0,42 b;@",
    32: "P 14,8 86,8 92,20 92,66 8,66 8,20 m;R 14 18 72 42 k;S 0,20 8,28 32,32 32,42 9,44 7,57 0,57 a;S 0,26 4,30 0,38 b;C! 28 38 3 w;@",
    23: "P 10,4 78,4 94,22 94,70 10,70 k;L 20,64 72,10 w;P 28,14 38,36 28,31 18,36 a;P 52,30 62,52 52,47 42,52 a;P 78,38 88,60 78,55 68,60 a;@",
    33: "P 6,10 94,10 94,70 6,70 k;P! 27,14 32,24 46,28 46,36 32,38 30,52 24,52 22,38 8,36 8,28 22,24 a;P 50,34 55,44 66,48 66,55 55,57 53,66 47,66 45,57 34,55 34,48 45,44 b;@",
    # Shields: emblems
    100: "S 0,8 34,18 32,56 18,78 0,92 a;S 0,18 24,26 23,54 12,72 0,82 b",
    101: "S 0,6 30,28 18,66 0,94 a;P 56,22 34,54 47,54 42,78 66,44 53,44 w",
    102: "S 0,4 42,14 40,60 24,82 0,96 k;S 0,14 32,22 31,56 18,74 0,86 a;S 0,42 22,28 22,40 0,54 w;S 0,62 17,51 17,62 0,75 w",
    104: "S 0,8 34,18 32,56 18,78 0,92 a;D M30,66 C26,38 44,26 70,28 C72,54 58,70 36,66 Z b;L 28,74 58,42 k",
    105: "S 0,8 34,18 32,56 18,78 0,92 a;S 0,20 5,22 5,78 0,84 b;P! 2,30 22,30 22,22 37,36 22,50 22,42 2,42 w",
    106: "P 10,14 24,14 24,24 38,24 38,14 62,14 62,24 76,24 76,14 90,14 88,60 72,80 50,96 28,80 12,60 a;P 24,36 76,36 74,56 62,72 50,82 38,72 26,56 b;S 0,44 9,50 9,70 0,78 k",
    # Utility items: signs
    200: "D M50,2 C58,24 82,36 80,62 C78,84 64,96 50,96 C36,96 22,84 20,62 C20,50 28,44 32,34 C36,42 40,42 42,38 C46,28 44,14 50,2 Z a;D M50,42 C56,56 66,62 64,76 C62,88 56,92 50,92 C44,92 36,86 36,74 C36,64 46,56 50,42 Z b",
    201: "P 50,2 58,26 78,12 70,34 98,38 74,50 92,72 68,66 64,94 50,74 36,94 32,66 8,72 26,50 2,38 30,34 22,12 42,26 a;P 56,24 36,54 48,54 42,78 66,44 53,44 w",
    202: "S 0,10 10,24 12,44 30,66 30,76 0,82 w;C! 41 42 5 a;P 34,86 66,86 60,96 40,96 a;L! 80,20 92,12 a;L! 84,36 96,36 a;L 43,60 50,56 57,60 k",
    203: "C 50 50 45 w;P 38,16 62,16 62,38 84,38 84,62 62,62 62,84 38,84 38,62 16,62 16,38 38,38 a",
    204: "D M50,4 A46,46 0 1 1 4,50 L18,50 A32,32 0 1 0 50,18 Z a;P 52,-2 52,24 30,11 a;S 0,28 8,44 18,66 0,58 w",
    205: "D M4,50 A46,46 0 0 1 96,50 L78,56 A28,28 0 0 0 22,56 Z a;D M17,40 A36,36 0 0 1 60,18 L60,25 A28,28 0 0 0 25,44 Z b;P 50,54 70,94 50,84 30,94 w",
    206: "S 0,50 18,56 17,76 0,94 a;D M20,46 A34,34 0 0 1 80,46 L72,50 A24,24 0 0 0 28,50 Z b;D M6,28 A54,54 0 0 1 94,28 L86,36 A44,44 0 0 0 14,36 Z b",
    207: "P 8,20 92,20 92,80 8,80 m;P 16,28 84,28 84,72 16,72 a;P 40,28 54,28 38,72 24,72 b;C! 22 34 4 k;C! 22 66 4 k;L 60,40 70,54 63,58 70,66 k",
    208: "P! 24,22 44,28 43,52 24,72 5,52 4,28 a;R 34 40 32 12 w;C! 35 46 8 w;C! 35 46 3 k",
    209: "C 50 50 46 b;C 50 50 37 a;L 64,60 76,58 80,44 w;D M24,62 C26,36 46,26 60,36 C72,46 70,62 58,62 Z w;C 48 50 6 k;R 18 62 62 8 w",
    210: "R 24 18 52 76 k;R 38 6 24 12 k;R 31 26 38 60 a;P 56,22 34,54 47,54 42,82 68,46 54,46 w",
    211: "R 8 24 78 52 k;R 86 40 10 20 k;R 15 31 18 38 a;R 37 31 18 38 a;R 59 31 18 38 b",
    212: "P! 4,50 24,26 24,40 42,40 42,60 24,60 24,74 a;P 50,4 74,24 60,24 60,42 40,42 40,24 26,24 a;P 50,96 74,76 60,76 60,58 40,58 40,76 26,76 a;C 50 50 14 b",
    213: "P! 21,22 31,34 31,66 11,66 11,34 a;S 0,2 13,16 13,56 0,58 a;R! 10 62 22 12 k;R! 10 78 22 8 b;R 36 52 28 12 k;R 36 70 28 8 b",
    214: "D M4,60 L18,42 L32,60 L24,60 C28,74 38,80 50,80 C62,80 72,74 76,60 L68,60 L82,42 L96,60 L90,60 C86,84 68,96 50,96 C32,96 14,84 10,60 Z a;R 42 26 16 60 a;R 26 34 48 12 a;C 50 16 13 a;C 50 16 5 k",
    215: "C! 30 60 22 m;C 50 38 26 w;C! 30 50 15 w;R 14 66 72 16 m;C! 44 43 4 k;L! 24,92 44,92 m",
    216: "P! 34,60 10,92 28,94 44,72 k;R 40 2 20 36 m;R 36 2 28 10 k;C 50 48 24 m;C 50 48 12 a;C 45 44 4 b",
    217: "R 20 44 60 46 a;R 44 44 12 46 w;R 20 60 60 10 w;P! 46,34 14,24 8,12 34,8 48,22 m;C 50 26 12 k;C 50 26 5 b;L! 40,38 30,44 k",
    219: "S 0,4 44,14 40,62 24,84 0,98 k;P 14,20 46,12 46,90 28,78 16,58 m;P 54,12 86,20 84,58 72,78 54,90 m;P 14,32 46,48 46,62 16,46 a;P 54,52 85,64 78,78 54,66 a;C 50 50 10 b",
    # Engines: short and fat, and the flame tells what they do
    300: "S 0,64 18,64 14,80 0,94 b;S 0,6 22,10 26,40 16,50 24,62 0,62 m;R 28 22 44 10 a",
    301: "P! 66,30 84,52 66,48 a;S 0,60 14,60 10,80 4,98 0,100 b;S 0,0 16,14 18,44 12,50 18,58 0,58 m;R 34 22 32 8 a",
    302: "S 0,68 36,68 24,82 12,78 0,90 b;S 0,10 40,14 44,44 28,52 40,66 0,66 m;R 8 26 84 12 a;C! 20 20 3 k",
    303: "D M50,8 A34,34 0 1 1 16,42 L28,42 A22,22 0 1 0 50,20 Z a;P 52,-2 52,28 32,13 a;C 50 42 13 m;S 0,80 12,80 8,90 0,98 b",
    304: "S 0,64 16,64 10,80 0,90 b;R! 8 18 12 30 a;S 0,6 30,12 30,52 18,62 0,62 m;P 56,10 34,38 47,38 42,58 66,30 53,30 b",
    305: "S 0,70 32,70 26,86 14,84 0,100 b;S 0,2 34,8 44,28 42,52 26,56 36,68 0,68 k;R 10 22 80 10 a;C 50 43 11 b;R! 14 38 12 14 m",
    310: "P! 66,36 80,54 66,52 a;S 0,64 12,64 0,88 b;S 0,16 14,22 16,46 10,52 16,62 0,62 m;C 50 36 7 a",
    311: "P! 70,64 82,64 76,88 b;S 0,62 13,62 8,82 0,100 b;S 0,0 12,20 14,48 10,52 15,60 0,60 m;P! 62,14 82,54 82,62 64,54 a",
    312: "S 0,32 16,32 0,4 b;S 0,64 16,64 0,94 b;S 0,34 22,36 22,60 0,62 m;R 28 43 44 10 a;P! 74,48 94,38 94,58 a",
    313: "D M22,92 C10,50 34,8 86,4 C92,40 70,78 34,78 Z w;L 20,96 70,26 k;L 44,62 64,62 k;L 54,48 76,46 k;L 40,66 40,44 k;L 52,50 52,28 k;C 24 88 8 a",
    314: "S 0,6 24,12 24,40 32,48 32,58 0,58 m;R 30 16 40 7 a;R 30 28 40 7 a;C 50 70 7 b;C! 30 70 6 b;C! 40 84 5 b;C 50 95 3.5 b",
    315: "C 50 70 24 a;D M30,56 C24,30 12,16 4,4 C24,10 34,18 44,28 C46,16 48,8 50,0 C54,10 58,20 58,28 C70,16 82,10 96,4 C84,20 76,36 70,56 Z a;C 50 70 15 b;C 50 70 7 w",
}

# =========================
# DRAWING
# =========================

# Pixels for one square, and how much finer it is drawn before it is made smaller
CELL = 216
FINE = 2
COLUMNS = 10

SIZE = CELL * FINE
UNIT = SIZE / 108

# Pencil, ink and light color of each group
KINDS = [((77, 111, 168), (157, 184, 232), (219, 231, 255)), ((106, 79, 196), (164, 140, 255), (226, 216, 255)),
         ((201, 104, 42), (255, 154, 69), (255, 217, 160)), ((47, 143, 82), (79, 217, 124), (200, 255, 214))]
GROUPS = {"shield": ((43, 104, 184), (74, 156, 255), (191, 224, 255)),
          "utility": ((23, 131, 127), (53, 208, 196), (196, 255, 246)),
          "engine": ((194, 63, 120), (255, 127, 178), (255, 217, 168))}

PAPER, GRID, GRAPHITE, SOFT = (247, 247, 244), (226, 231, 237), (51, 54, 61), (128, 133, 143)
PLUM, INK, RIM = (75, 59, 120), (21, 18, 31), (246, 241, 228)


def curve(text):
    """The points of a path with M, L, C, A and Z."""
    points, at = [], (0, 0)
    for op, body in re.findall(r"([MLCAZ])([^MLCAZ]*)", text):
        n = [float(x) for x in re.findall(r"-?[\d.]+", body)]
        if op in "ML":
            points += list(zip(n[::2], n[1::2]))
        elif op == "C":
            for i in range(0, len(n), 6):
                a, b, c, d = at, n[i:i + 2], n[i + 2:i + 4], n[i + 4:i + 6]
                for step in range(1, 13):
                    t = step / 12
                    points.append(tuple((1 - t) ** 3 * a[j] + 3 * (1 - t) ** 2 * t * b[j] + 3 * (1 - t) * t * t * c[j] + t ** 3 * d[j]
                                        for j in (0, 1)))
                at = tuple(d)
        elif op == "A":
            for i in range(0, len(n), 7):
                points += arc(at, *n[i:i + 2], n[i + 3], n[i + 4], tuple(n[i + 5:i + 7]))
                at = tuple(n[i + 5:i + 7])
        if points:
            at = points[-1]
    return points


def arc(a, rx, ry, large, sweep, b):
    x, y = (a[0] - b[0]) / 2, (a[1] - b[1]) / 2
    big = x * x / rx / rx + y * y / ry / ry
    if big > 1:
        rx, ry = rx * big ** 0.5, ry * big ** 0.5
    under = rx * rx * y * y + ry * ry * x * x
    factor = max((rx * rx * ry * ry - under) / under, 0) ** 0.5 * (-1 if large == sweep else 1)
    cx, cy = factor * rx * y / ry, -factor * ry * x / rx
    start = math.atan2((y - cy) / ry, (x - cx) / rx)
    end = math.atan2((-y - cy) / ry, (-x - cx) / rx)
    if sweep and end < start:
        end += math.tau
    if not sweep and end > start:
        end -= math.tau
    mx, my = cx + (a[0] + b[0]) / 2, cy + (a[1] + b[1]) / 2
    return [(mx + rx * math.cos(start + (end - start) * i / 20), my + ry * math.sin(start + (end - start) * i / 20))
            for i in range(1, 21)]


def read(text, base):
    """Every shape as its points, whether it is open, and its color."""
    shapes = []
    for part in text.replace("@", base).split(";"):
        op, *words, color = part.split()
        is_open = op[0] == "L"
        if op[0] == "R":
            x, y, w, h = map(float, words)
            points = [(x, y), (x + w, y), (x + w, y + h), (x, y + h)]
        elif op[0] == "C":
            x, y, r = map(float, words)
            points = [(x + r * math.cos(i * math.tau / 36), y + r * math.sin(i * math.tau / 36)) for i in range(36)]
        elif op[0] == "D":
            is_open = "Z" not in part
            points = curve(" ".join(words))
        else:
            points = [tuple(map(float, word.split(","))) for word in words]
            if op[0] == "S":
                points = [(50 + x, y) for x, y in points] + [(50 - x, y) for x, y in points[::-1]]
        # No point twice, because a line without a length has no direction
        points = [p for i, p in enumerate(points) if i == 0 or math.dist(p, points[i - 1]) > 0.01]
        shapes.append((points, is_open, color))
        if "!" in op:
            shapes.append(([(100 - x, y) for x, y in points], is_open, color))
    return shapes


class Sheet:
    def __init__(self, color):
        self.colors = [color]
        self.rows = [bytearray(SIZE) for _ in range(SIZE)]

    def index(self, color):
        if color not in self.colors:
            self.colors.append(color)
        return self.colors.index(color)

    def spans(self, points):
        points = [((x + 4) * UNIT, (y + 4) * UNIT) for x, y in points]
        edges = list(zip(points, points[1:] + points[:1]))
        for y in range(max(int(min(p[1] for p in points)), 0), min(int(max(p[1] for p in points)) + 1, SIZE)):
            at, cuts = y + 0.5, []
            for (x1, y1), (x2, y2) in edges:
                if (y1 <= at) != (y2 <= at):
                    cuts.append(x1 + (at - y1) * (x2 - x1) / (y2 - y1))
            cuts.sort()
            for a, b in zip(cuts[::2], cuts[1::2]):
                a, b = max(round(a), 0), min(round(b), SIZE)
                if b > a:
                    yield y, a, b

    def fill(self, points, color, start=0):
        color, start = self.index(color), int((start + 4) * UNIT)
        for y, a, b in self.spans(points):
            a = max(a, start)
            if b > a:
                self.rows[y][a:b] = bytes([color]) * (b - a)

    def hatch(self, points, color, gap, width, angle, shift):
        """Pencil strokes next to each other that are never quite straight."""
        color = self.index(color)
        cos, sin = math.cos(angle) / UNIT, math.sin(angle) / UNIT
        for y, a, b in self.spans(points):
            row = self.rows[y]
            for x in range(a, b):
                along = x * sin - y * cos
                if (x * cos + y * sin + 0.35 * math.sin(along * 0.35 + shift) + shift) % gap < width + 0.15 * math.sin(along * 0.9 + shift * 3):
                    row[x] = color

    def stroke(self, points, width, color, is_open):
        half = width / 2
        for a, b in zip(points, points[1:] if is_open else points[1:] + points[:1]):
            length = math.dist(a, b)
            if length > 0:
                nx, ny = (a[1] - b[1]) / length * half, (b[0] - a[0]) / length * half
                self.fill([(a[0] + nx, a[1] + ny), (b[0] + nx, b[1] + ny), (b[0] - nx, b[1] - ny), (a[0] - nx, a[1] - ny)], color)
        for x, y in points:
            self.fill([(x + half * math.cos(i * 0.6283), y + half * math.sin(i * 0.6283)) for i in range(10)], color)

    def finish(self):
        """Smaller by FINE, which makes the edges smooth."""
        mixed, done = {}, []
        for y in range(0, SIZE, FINE):
            one, two, row = self.rows[y], self.rows[y + 1], bytearray()
            for four in zip(one[::2], one[1::2], two[::2], two[1::2]):
                if four not in mixed:
                    mixed[four] = bytes(sum(self.colors[i][j] for i in four) // 4 for j in range(3))
                row += mixed[four]
            done.append(bytes(row))
        return done


def pencil(sheet, points, width, color, is_open, rng):
    """Drawn twice, and not exactly in the same place."""
    for _ in range(2):
        line = []
        for a, b in zip(points, points[1:] if is_open else points[1:] + points[:1]):
            steps = max(round(math.dist(a, b) / 12), 1)
            line += [(a[0] + (b[0] - a[0]) * i / steps + rng.uniform(-0.4, 0.4), a[1] + (b[1] - a[1]) * i / steps + rng.uniform(-0.4, 0.4))
                     for i in range(steps)]
        # Goes a bit too far at the end, like a quick hand
        line.append(points[-1] if is_open else line[0])
        sheet.stroke(line, width, color, True)


def draw_workshop(item):
    sheet, rng, main = Sheet(PAPER), random.Random(item["id"]), item["colors"][0]
    for i in range(0, 108, 9):
        sheet.fill([(i - 4, -4), (i - 3.6, -4), (i - 3.6, 104), (i - 4, 104)], GRID)
        sheet.fill([(-4, i - 4), (104, i - 4), (104, i - 3.6), (-4, i - 3.6)], GRID)
    for points, is_open, color in read(WORKSHOP[item["id"]], WORKSHOP_BASE):
        if not is_open and color != "n":
            sheet.fill(points, (255, 246, 201) if color == "b" else (253, 253, 251))
        shift = rng.uniform(0, 9)
        if is_open:
            pencil(sheet, points, 1.5 if color in "ab" else 0.8, main if color in "ab" else SOFT if color == "w" else GRAPHITE, True, rng)
            continue
        if color == "k":
            sheet.hatch(points, GRAPHITE, 1.9, 1.25, 0.8, shift)
        elif color == "m":
            sheet.hatch(points, SOFT, 2.7, 0.75, 0.8, shift)
        elif color == "a":
            sheet.hatch(points, main, 2.1, 1.35, 0.6, shift)
        pencil(sheet, points, 0.75, GRAPHITE, False, rng)
    return sheet.finish()


def draw_comic(item):
    sheet, (_, main, light) = Sheet(PLUM), item["colors"]
    fills = {"k": (57, 64, 90), "m": (142, 155, 184), "w": (243, 246, 255), "a": main, "b": light}
    shapes = read(COMIC[item["id"]], COMIC_BASE)
    for points, is_open, _ in shapes:
        if not is_open:
            sheet.fill(points, RIM)
        sheet.stroke(points, 8.5, RIM, is_open)
    for points, is_open, color in shapes:
        if is_open:
            sheet.stroke(points, 3 if color == "k" else 6.2, INK, True)
            if color != "k":
                sheet.stroke(points, 3, fills[color], True)
            continue
        fill = fills[color]
        sheet.fill(points, fill)
        # The light comes from the left
        sheet.fill(points, tuple(int(part * 0.8) for part in fill), 56)
        sheet.stroke(points, 3, INK, False)
    return sheet.finish()


def draw(job):
    style, item = job
    return draw_workshop(item) if style == "workshop" else draw_comic(item)


# =========================
# WHAT IS IN THE GAME
# =========================


def read_items():
    items = []
    for name in ("WeaponDatabase", "ItemDatabase"):
        with open(os.path.join(GAME, "data", name + ".tres"), encoding="utf8") as file:
            text = file.read()
        paths = {key: path for path, key in re.findall(r'\[ext_resource [^\]]*path="([^"]+)" id="([^"]+)"', text)}
        for block in text.split("[sub_resource")[1:]:
            values = dict(re.findall(r"^(\w+) = (.*)$", block, re.M))
            if "ItemName" not in values:
                continue
            number = int(values.get("ItemId", 0))
            group = "weapon" if name == "WeaponDatabase" else {1: "shield", 2: "utility", 3: "engine"}[number // 100]
            icon = next(paths[key] for key in re.findall(r'ExtResource\("([^"]+)"\)', block) if paths[key].endswith(".png"))
            kind = int(values.get("Kind", 0)) if group == "weapon" else 0
            items.append({
                "id": number, "name": values["ItemName"].strip('"'), "group": group, "kind": kind,
                "slot": int(values.get("SlotType", 0)) if group == "weapon" else 0,
                "text": values.get("Description", '""').strip('"'),
                "icon": icon.replace("res://", ""),
                "colors": KINDS[kind] if group == "weapon" else GROUPS[group]})
    return items


def save(path, width, rows):
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    with open(path, "wb") as file:
        file.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, len(rows), 8, 2, 0, 0, 0))
                   + chunk(b"IDAT", zlib.compress(b"".join(b"\0" + row for row in rows), 9)) + chunk(b"IEND", b""))


if __name__ == "__main__":
    items = read_items()
    missing = [item["name"] for item in items if item["id"] not in WORKSHOP or item["id"] not in COMIC]
    print(len(items), "items, without a sketch:", missing or "none")
    os.makedirs(OUT, exist_ok=True)

    with Pool(8) as pool:
        for style, back in (("workshop", PAPER), ("comic", PLUM)):
            cells = pool.map(draw, [(style, item) for item in items])
            rows = []
            for start in range(0, len(cells), COLUMNS):
                line = cells[start:start + COLUMNS]
                line += [[bytes(back) * CELL] * CELL] * (COLUMNS - len(line))
                rows += [b"".join(cell[y] for cell in line) for y in range(CELL)]
            save(os.path.join(OUT, style + ".png"), CELL * COLUMNS, rows)
            print(style, "done")

    with open(os.path.join(OUT, "items.json"), "w", encoding="utf8", newline="\n") as file:
        json.dump([{key: item[key] for key in ("id", "name", "group", "kind", "slot", "text")} for item in items], file, indent=0)
