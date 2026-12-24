"""Draws the insectoid ships of the last sector, with their weapons.

They are ships and not insects: no faces, legs or wings. What is insectoid is only the shape:
arms that sweep forward like pincers, narrow twin prows, ribs, and a dark hull that shines.
The ideas they come from are in concepts/insectoids.

Run it again after changing something: python tools/make_insectoids.py, and then
python tools/make_workshop.py with the names it has printed. All of them point up. Most are
shown smaller than they are drawn, see the scale of their Sprite2D. Where the turrets are is
in Harrow.cs and Maw.cs.
"""

import math

import make_boss
from make_new_bosses import canvas, smooth, mirrored, X0, F0, F1
from make_pictures import HOT, WARM, PALE

FIRST = len(make_boss.COLORS)
make_boss.COLORS.extend([
    (13, 17, 20), (27, 34, 38), (38, 54, 61), (58, 82, 91), (98, 132, 141), (166, 198, 202), (230, 243, 243)])
H0, H1, H2, H3, H4, H5, H6 = range(FIRST, len(make_boss.COLORS))


def pair(c, paint):
    """What is painted on the right side, on both sides."""
    side = canvas(c.w, c.h)
    paint(side)
    for target, source in zip(c.rows, side.rows):
        for x, color in enumerate(source):
            if color:
                target[x] = color
                target[len(target) - 1 - x] = color


class Blade:
    """Something long and pointed that follows a curve from the back to the tip. Every point
    is (x, y, width to the left, width to the right), seen in the direction it goes.
    Across it goes from -1 (left edge) to 1 (right edge), and along from 0 to 1."""

    def __init__(self, points, steps=10):
        self.way = [(x, y, max(a, 0), max(b, 0)) for x, y, a, b in smooth(points, steps, True)]

    def at(self, along, across):
        spot = min(max(along, 0), 1) * (len(self.way) - 1)
        i = min(int(spot), len(self.way) - 2)
        part = spot - i
        p, q = self.way[i], self.way[i + 1]
        x, y, a, b = (u + (v - u) * part for u, v in zip(p, q))
        before, after = self.way[max(i - 1, 0)], self.way[min(i + 2, len(self.way) - 1)]
        dx, dy = after[0] - before[0], after[1] - before[1]
        length = math.hypot(dx, dy) or 1
        reach = across * (b if across > 0 else a)
        return x - dy / length * reach, y + dx / length * reach

    def strip(self, c, left, right, color, start=0.0, end=1.0, is_lens=False, count=40):
        """A part of it. A lens gets thin at both ends."""
        one, two = [], []
        for i in range(count + 1):
            u = i / count
            half = (right - left) / 2 * (math.sin(u * math.pi) ** 0.7 if is_lens else 1)
            middle = (left + right) / 2
            one.append(self.at(start + (end - start) * u, middle - half))
            two.append(self.at(start + (end - start) * u, middle + half))
        c.poly(one + two[::-1], color)

    def draw(self, c, outline=3.0, light=1, ridge=0.25):
        """Light says which side shines: 1 the right one, -1 the left one."""
        edge = [self.at(i / 60, -1) for i in range(61)] + [self.at(1 - i / 60, 1) for i in range(61)]
        for a, b in zip(edge, edge[1:] + edge[:1]):
            c.line(a, b, outline * 2, X0)
            c.circle(*a, outline, X0)
        self.strip(c, -1, 1, H1)
        low, high = sorted((ridge * light, light))
        self.strip(c, low, high, H2)
        # The edge that the light falls on, and the ridge along the back
        self.strip(c, *sorted((light * 0.8, light)), H4, 0.03, 1)
        self.strip(c, *sorted(((ridge - 0.07) * light, (ridge + 0.12) * light)), H3, 0.02, 0.97)

    def ribs(self, c, start, end, count, left=-0.95, right=0.1, lean=0.03, width=2.2):
        """Bars across it, one behind the other. They lean toward the tip."""
        for i in range(count):
            along = start + (end - start) * i / max(count - 1, 1)
            points = [self.at(along + lean * (u / 6) ** 1.6, right + (left - right) * u / 6) for u in range(7)]
            for shift, color, part in ((0, H0, 1.7), (0, H4, 0.75)):
                for a, b in zip(points, points[1:]):
                    c.line(a, b, width * part, color)

    def shine(self, c, start, end, left, right):
        """Where the hull reflects the light, most of all near the tips."""
        self.strip(c, left, right, H5, start, end, True)
        middle, half = (start + end) / 2, (end - start) * 0.3
        self.strip(c, left + (right - left) * 0.25, right - (right - left) * 0.25, H6, middle - half, middle + half, True)

    def slit(self, c, start, end, across=0.0, width=0.3):
        """The only color on them: something hot below the hull."""
        self.strip(c, across - width, across + width, X0, start, end, True)
        self.strip(c, across - width * 0.72, across + width * 0.72, F1, start + 0.01, end - 0.01, True)
        self.strip(c, across - width * 0.26, across + width * 0.26, WARM, start + 0.05, end - 0.05, True)


def hull(c, points, outline=3.0, shine=None, curve=5, colors=(H1, H2, H3), rim=H4, rim_width=1.6):
    """A plate in one piece. The edges that look to the front are lit."""
    ring = smooth(points, curve) if curve else list(points)
    shine = shine or (sum(x for x, _ in ring) / len(ring), sum(y for _, y in ring) / len(ring))
    shape, paint = canvas(c.w, c.h), canvas(c.w, c.h)
    shape.poly(ring, 1)
    paint.poly(ring, colors[0])
    for i, color in enumerate(colors[1:], 1):
        part = 1 - i / len(colors) * 0.8
        paint.poly([(shine[0] + (x - shine[0]) * part, shine[1] + (y - shine[1]) * part) for x, y in ring], color)
    edges = list(zip(ring, ring[1:] + ring[:1]))
    area = sum(x1 * y2 - x2 * y1 for (x1, y1), (x2, y2) in edges)
    for a, b in edges:
        if (a[0] - b[0] if area > 0 else b[0] - a[0]) < -0.2:
            paint.line(a, b, (outline + rim_width) * 2, rim)
    for a, b in edges:
        paint.line(a, b, outline * 2, X0)
        paint.circle(*a, outline, X0)
    for target, mask, source in zip(c.rows, shape.rows, paint.rows):
        for x, color in enumerate(source):
            if mask[x]:
                target[x] = color


def burner(c, x, y, w, h, turn=0.0):
    """An engine: a narrow flame between the points of the stern."""
    dx, dy = math.sin(turn), math.cos(turn)
    flame = Blade([(x - dx * h * 0.5, y - dy * h * 0.5, w * 0.5, w * 0.5), (x, y, w * 0.5, w * 0.5), (x + dx * h * 0.5, y + dy * h * 0.5, 0, 0)])
    for part, color in ((1.7, X0), (1.1, HOT), (0.45, PALE)):
        flame.strip(c, -part, part, color, 0, 1 if part > 1 else 0.7 + part * 0.25)


def seam(c, points, width=2.0):
    """Where two plates meet: a dark line with light behind it."""
    way = smooth(points, 6, True)
    for shift, color in ((width * 0.7, H4), (0, X0)):
        for a, b in zip(way, way[1:]):
            c.line((a[0], a[1] + shift), (b[0], b[1] + shift), width, color)


# =========================
# THE SHIPS
# =========================


def barb():
    """Fighter. Only a fork."""
    c = canvas(44, 60)
    burner(c, 22, 50, 5, 17)

    def side(s):
        arm = Blade([(27, 57, 0, 0), (28, 46, 4, 4), (34, 34, 3.4, 3.4), (37, 23, 5, 3), (33, 11, 3.6, 2.4), (27, 2, 0, 0)])
        arm.draw(s, 1.7)
        arm.ribs(s, 0.24, 0.5, 4, -0.9, 0, 0.04, 1.3)
        arm.shine(s, 0.62, 0.92, -0.35, 0.35)
    pair(c, side)
    hull(c, mirrored(c, [(0, 20), (3.4, 30), (7, 41), (3, 50), (0, 47)]), 1.7, (22, 36), 4, rim_width=1)
    c.line((22, 31), (22, 41), 2, F1)
    return c


def sickle():
    """Attack ship. One arm is much longer than the other."""
    c = canvas(136, 182)
    burner(c, 54, 158, 8, 32)
    burner(c, 80, 162, 8, 32)
    short = Blade([(44, 172, 0, 0), (50, 146, 9, 9), (30, 132, 7, 8), (17, 108, 8, 8), (15, 82, 7, 11), (29, 54, 0, 0)])
    short.draw(c, 2.6, -1)
    short.ribs(c, 0.3, 0.62, 7, 0.95, -0.05, 0.05, 1.7)
    short.shine(c, 0.7, 0.93, -0.3, 0.35)
    long = Blade([(94, 178, 0, 0), (84, 146, 11, 11), (106, 124, 8, 8), (120, 92, 9, 8), (120, 58, 18, 9), (104, 28, 11, 6), (78, 4, 0, 0)])
    long.draw(c, 2.6)
    long.ribs(c, 0.26, 0.58, 10, -0.95, 0.05, 0.04, 1.8)
    long.shine(c, 0.66, 0.94, -0.35, 0.25)
    prow = Blade([(66, 178, 0, 0), (66, 146, 13, 13), (65, 112, 10, 10), (63, 76, 6, 6), (61, 40, 0, 0)])
    prow.draw(c, 2.6)
    prow.ribs(c, 0.26, 0.5, 6, -0.9, 0.05, 0.05, 1.8)
    prow.slit(c, 0.54, 0.88, 0, 0.36)
    return c


def pincer():
    """Frigate, and what all the others come from: two prows between two arms."""
    c = canvas(214, 250)

    def side(s):
        burner(s, 107, 218, 9, 40)
        burner(s, 138, 211, 10, 40, 0.25)
        fin = Blade([(126, 196, 11, 11), (150, 208, 9, 8), (166, 240, 0, 0)])
        fin.draw(s, 2.8, -1)
        # A thin neck with ribs, and then a wide blade
        arm = Blade([(118, 206, 14, 14), (142, 190, 11, 11), (172, 166, 8, 8), (190, 130, 9, 9), (194, 92, 23, 11), (180, 46, 17, 8), (146, 5, 0, 0)])
        arm.draw(s, 3)
        arm.ribs(s, 0.18, 0.55, 12, -0.95, 0.1, 0.03, 2)
        arm.shine(s, 0.66, 0.94, -0.3, 0.15)
        arm.shine(s, 0.05, 0.22, 0.35, 0.75)
        prow = Blade([(120, 244, 0, 0), (119, 204, 12, 14), (120, 156, 11, 14), (119, 104, 9, 11), (116, 62, 6, 7), (111, 22, 0, 0)])
        prow.draw(s, 3)
        prow.ribs(s, 0.32, 0.68, 12, 0.95, 0.35, 0.03, 2)
        prow.shine(s, 0.72, 0.96, -0.35, 0.3)
        prow.slit(s, 0.4, 0.62, -0.35, 0.26)
    pair(c, side)
    hull(c, mirrored(c, [(0, 162), (9, 180), (15, 202), (6, 222), (0, 228)]), 3, (107, 190), 4)
    return c


def spindle():
    """Artillery. A rail as long as the ship, open between two halves."""
    c = canvas(130, 316)

    def side(s):
        burner(s, 65, 284, 8, 44)
        for points in ([(76, 236, 10, 10), (98, 236, 7, 7), (114, 212, 9, 6), (112, 172, 0, 0)], [(76, 258, 9, 9), (98, 272, 7, 6), (110, 308, 0, 0)]):
            fin = Blade(points)
            fin.draw(s, 2.8)
            if len(points) == 4:
                fin.ribs(s, 0.24, 0.6, 5, -0.9, 0.1, 0.05, 1.8)
                fin.shine(s, 0.66, 0.92, -0.3, 0.2)
        half = Blade([(82, 312, 0, 0), (79, 276, 9, 12), (80, 232, 10, 14), (81, 176, 8, 11), (78, 116, 7, 8), (79, 60, 7, 13), (70, 4, 0, 0)])
        half.draw(s, 2.8)
        half.ribs(s, 0.24, 0.72, 20, 0.95, 0.35, 0.015, 1.9)
        half.shine(s, 0.79, 0.97, -0.2, 0.45)
    pair(c, side)
    # What it fires along
    for y in range(110, 240, 13):
        c.rect(61, y, 8, 5, X0)
        c.rect(62.4, y + 1, 5.2, 3, HOT if y < 170 else F1)
    hull(c, mirrored(c, [(0, 234), (7, 248), (11, 266), (4, 284), (0, 288)]), 2.8, (65, 256), 4)
    return c


def husk():
    """Shield ship. Its two arms have grown together to a wall, and it always shows you that."""
    c = canvas(256, 216)

    def side(s):
        burner(s, 128, 186, 11, 44)
        burner(s, 156, 178, 11, 42, 0.3)
        # What holds the wall
        brace = Blade([(136, 168, 12, 12), (164, 140, 8, 8), (186, 108, 7, 7), (196, 74, 7, 7)])
        brace.draw(s, 3)
        brace.ribs(s, 0.24, 0.7, 7, -0.95, 0.1, 0.04, 2)
        fin = Blade([(140, 164, 11, 11), (170, 168, 9, 8), (194, 204, 0, 0)])
        fin.draw(s, 3, -1)
        # Two plates, and the outer one lies over the inner one
        inner = Blade([(128, 40, 16, 16), (164, 44, 17, 17), (196, 64, 15, 15), (218, 104, 9, 9), (220, 142, 0, 0)])
        inner.draw(s, 3.2, -1, 0.35)
        inner.ribs(s, 0.1, 0.84, 17, 0.95, 0.1, -0.025, 2)
        outer = Blade([(131, 12, 0, 9), (158, 20, 10, 14), (198, 38, 14, 15), (230, 78, 13, 14), (242, 128, 8, 8), (232, 176, 0, 0)])
        outer.draw(s, 3.4, -1, 0.3)
        outer.shine(s, 0.24, 0.68, -0.7, -0.3)
        prow = Blade([(142, 208, 0, 0), (140, 170, 11, 13), (139, 120, 10, 12), (136, 70, 7, 9), (132, 26, 0, 0)])
        prow.draw(s, 3)
        prow.ribs(s, 0.3, 0.7, 11, 0.95, 0.35, 0.03, 2)
        prow.slit(s, 0.42, 0.64, -0.35, 0.26)
    pair(c, side)
    hull(c, mirrored(c, [(0, 128), (8, 146), (14, 166), (5, 186), (0, 190)]), 3, (128, 156), 4)
    return c


def harrow():
    """Carrier. Its fighters hang between its arms, and are gone when a fight starts."""
    c = canvas(330, 420)
    m = 165

    def side(s):
        burner(s, m, 374, 14, 66)
        burner(s, 208, 366, 15, 62, 0.22)
        for points in ([(188, 340, 15, 15), (228, 352, 12, 11), (256, 408, 0, 0)],):
            fin = Blade(points)
            fin.draw(s, 3.4, -1)
        rear = Blade([(180, 336, 17, 17), (226, 318, 12, 12), (274, 288, 11, 11), (304, 240, 12, 11), (306, 194, 22, 12), (286, 142, 0, 0)])
        front = Blade([(178, 206, 15, 15), (214, 192, 11, 11), (252, 162, 10, 10), (274, 116, 12, 10), (270, 66, 20, 10), (234, 8, 0, 0)])
        # They hang below, on a beam that goes across
        for (x1, y1), (x2, y2), spots in (((180, 272), (300, 238), ((206, 262), (242, 252), (278, 240))), ((178, 142), (268, 112), ((205, 130), (241, 120)))):
            s.line((x1, y1), (x2, y2), 11, X0)
            s.line((x1, y1), (x2, y2), 5, H2)
            for x, y in spots:
                s.circle(x, y + 1, 6, X0)
                s.circle(x, y + 1, 3.6, F1)
        for arm, count in ((rear, 13), (front, 11)):
            arm.draw(s, 3.6)
            arm.ribs(s, 0.16, 0.56, count, -0.95, 0.05, 0.03, 2.3)
            arm.shine(s, 0.68, 0.94, -0.35, 0.2)
            arm.shine(s, 0.08, 0.26, 0.35, 0.75)
        # The two halves that everything hangs on
        half = Blade([(186, 414, 0, 0), (182, 352, 14, 20), (183, 272, 14, 19), (180, 190, 12, 16), (177, 112, 9, 12), (170, 34, 0, 0)])
        half.draw(s, 3.6)
        half.ribs(s, 0.26, 0.74, 22, 0.95, 0.4, 0.012, 2.3)
        half.shine(s, 0.78, 0.97, -0.3, 0.35)
        half.slit(s, 0.34, 0.52, -0.4, 0.24)
        half.slit(s, 0.58, 0.7, -0.4, 0.24)
    pair(c, side)
    hull(c, mirrored(c, [(0, 292), (12, 316), (19, 346), (8, 376), (0, 384)]), 3.6, (m, 330), 4, rim_width=2)
    return c


def maw():
    """Flagship. A smaller pair of arms inside of the big one."""
    c = canvas(540, 670)
    m = 270

    def side(s):
        burner(s, m, 594, 20, 100)
        burner(s, 330, 586, 21, 96, 0.14)
        burner(s, 376, 556, 17, 84, 0.42)
        for points in ([(330, 524, 23, 23), (392, 548, 18, 17), (446, 634, 0, 0)], [(312, 552, 19, 19), (350, 590, 14, 13), (372, 662, 0, 0)]):
            fin = Blade(points)
            fin.draw(s, 4.4, -1)
            fin.ribs(s, 0.24, 0.56, 7, 0.9, 0, 0.04, 2.6)
        inner = Blade([(296, 478, 26, 26), (352, 450, 18, 18), (396, 394, 15, 15), (416, 318, 18, 14), (404, 240, 25, 13), (360, 166, 0, 0)])
        inner.draw(s, 4.4)
        inner.ribs(s, 0.16, 0.58, 16, -0.95, 0.1, 0.025, 2.6)
        inner.shine(s, 0.66, 0.94, -0.32, 0.2)
        outer = Blade([(300, 548, 30, 30), (366, 512, 25, 25), (440, 446, 19, 20), (488, 352, 20, 20), (500, 244, 50, 24), (470, 124, 40, 19), (384, 10, 0, 0)])
        outer.draw(s, 4.8)
        outer.ribs(s, 0.17, 0.56, 24, -0.95, 0.12, 0.018, 3)
        outer.shine(s, 0.66, 0.95, -0.25, 0.15)
        outer.shine(s, 0.06, 0.26, 0.4, 0.74)
        outer.slit(s, 0.6, 0.84, -0.62, 0.1)
        prow = Blade([(308, 664, 0, 0), (302, 574, 26, 34), (306, 486, 27, 38), (304, 380, 21, 30), (298, 270, 16, 22), (290, 160, 11, 14), (278, 46, 0, 0)])
        prow.draw(s, 4.8)
        prow.ribs(s, 0.27, 0.76, 30, 0.95, 0.42, 0.01, 2.8)
        prow.shine(s, 0.79, 0.98, -0.3, 0.35)
        prow.slit(s, 0.42, 0.66, -0.42, 0.22)
        # Where its turrets sit, see Maw.cs
        for along in (0.24, 0.42):
            x, y = outer.at(along, 0)
            s.circle(x, y, 17, X0)
            s.circle(x, y, 13, H3)
            s.circle(x, y, 9, H0)
    pair(c, side)
    hull(c, mirrored(c, [(0, 404), (19, 446), (32, 506), (20, 566), (0, 600)]), 4.8, (m, 486), 5, rim_width=2.6)
    pair(c, lambda s: seam(s, [(m, 474), (m + 12, 480), (m + 23, 494)], 2.6))
    pair(c, lambda s: seam(s, [(m, 556), (m + 10, 556), (m + 20, 546)], 2.6))
    heart = Blade([(m, 548, 0, 0), (m, 522, 9, 9), (m, 488, 0, 0)])
    heart.slit(c, 0, 1, 0, 1.2)
    return c


# =========================
# WHAT IS ON THEM
# =========================


def ball(c, x, y, r):
    """The round base of a weapon. Its middle is where it turns."""
    for part, color in ((1, X0), (0.84, H4), (0.7, H2), (0.42, X0), (0.3, F1), (0.13, WARM)):
        c.circle(x, y, r * part, color)


def small_gun():
    """17 px wide, like all small ones. Two short tubes in a claw."""
    c = canvas(17, 34)

    def side(s):
        s.rect(8.5, 3, 3.4, 20, X0)
        s.rect(9, 4, 1.8, 18, H4)
        s.rect(9, 4, 1.8, 3, HOT)
        Blade([(10, 28, 2, 2), (14, 20, 2.2, 2), (13, 8, 0, 0)]).draw(s, 1.2)
    pair(c, side)
    ball(c, 8.5, 25.5, 7.5)
    return c


def laser():
    """The one that nearly all of them have: a hot rail between two claws."""
    c = canvas(29, 56)
    c.rect(11.5, 10, 6, 30, X0)
    c.rect(13, 9, 3, 30, F1)
    c.rect(13.9, 9, 1.2, 30, WARM)

    def side(s):
        claw = Blade([(18, 48, 3, 3), (23, 34, 3.6, 3), (23.5, 20, 4, 2.4), (16.5, 3, 0, 0)])
        claw.draw(s, 1.6)
        claw.ribs(s, 0.25, 0.55, 4, -0.9, 0.1, 0.04, 1.3)
        claw.shine(s, 0.6, 0.92, -0.3, 0.3)
    pair(c, side)
    ball(c, 14.5, 43.5, 11)
    return c


def turret():
    """What a laser stands on when it is a part of its own."""
    c = canvas(64, 64)
    m = 32
    for radius, color in ((31, X0), (28, H4), (26, H2), (19, X0), (17, H1)):
        c.circle(m, m, radius, color)
    for i in range(12):
        x, y = math.cos(i * math.tau / 12), math.sin(i * math.tau / 12)
        c.line((m + x * 19, m + y * 19), (m + x * 26, m + y * 26), 2.4, X0)
        c.line((m + x * 20, m + y * 20 + 1.6), (m + x * 25, m + y * 25 + 1.6), 1.2, H5)
    return c


def guard():
    """Small, and only against missiles and craft. Turns around its middle."""
    c = canvas(32, 44)

    def side(s):
        Blade([(18, 33, 3, 3), (24, 23, 3, 3), (24, 12, 3, 2), (18, 3, 0, 0)]).draw(s, 1.5)
    c.rect(14, 6, 4, 18, X0)
    c.rect(15, 6, 2, 16, HOT)
    pair(c, side)
    ball(c, 16, 22, 10)
    return c


def stinger():
    """Their missile."""
    c = canvas(16, 36)
    burner(c, 8, 29, 4, 11)

    def side(s):
        Blade([(9, 24, 1.6, 1.6), (13, 27, 1.4, 1.4), (14, 34, 0, 0)]).draw(s, 1.1)
    pair(c, side)
    body = Blade([(8, 31, 0, 0), (8, 24, 3, 3), (8, 14, 3, 3), (8, 2, 0, 0)])
    body.draw(c, 1.4)
    body.slit(c, 0.3, 0.75, 0, 0.6)
    return c


PICTURES = {
    "Barb": barb, "Sickle": sickle, "Pincer": pincer, "Spindle": spindle, "Husk": husk, "Harrow": harrow, "Maw": maw,
    "Insectoid_gun": small_gun, "Insectoid_laser": laser, "Insectoid_turret": turret, "Insectoid_guard": guard,
    "Stinger": stinger,
}


if __name__ == "__main__":
    for name, draw in PICTURES.items():
        draw().save(name)
    print(" ".join(PICTURES))
