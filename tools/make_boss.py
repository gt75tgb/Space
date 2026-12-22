"""Draws the Capital ship and its parts. Needs nothing but Python.

Run it again after changing something here: python tools/make_boss.py
The places of the parts are the same as in data/EncounterDatabase.tres, where y is
1950 less than here.
"""

import math
import os
import random
import struct
import zlib

SPRITES = os.path.join(os.path.dirname(__file__), "..", "sprites")

WIDTH, HEIGHT = 4800, 1200
MIDDLE = WIDTH // 2

# Index 0 is transparent. The others are from dark to light, then the lights.
COLORS = [
    (0, 0, 0, 0),
    (18, 14, 18), (30, 25, 30), (41, 35, 40), (54, 46, 50), (69, 58, 59),
    (90, 75, 69), (116, 97, 84), (150, 126, 104),
    (84, 16, 18), (138, 27, 26), (186, 42, 33), (255, 96, 62), (255, 170, 90),
    (255, 226, 160), (214, 160, 48), (40, 70, 110), (74, 140, 210),
    (170, 220, 255), (120, 30, 90), (214, 70, 160), (255, 190, 240),
    (8, 7, 10),
]
BLACK, D1, D2, D3, D4, L1, L2, L3 = range(1, 9)
R1, R2, R3, HOT, WARM, PALE, GOLD, B1, B2, B3, M1, M2, M3, HOLE = range(9, 23)


class Canvas:
    def __init__(self, width, height):
        self.w, self.h = width, height
        self.rows = [bytearray(width) for _ in range(height)]

    def span(self, y, left, right, color):
        left, right = max(int(left), 0), min(int(right), self.w)
        if 0 <= y < self.h and right > left:
            self.rows[y][left:right] = bytes([color]) * (right - left)

    def rect(self, x, y, w, h, color):
        for row in range(int(y), int(y + h)):
            self.span(row, x, x + w, color)

    def poly(self, points, color):
        top = max(int(min(y for _, y in points)), 0)
        bottom = min(int(max(y for _, y in points)) + 1, self.h)
        edges = list(zip(points, points[1:] + points[:1]))
        for y in range(top, bottom):
            at, cuts = y + 0.5, []
            for (x1, y1), (x2, y2) in edges:
                if (y1 <= at) != (y2 <= at):
                    cuts.append(x1 + (at - y1) * (x2 - x1) / (y2 - y1))
            cuts.sort()
            for left, right in zip(cuts[::2], cuts[1::2]):
                self.span(y, round(left), round(right), color)

    def line(self, a, b, width, color):
        dx, dy = b[0] - a[0], b[1] - a[1]
        length = math.hypot(dx, dy) or 1
        nx, ny = -dy / length * width / 2, dx / length * width / 2
        ex, ey = dx / length * width / 2, dy / length * width / 2
        self.poly([(a[0] + nx - ex, a[1] + ny - ey), (b[0] + nx + ex, b[1] + ny + ey),
                   (b[0] - nx + ex, b[1] - ny + ey), (a[0] - nx - ex, a[1] - ny - ey)], color)

    def circle(self, x, y, radius, color):
        for row in range(int(y - radius), int(y + radius) + 1):
            half = radius * radius - (row + 0.5 - y) ** 2
            if half > 0:
                self.span(row, round(x - half ** 0.5), round(x + half ** 0.5), color)

    def ngon(self, x, y, radius, sides, color, turn=0.0):
        self.poly([(x + radius * math.cos(turn + i * math.tau / sides),
                    y + radius * math.sin(turn + i * math.tau / sides)) for i in range(sides)], color)

    def paste(self, other, x, y):
        for row in range(other.h):
            if not 0 <= y + row < self.h:
                continue
            target, source = self.rows[y + row], other.rows[row]
            for column, color in enumerate(source):
                if color and 0 <= x + column < self.w:
                    target[x + column] = color

    def flipped(self, upside=False):
        copy = Canvas(self.w, self.h)
        copy.rows = [bytearray(row if upside else row[::-1]) for row in self.rows]
        if upside:
            copy.rows.reverse()
        return copy

    def save(self, name):
        def chunk(kind, data):
            body = kind + data
            return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body))

        palette = b"".join(bytes(color[:3]) for color in COLORS)
        raw = b"".join(b"\0" + bytes(row) for row in self.rows)
        with open(os.path.join(SPRITES, name + ".png"), "wb") as file:
            file.write(b"\x89PNG\r\n\x1a\n"
                       + chunk(b"IHDR", struct.pack(">IIBBBBB", self.w, self.h, 8, 3, 0, 0, 0))
                       + chunk(b"PLTE", palette) + chunk(b"tRNS", b"\0")
                       + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))
        print(name, self.w, "x", self.h)


def plate(c, points, fill, light=None, dark=None, outline=4):
    """An armor plate: outline, lit edges on top, shadow below."""
    c.poly(points, fill)
    ring = list(zip(points, points[1:] + points[:1]))
    area = sum(x1 * y2 - x2 * y1 for (x1, y1), (x2, y2) in ring)
    for a, b in ring:
        # Which way is out decides if the light reaches this edge
        out_y = -(b[0] - a[0]) if area > 0 else b[0] - a[0]
        color = light if out_y < 0 else dark
        if color is not None and abs(b[0] - a[0]) > 6:
            move = outline + 2 if out_y < 0 else -outline - 2
            c.line((a[0], a[1] + move), (b[0], b[1] + move), 5, color)
    for a, b in ring:
        c.line(a, b, outline, BLACK)


def block(x, y, w, h, cut):
    """A box without corners."""
    return [(x + cut, y), (x + w - cut, y), (x + w, y + cut), (x + w, y + h - cut),
            (x + w - cut, y + h), (x + cut, y + h), (x, y + h - cut), (x, y + cut)]


# =========================
# THE HULL
# =========================

# The lower edge for the right half: how far from the middle, and how far down.
# The same numbers are the collision shape in CapitalShipEncounter.tscn.
EDGE = [(0, 1120), (290, 1120), (312, 1185), (392, 1185), (440, 1095), (620, 1095),
        (662, 1135), (900, 1135), (945, 1062), (1000, 1042), (1220, 1042), (1272, 1100),
        (1560, 1122), (1625, 1062), (1700, 1040), (1920, 1050), (2060, 965), (2240, 930),
        (2400, 850)]

# How far from the middle, and how far down
# SIEGE is its bed, the gun turns around a point 85 above that.
GENERATOR, TURRET_A, SIEGE, TURRET_B, TURRET_C = (530, 1010), (780, 1070), (1110, 985), (1420, 1050), (1810, 980)
TRENCHES = {1: 800, 2: 770, 3: 740}
HANGAR_HALF = 270


def half_hull():
    """The right half. The left one is its mirror image."""
    c = Canvas(MIDDLE, HEIGHT)
    rng = random.Random(77)

    def edge_at(x):
        for (x1, y1), (x2, y2) in zip(EDGE, EDGE[1:]):
            if x1 <= x <= x2:
                return y1 + (y2 - y1) * (x - x1) / max(x2 - x1, 1)
        return EDGE[-1][1]

    def rim(up, color):
        c.poly([(0, 0)] + [(x, y - up) for x, y in EDGE] + [(MIDDLE, 0)], color)

    rim(0, BLACK)
    rim(6, D2)
    rim(12, L1)
    rim(20, D4)
    rim(34, BLACK)
    rim(38, D2)

    # The deck behind the edge gets darker toward the top, where it ends in
    # shadow
    for y, color in ((0, D1), (330, D2), (620, D3)):
        c.rect(0, y, MIDDLE, (330 if y == 0 else 290 if y == 330 else 150), color)

    # Long plates in rows, each row moved against the one before
    for row, (top, height, shades) in enumerate((
            (-40, 190, (D1, D2)), (160, 160, (D2, D1)), (330, 150, (D2, D3)), (490, 130, (D3, D2, D3)),
            (628, 84, (D3, D4)))):
        x = -60 - row * 70
        while x < MIDDLE:
            width = rng.choice((230, 300, 360, 430))
            shade = rng.choice(shades)
            plate(c, block(x, top, width - 8, height - 8, 18), shade, min(shade + 1, D4), max(shade - 1, 1), 3)
            if rng.random() < 0.5:
                inner = block(x + 34, top + 30, width - 76, height - 68, 10)
                plate(c, inner, max(shade - 1, D1), None, shade + 1, 2)
            x += width

    # Trenches for the cables, see CapitalHull.cs
    c.rect(HANGAR_HALF, 716, 1620, 108, BLACK)
    c.rect(HANGAR_HALF, 722, 1612, 96, D1)
    for x in range(HANGAR_HALF + 60, 1880, 90):
        c.rect(x, 722, 14, 96, D3)
        c.rect(x, 722, 4, 96, D4)
    for (x, y), stage in ((GENERATOR, 2), (TURRET_A, 1), (SIEGE, 3), (TURRET_B, 1), (TURRET_C, 1)):
        c.rect(x - 20, TRENCHES[stage], 40, y - TRENCHES[stage], BLACK)
        c.rect(x - 15, TRENCHES[stage], 30, y - TRENCHES[stage], D1)

    # The heavy armor in front, between the parts
    for left, right, shade in ((440, 662, D3), (662, 925, L1), (960, 1250, D3), (1262, 1600, L1),
                               (1640, 1975, D4), (2000, 2220, D3)):
        top, steps = 838, 14
        points = [(left + 10, top + 24), (left + 34, top), (right - 34, top), (right - 10, top + 24)]
        points += [(right - 10 - (right - left - 20) * i / steps,
                    edge_at(right - 10 - (right - left - 20) * i / steps) - 46) for i in range(steps + 1)]
        plate(c, points, shade, min(shade + 2, L3), max(shade - 1, D1), 5)
        for x in range(left + 40, right - 30, 46):
            c.rect(x, top + 14, 8, 8, D1)

    # Beds of the parts
    for x, y, radius in ((*GENERATOR, 88), (*TURRET_A, 92), (*TURRET_B, 92), (*TURRET_C, 92)):
        c.ngon(x, y, radius + 8, 8, BLACK, math.pi / 8)
        c.ngon(x, y, radius, 8, D2, math.pi / 8)
        c.ngon(x, y, radius - 12, 8, D1, math.pi / 8)
    plate(c, block(SIEGE[0] - 118, SIEGE[1] - 150, 236, 214, 30), D1, D3, D4, 6)

    # Red war paint, worn off in places
    for left, width in ((700, 60), (1300, 90), (1410, 24), (1690, 60)):
        c.poly([(left, 852), (left + width, 852), (left + width - 46, 960), (left - 46, 960)], R1)
        c.poly([(left + 6, 856), (left + width - 8, 856), (left + width - 46, 940), (left - 30, 940)], R2)
    for _ in range(90):
        x, y = rng.randrange(660, 1760), rng.randrange(852, 962)
        c.rect(x, y, rng.randrange(4, 22), rng.randrange(3, 8), rng.choice((D4, L1)))

    # Vents, hatches and pipes
    for _ in range(58):
        x, y = rng.randrange(290, 2330), rng.randrange(20, 690)
        kind = rng.random()
        if kind < 0.4:
            w, h = rng.choice(((90, 34), (60, 46), (130, 28)))
            plate(c, block(x, y, w, h, 5), D1, D3, None, 3)
            for slit in range(x + 10, x + w - 10, 12):
                c.rect(slit, y + 8, 5, h - 16, BLACK)
        elif kind < 0.75:
            size = rng.choice((36, 48))
            plate(c, block(x, y, size, size, 8), D4, L1, D2, 3)
            c.rect(x + size // 2 - 4, y + size // 2 - 4, 8, 8, D1)
        else:
            length = rng.randrange(90, 260)
            for offset in (0, 14):
                c.rect(x, y + offset, length, 9, BLACK)
                c.rect(x, y + offset + 1, length, 4, L1)

    # Scars from older battles
    for x, y, size in ((1010, 560, 42), (1890, 420, 58), (640, 250, 36), (2130, 800, 46)):
        for i in range(9):
            angle = i * math.tau / 9 + rng.random()
            c.line((x, y), (x + math.cos(angle) * size * rng.uniform(0.8, 1.9),
                            y + math.sin(angle) * size * rng.uniform(0.6, 1.2)), 7, BLACK)
        c.ngon(x, y, size * 0.7, 7, BLACK, 0.3)
        c.ngon(x, y, size * 0.45, 6, R1, 0.9)

    # The bridge towers over the middle
    plate(c, [(0, -20), (560, -20), (520, 250), (400, 430), (HANGAR_HALF + 8, 600), (HANGAR_HALF + 8, 660), (0, 660)],
          D4, L2, D2, 6)
    plate(c, [(0, -20), (420, -20), (390, 200), (290, 340), (0, 380)], L1, L2, D3, 5)
    plate(c, [(0, -20), (250, -20), (230, 110), (170, 190), (0, 215)], L2, L3, D4, 5)
    c.poly([(0, 128), (176, 128), (150, 160), (0, 172)], BLACK)
    for x in (300, 345, 390):
        c.poly([(x, 380 - (x - 300) // 2), (x + 26, 366 - (x - 300) // 2), (x + 26, 470 - (x - 300)), (x, 488 - (x - 300))], R2)

    # The jaw beside the hangar
    plate(c, [(HANGAR_HALF + 6, 660), (430, 700), (450, 1040), (400, 1150), (388, 1172), (318, 1172), (300, 1120),
              (HANGAR_HALF + 6, 1060)], D4, L2, D2, 6)
    plate(c, [(HANGAR_HALF + 34, 860), (392, 890), (404, 1030), (372, 1110), (330, 1110), (HANGAR_HALF + 34, 1040)],
          L1, L3, D3, 4)
    for i in range(5):
        y = 900 + i * 44
        c.poly([(312, y), (352, y - 16), (352, y + 6), (312, y + 22)], GOLD)
        c.poly([(352, y - 16), (384, y - 6), (384, y + 16), (352, y + 6)], BLACK)

    # What is inside of the hangar
    c.rect(0, 655, HANGAR_HALF, 455, HOLE)
    c.poly([(0, 1060), (HANGAR_HALF, 1060), (290, 1116), (0, 1116)], D1)
    for y in range(690, 1060, 60):
        c.rect(0, y, HANGAR_HALF, 5, D1)
        c.rect(HANGAR_HALF - 44, y + 12, 30, 20, R1)
    return c


def hull():
    right = half_hull()
    left = right.flipped()
    whole = Canvas(WIDTH, HEIGHT)
    whole.rows = [a + b for a, b in zip(left.rows, right.rows)]
    return whole


def lights():
    """Windows and lamps, half as big because they glow anyway."""
    c = Canvas(WIDTH // 2, HEIGHT // 2)
    rng = random.Random(5)

    def both(x, y, w, h, color):
        for left in (MIDDLE + x, MIDDLE - x - w):
            c.rect(left // 2, y // 2, w // 2, h // 2, color)

    for y, start, end in ((66, 620, 2300), (236, 660, 2260), (404, 560, 2320), (556, 420, 2300), (676, 460, 1900)):
        x = start
        while x < end:
            for _ in range(rng.randrange(3, 9)):
                if rng.random() < 0.8:
                    both(x, y, 8, 8, WARM if rng.random() < 0.8 else PALE)
                x += 18
            x += rng.randrange(60, 200)

    # The bridge
    for x in range(4, 150, 22):
        both(x, 138, 14, 16, PALE)
    for x, y in ((250, 250), (350, 60), (480, 80), (430, 330), (320, 560)):
        both(x, y, 12, 12, HOT)

    # Along the lower edge
    for x, y in EDGE[4:-1]:
        both(x - 8, y - 34, 16, 10, HOT)
    return c


def hangar_roof():
    """Lies over the ships that fly out, and the core sits on it."""
    c = Canvas(HANGAR_HALF * 2, 470)
    w = c.w
    plate(c, [(4, 4), (w - 4, 4), (w - 4, 400), (w - 60, 440), (60, 440), (4, 400)], D4, L2, D2, 6)
    plate(c, [(40, 30), (w - 40, 30), (w - 60, 190), (w - 120, 240), (120, 240), (60, 190)], D3, L1, D1, 4)
    for side in (1, -1):
        def x(value):
            return w / 2 + side * value
        for offset in (70, 108, 146):
            c.poly([(x(offset), 48), (x(offset + 20), 48), (x(offset + 20), 170), (x(offset), 190)], BLACK)
            c.poly([(x(offset + 4), 54), (x(offset + 10), 54), (x(offset + 10), 166), (x(offset + 4), 174)], L1)
        c.poly([(x(196), 250), (x(240), 230), (x(240), 380), (x(196), 400)], R1)
        c.poly([(x(202), 258), (x(234), 242), (x(234), 372), (x(202), 390)], R2)
    # Stripes along the lip
    for left in range(56, w - 60, 44):
        c.poly([(left, 418), (left + 22, 418), (left + 10, 438), (left - 12, 438)], GOLD)
    c.line((60, 414), (w - 60, 414), 4, BLACK)
    # The bed of the core
    c.ngon(w / 2, 310, 122, 8, BLACK, math.pi / 8)
    c.ngon(w / 2, 310, 114, 8, L1, math.pi / 8)
    c.ngon(w / 2, 310, 102, 8, D1, math.pi / 8)
    return c


# =========================
# THE PARTS
# =========================

def core():
    c = Canvas(212, 212)
    m = 106
    c.ngon(m, m, 104, 8, BLACK, math.pi / 8)
    c.ngon(m, m, 98, 8, D4, math.pi / 8)
    c.ngon(m, m, 88, 8, D2, math.pi / 8)
    # Six barrels for its spinning attack
    for i in range(6):
        angle = i * math.tau / 6 - math.pi / 2
        out = (m + math.cos(angle) * 98, m + math.sin(angle) * 98)
        c.line((m, m), out, 30, BLACK)
        c.line((m, m), (m + math.cos(angle) * 94, m + math.sin(angle) * 94), 20, L2)
        c.line((m + math.cos(angle) * 78, m + math.sin(angle) * 78), (m + math.cos(angle) * 93, m + math.sin(angle) * 93), 12, R3)
    for radius, color in ((66, BLACK), (61, R1), (52, R2), (42, R3), (31, HOT), (20, WARM), (10, PALE)):
        c.circle(m, m, radius, color)
    return c


def turret():
    c = Canvas(148, 148)
    m = 74
    c.ngon(m, m, 73, 8, BLACK, math.pi / 8)
    c.ngon(m, m, 67, 8, L1, math.pi / 8)
    c.ngon(m, m, 56, 8, D4, math.pi / 8)
    for i in range(8):
        angle = i * math.tau / 8
        c.circle(m + math.cos(angle) * 60, m + math.sin(angle) * 60, 4, BLACK)
    c.circle(m, m, 42, BLACK)
    c.circle(m, m, 37, D2)
    return c


def turret_gun():
    """Two barrels, drawn pointing up. Turns around the middle of its base."""
    c = Canvas(72, 132)
    for x in (12, 42):
        c.rect(x, 2, 18, 76, BLACK)
        c.rect(x + 4, 6, 10, 70, L2)
        c.rect(x + 4, 6, 4, 70, L3)
        c.rect(x + 1, 4, 16, 14, D2)
        c.rect(x + 4, 8, 10, 5, HOT)
    plate(c, [(14, 62), (58, 62), (68, 82), (64, 116), (50, 130), (22, 130), (8, 116), (4, 82)], L1, L3, D3, 4)
    c.circle(36, 96, 13, BLACK)
    c.circle(36, 96, 9, R3)
    c.circle(36, 96, 4, WARM)
    return c


def generator():
    c = Canvas(160, 160)
    m = 80
    c.ngon(m, m, 79, 8, BLACK, math.pi / 8)
    c.ngon(m, m, 73, 8, D4, math.pi / 8)
    c.circle(m, m, 58, BLACK)
    c.circle(m, m, 54, B1)
    for i in range(6):
        angle = i * math.tau / 6
        c.line((m, m), (m + math.cos(angle) * 52, m + math.sin(angle) * 52), 7, BLACK)
    c.circle(m, m, 34, BLACK)
    c.circle(m, m, 30, B2)
    c.circle(m, m, 18, B3)
    return c


def shutter():
    """Half of the armor over a generator, the left one."""
    c = Canvas(64, 124)
    plate(c, [(62, 2), (62, 122), (30, 122), (2, 88), (2, 36), (30, 2)], L1, L3, D3, 4)
    for y in (30, 54, 78):
        c.rect(22, y, 36, 12, BLACK)
        c.rect(22, y + 2, 36, 5, D4)
    for y in range(8, 116, 24):
        c.poly([(50, y), (60, y - 6), (60, y + 6), (50, y + 12)], GOLD)
    return c


def siege_gun():
    """Drawn pointing up. Turns around the middle of its picture."""
    c = Canvas(210, 440)
    m = 105
    plate(c, block(m - 34, 6, 68, 300, 8), D4, None, None, 5)
    c.rect(m - 22, 10, 44, 290, D1)
    c.rect(m - 14, 10, 28, 290, M1)
    c.rect(m - 6, 10, 12, 290, M2)
    for y in range(34, 250, 42):
        plate(c, block(m - 48, y, 96, 22, 5), L1, L3, D3, 3)
        c.rect(m - 8, y + 6, 16, 10, M3)
    plate(c, [(m - 52, 2), (m - 24, 2), (m - 24, 44), (m - 52, 34)], L2, L3, None, 4)
    plate(c, [(m + 24, 2), (m + 52, 2), (m + 52, 34), (m + 24, 44)], L2, L3, None, 4)
    plate(c, [(m - 62, 236), (m + 62, 236), (m + 94, 282), (m + 94, 366), (m + 58, 420), (m - 58, 420),
              (m - 94, 366), (m - 94, 282)], L1, L3, D2, 6)
    plate(c, block(m - 50, 262, 100, 128, 14), D3, None, L1, 4)
    for radius, color in ((34, BLACK), (30, M1), (22, M2), (11, M3)):
        c.circle(m, 322, radius, color)
    for side in (-1, 1):
        for y in (296, 320, 344):
            c.rect(m + side * 74 - 10, y, 20, 10, R3)
    return c


def preview(parts):
    """Everything in its place, to look at without starting the game."""
    c = parts["Capital_ship"]
    lamps = parts["Capital_lights"]
    for y, row in enumerate(lamps.rows):
        for x, color in enumerate(row):
            if color:
                c.rect(x * 2, y * 2, 2, 2, color)

    def put(name, x, y, upside=False):
        picture = parts[name].flipped(True) if upside else parts[name]
        c.paste(picture, round(MIDDLE + x - picture.w / 2), round(y - picture.h / 2))

    put("Capital_hangar", 0, 890)
    put("Capital_core", 0, 965)
    for side in (-1, 1):
        for x, y in (TURRET_A, TURRET_B, TURRET_C):
            put("Capital_turret", side * x, y)
            put("Capital_gun", side * x, y + 30, True)
        put("Capital_generator", side * GENERATOR[0], GENERATOR[1])
        put("Capital_siege", side * SIEGE[0], SIEGE[1], True)
    return c


if __name__ == "__main__":
    import sys

    drawn = {
        "Capital_ship": hull(), "Capital_lights": lights(), "Capital_hangar": hangar_roof(),
        "Capital_core": core(), "Capital_turret": turret(), "Capital_gun": turret_gun(),
        "Capital_generator": generator(), "Capital_shutter": shutter(), "Capital_siege": siege_gun(),
    }
    if len(sys.argv) > 1:
        SPRITES = sys.argv[1]
        preview(drawn).save("boss_preview")
    else:
        for name, picture in drawn.items():
            picture.save(name)
