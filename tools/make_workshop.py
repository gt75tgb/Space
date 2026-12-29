"""Draws every picture of the game again in the style Workshop: pencil on paper.

Run it after adding or changing a picture: python tools/make_workshop.py
With names it only draws those: python tools/make_workshop.py Reaver Drone

The new ones are in sprites/workshop with the same file names. Each has exactly the same
box and outline as the normal one, only with more pixels, so VisualStyle.cs can exchange
them without changing anything else. Items are drawn from workshop_items.py, everything
else from its own normal picture.
"""

import colorsys
import math
import os
import random
import struct
import sys
import zlib
from multiprocessing import Pool

import make_boss
import make_insectoids
import make_lithoids
import make_new_bosses
import make_pictures
import make_precursors
import make_rescue
from workshop_items import BASE, ITEMS, curve

# These have more colors than all others, and keep them
BIG = {**make_new_bosses.PICTURES, **make_rescue.PICTURES, **make_insectoids.PICTURES, **make_lithoids.PICTURES, **make_precursors.PICTURES}

SPRITES = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "sprites")
OUT = os.path.join(SPRITES, "workshop")

PAPER, GRAPHITE, SOFT = (232, 229, 220), (46, 48, 56), (122, 126, 136)

# The middle of the round base of a weapon, where it turns, and its radius
BASES = {19: (30.5, 8), 25: (40.5, 10.5), 33: (52.5, 13.5)}


# =========================
# FILES
# =========================


def load(path):
    """Width, height and rows of (r, g, b, a)."""
    with open(path, "rb") as file:
        data = file.read()
    at, raw, palette, clear = 8, b"", b"", b""
    while at < len(data):
        size, name = struct.unpack(">I", data[at:at + 4])[0], data[at + 4:at + 8]
        body = data[at + 8:at + 8 + size]
        at += 12 + size
        if name == b"IHDR":
            w, h, _, kind = struct.unpack(">IIBB", body[:10])
        elif name == b"PLTE":
            palette = body
        elif name == b"tRNS":
            clear = body
        elif name == b"IDAT":
            raw += body
        elif name == b"IEND":
            break
    raw, parts = zlib.decompress(raw), {6: 4, 3: 1, 2: 3}[kind]
    line, before, rows = w * parts, bytearray(w * parts), []
    for y in range(h):
        mode, row = raw[y * (line + 1)], bytearray(raw[y * (line + 1) + 1:(y + 1) * (line + 1)])
        if mode:
            for x in range(line):
                a, b, c = row[x - parts] if x >= parts else 0, before[x], before[x - parts] if x >= parts else 0
                if mode == 1:
                    guess = a
                elif mode == 2:
                    guess = b
                elif mode == 3:
                    guess = (a + b) // 2
                else:
                    p = a + b - c
                    guess = min((abs(p - a), 0, a), (abs(p - b), 1, b), (abs(p - c), 2, c))[2]
                row[x] = (row[x] + guess) & 255
        before = row
        if kind == 3:
            look = [tuple(palette[i * 3:i * 3 + 3]) + (clear[i] if i < len(clear) else 255,) for i in range(len(palette) // 3)]
            rows.append([look[i] for i in row])
        elif kind == 2:
            rows.append([tuple(row[x:x + 3]) + (255,) for x in range(0, line, 3)])
        else:
            rows.append([tuple(row[x:x + 4]) for x in range(0, line, 4)])
    return w, h, rows


def save(name, width, rows):
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    with open(os.path.join(OUT, name), "wb") as file:
        file.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, len(rows), 8, 6, 0, 0, 0))
                   + chunk(b"IDAT", zlib.compress(b"".join(b"\0" + row for row in rows), 6)) + chunk(b"IEND", b""))

    # As an image and not as a texture, see VisualStyle.Load. Godot adds the rest.
    settings = os.path.join(OUT, name + ".import")
    if not os.path.exists(settings):
        with open(settings, "w", encoding="utf8", newline="\n") as file:
            file.write('[remap]\n\nimporter="image"\ntype="Image"\n\n[deps]\n\nsource_file="res://sprites/workshop/' + name + '"\n\n[params]\n')


# =========================
# SHIPS, ENEMIES AND EVERYTHING ELSE
# =========================


NORMAL = make_boss.Canvas


class FineCanvas(NORMAL):
    """The same commands as for the normal picture, with more pixels."""
    scale = 1

    def __init__(self, width, height):
        self.f = FineCanvas.scale
        super().__init__(width, height)
        self.rows = [bytearray(width * self.f) for _ in range(height * self.f)]

    def span(self, y, left, right, color):
        left, right = max(int(left), 0), min(int(right), self.w * self.f)
        if 0 <= y < self.h * self.f and right > left:
            self.rows[y][left:right] = bytes([color]) * (right - left)

    def rect(self, x, y, w, h, color):
        f = self.f
        for row in range(int(y * f), int((y + h) * f)):
            self.span(row, x * f, (x + w) * f, color)

    def poly(self, points, color):
        big = NORMAL.__new__(NORMAL)
        big.w, big.h, big.rows = self.w * self.f, self.h * self.f, self.rows
        NORMAL.poly(big, [(x * self.f, y * self.f) for x, y in points], color)

    def circle(self, x, y, radius, color):
        self.poly([(x + radius * math.cos(i * math.tau / 48), y + radius * math.sin(i * math.tau / 48)) for i in range(48)], color)

    def paste(self, other, x, y):
        f = self.f
        for row in range(other.h * f):
            if not 0 <= y * f + row < self.h * f:
                continue
            target, source = self.rows[y * f + row], other.rows[row]
            for column, color in enumerate(source):
                if color and 0 <= x * f + column < self.w * f:
                    target[x * f + column] = color


def draw_fine(name, scale):
    """None when the picture doesn't come from make_pictures.py, make_new_bosses.py, make_rescue.py,
    make_insectoids.py, make_lithoids.py or make_precursors.py."""
    draw = make_pictures.PICTURES.get(name) or BIG.get(name)
    if draw is None:
        return None
    FineCanvas.scale = scale
    make_boss.Canvas = make_pictures.Canvas = FineCanvas
    canvas = draw()
    return canvas.rows, [tuple(color[:3]) for color in make_boss.COLORS]


def grow(rows, width, height, scale):
    """Bigger, with round corners instead of steps (Scale2x and Scale3x)."""
    while scale > 1:
        step = 3 if scale % 3 == 0 else 2
        scale //= step
        done = [bytearray(width * step) for _ in range(height * step)]
        for y in range(height):
            up, row, down = rows[max(y - 1, 0)], rows[y], rows[min(y + 1, height - 1)]
            for x in range(width):
                e = row[x]
                b, h, d, f = up[x], down[x], row[max(x - 1, 0)], row[min(x + 1, width - 1)]
                if step == 2:
                    cells = [e] * 4
                    if b != h and d != f:
                        cells = [d if d == b else e, f if b == f else e, d if d == h else e, f if h == f else e]
                else:
                    cells = [e] * 9
                    if b != h and d != f:
                        a, c = up[max(x - 1, 0)], up[min(x + 1, width - 1)]
                        g, i = down[max(x - 1, 0)], down[min(x + 1, width - 1)]
                        cells = [d if d == b else e, b if (d == b and e != c) or (b == f and e != a) else e, f if b == f else e,
                                 d if (d == b and e != g) or (d == h and e != a) else e, e, f if (b == f and e != i) or (h == f and e != c) else e,
                                 d if d == h else e, h if (d == h and e != i) or (h == f and e != g) else e, f if h == f else e]
                for j in range(step):
                    done[y * step + j][x * step:(x + 1) * step] = bytes(cells[j * step:(j + 1) * step])
        rows, width, height = done, width * step, height * step
    return rows


def merge(counts):
    """Colors that nearly look the same become one. Returns color -> number from 1."""
    reach, order = 7, sorted(counts, key=counts.get, reverse=True)
    while True:
        groups, number = [], {}
        for color in order:
            near = next((i for i, other in enumerate(groups) if math.dist(color, other) < reach), None)
            if near is None:
                groups.append(color)
                near = len(groups) - 1
            number[color] = near + 1
        if len(groups) <= 14:
            return groups, number
        reach *= 1.35


def merge_boss(counts):
    """The new bosses have more colors, and the black of their lines must never end up in one
    group with a dark deck."""
    groups, number = [], {}
    for color in sorted(counts, key=counts.get, reverse=True):
        near = next((i for i, other in enumerate(groups) if math.dist(color, other) < 11), None)
        if near is None:
            groups.append(color)
            near = len(groups) - 1
        number[color] = near + 1
    return groups, number


def choose_pencils(groups, areas, is_boss=False):
    """What every color becomes: its paper, its pencil, how much of it the strokes cover,
    and whether they cross."""
    # So that the black of the lines never counts as what a boss is made of
    dim = 0.9 if is_boss else 1

    def light(color):
        return (color[0] * 0.3 + color[1] * 0.59 + color[2] * 0.11) * dim

    total, neutral = sum(areas), []
    for i, color in enumerate(groups):
        _, saturation, value = colorsys.rgb_to_hsv(*(part / 255 for part in color))
        if saturation < 0.34 or value < 0.14:
            neutral.append(i)

    # What most of it is made of becomes the white paper. Black lines don't count.
    body = max((i for i in neutral if light(groups[i]) > 15 or (areas[i] > total * 0.4 and not is_boss)), key=lambda i: areas[i], default=None)
    result = []
    for i, color in enumerate(groups):
        if i == body:
            result.append((PAPER, SOFT, 0, False))
        elif i in neutral:
            mine, main = light(color), light(groups[body]) if body is not None else 60
            if mine < 17:
                result.append((mix(PAPER, GRAPHITE, 0.72), GRAPHITE, 0.6, True))
            elif mine < main:
                result.append((mix(PAPER, GRAPHITE, 0.16), SOFT, 0.42, False))
            elif mine > 170:
                result.append(((250, 248, 242), SOFT, 0, False))
            else:
                result.append((mix(PAPER, GRAPHITE, 0.06), SOFT, 0.2, False))
        else:
            hue, saturation, value = colorsys.rgb_to_hsv(*(part / 255 for part in color))
            if value > 0.82:
                pencil, part = pick(hue, min(saturation * 1.1, 0.8), 0.95), 0.3
            else:
                pencil, part = pick(hue, min(saturation * 1.05, 0.85), max(min(value * 1.25, 0.8), 0.45)), 0.55
            result.append((mix(PAPER, pencil, 0.75 if value > 0.82 else 0.5), pencil, part, False))
    return result


def pick(hue, saturation, value):
    return tuple(round(part * 255) for part in colorsys.hsv_to_rgb(hue, saturation, value))


def mix(a, b, part):
    return tuple(round(x + (y - x) * part) for x, y in zip(a, b))


# Nobody could read white letters in front of a boss that fills the screen
BIG_PAPER = (176, 174, 168)

# The walls of the Wreck field fill most of the screen, so they are drawn on dark paper. The
# pieces along their edges are a bit lighter, so that it is clear where a wall begins.
DARK_PAPER = {"Debris_tile": 0.3, "Debris_chunk1": 0.42, "Debris_chunk2": 0.42, "Debris_chunk3": 0.42}


def trace(name, rows, width, height, colors, areas, scale):
    """Rows of numbers become a drawing. 0 is empty."""
    rng, long_side = random.Random(name), max(width, height) / scale
    pencils = [None] + choose_pencils(colors, areas, name in BIG)
    if long_side > 1000:
        darker = [part / white for part, white in zip(BIG_PAPER, PAPER)]
        pencils[1:] = [(tuple(round(a * b) for a, b in zip(paper, darker)), *rest) for paper, *rest in pencils[1:]]

    graphite = GRAPHITE
    if name in DARK_PAPER:
        def dim(color):
            return tuple(round(part * DARK_PAPER[name]) for part in color)

        pencils[1:] = [(dim(paper), dim(pencil), *rest) for paper, pencil, *rest in pencils[1:]]
        graphite = dim(GRAPHITE)

    # How far a hand is off, how wide a line is and how far apart the strokes are
    off = min(0.28 + long_side * 0.0022, 1.1) * scale
    thick = max(round(min(0.42 + long_side * 0.0032, 1.5) * scale), 1)
    gap = min(max(long_side / 34, 1.5), 5.5) * scale

    def shake(count, size):
        waves = [(rng.uniform(0.5, 1), rng.uniform(0.6, 1.5) * math.tau / (long_side * scale * part), rng.uniform(0, 9)) for part in (0.5, 0.17)]
        waves.append((0.35, math.tau / (7 * scale), rng.uniform(0, 9)))
        return [round(sum(a * math.sin(i * k + p) for a, k, p in waves) * size / 1.5) for i in range(count)]

    def redraw(size):
        move_x, move_y, empty = shake(height, size), shake(width, size), bytes(width)
        done = []
        for y in range(height):
            mx = move_x[y]
            row = bytearray(width)
            for x in range(width):
                yy, xx = y + move_y[x], x + mx
                if 0 <= yy < height and 0 <= xx < width:
                    row[x] = rows[yy][xx]
            done.append(row)
        return done

    first, second = redraw(off), redraw(off * 1.5)
    cos, sin = math.cos(0.75), math.sin(0.75)
    grain = [rng.randint(-5, 5) for _ in range(997)]
    look, result = {}, []
    back = max(thick // 2, 1)
    for y in range(height):
        out = bytearray(width * 4)
        one, two = first[y], second[y]
        one_up, two_up = first[y - back] if y >= back else None, second[y - 1] if y else None
        one_down = first[y + thick - back] if y + thick - back < height else None
        for x in range(width):
            me = one[x]
            # A line wherever two colors meet
            a = one[x - back] if x >= back else 0
            b = one[x + thick - back] if x + thick - back < width else 0
            c = one_up[x] if one_up else 0
            d = one_down[x] if one_down else 0
            line = a != me or b != me or c != me or d != me
            if not me and not line:
                continue
            inside = me or a or b or c or d
            paper, pencil, part, crosses = pencils[inside]
            if line:
                color = graphite
            else:
                color = paper
                if part:
                    along = x * sin - y * cos
                    if (x * cos + y * sin + 0.22 * gap * math.sin(along / gap * 0.5)) % gap < gap * part:
                        color = pencil
                    elif crosses and (along + 0.22 * gap * math.sin((x + y) / gap * 0.4)) % gap < gap * part:
                        color = pencil
                # The second line is thinner and lighter
                other = two[x]
                if (x and two[x - 1] != other) or (two_up and two_up[x] != other):
                    color = mix(color, graphite, 0.5)
            g = grain[(x * 7 + y * 131) % 997]
            key = (color, g)
            if key not in look:
                look[key] = bytes(min(max(p + g, 0), 255) for p in color) + b"\xff"
            out[x * 4:x * 4 + 4] = look[key]
        result.append(bytes(out))
    return result


def draw_picture(file):
    name = file[:-4]
    width, height, pixels = load(os.path.join(SPRITES, file))
    long_side = max(width, height)
    scale = 6 if long_side <= 30 else 4 if long_side <= 130 else 3 if long_side <= 330 else 2 if long_side <= 700 else 1

    fine = draw_fine(name, scale) if scale > 1 else None
    if fine:
        rows, look = fine
        counts = {}
        for row in rows[::scale]:
            for index in set(row):
                counts[index] = counts.get(index, 0) + row.count(index)
        counts.pop(0, None)
        by_color = {look[index]: count for index, count in counts.items()}
        groups, number = (merge_boss if name in BIG else merge)(by_color)
        table = bytes(number[look[i]] if i in counts else 0 for i in range(len(look))) + bytes(256 - len(look))
        rows = [row.translate(table) for row in rows]
    else:
        by_color = {}
        for row in pixels:
            for pixel in row:
                if pixel[3] >= 110:
                    by_color[pixel[:3]] = by_color.get(pixel[:3], 0) + 1
        if not by_color:
            return None
        groups, number = merge(by_color)
        rows = [bytearray(number[p[:3]] if p[3] >= 110 else 0 for p in row) for row in pixels]
        rows = grow(rows, width, height, scale)
    areas = [0] * len(groups)
    for color, count in by_color.items():
        areas[number[color] - 1] += count
    return width * scale, trace(name, rows, width * scale, height * scale, groups, areas, scale)


# =========================
# ITEMS
# =========================

# The color of each kind of damage and of the other items
KINDS = [(77, 111, 168), (106, 79, 196), (201, 104, 42), (47, 143, 82)]
GROUPS = {1: (43, 104, 184), 2: (23, 131, 127), 3: (194, 63, 120)}
FINE = 2


def read(text):
    shapes = []
    for part in text.split(";"):
        op, *words, color = part.split()
        is_open = op[0] == "L"
        if op[0] == "R":
            x, y, w, h = map(float, words)
            points = [(x, y), (x + w, y), (x + w, y + h), (x, y + h)]
        elif op[0] == "C":
            x, y, r = map(float, words)
            points = [(x + r * math.cos(i * math.tau / 36), y + r * math.sin(i * math.tau / 36)) for i in range(36)]
        elif op[0] == "D":
            is_open, points = "Z" not in part, curve(" ".join(words))
        else:
            points = [tuple(map(float, word.split(","))) for word in words]
            if op[0] == "S":
                points = [(50 + x, y) for x, y in points] + [(50 - x, y) for x, y in points[::-1]]
        points = [p for i, p in enumerate(points) if i == 0 or math.dist(p, points[i - 1]) > 0.01]
        shapes.append((points, is_open, color))
        if "!" in op:
            shapes.append(([(100 - x, y) for x, y in points], is_open, color))
    return shapes


class Drawing:
    """Works in pixels. Number 0 is empty."""

    def __init__(self, width, height):
        self.w, self.h = width, height
        self.colors = [(0, 0, 0, 0)]
        self.rows = [bytearray(width) for _ in range(height)]

    def index(self, color):
        color += (255,)
        if color not in self.colors:
            self.colors.append(color)
        return self.colors.index(color)

    def spans(self, points):
        edges = list(zip(points, points[1:] + points[:1]))
        for y in range(max(int(min(p[1] for p in points)), 0), min(int(max(p[1] for p in points)) + 1, self.h)):
            at, cuts = y + 0.5, []
            for (x1, y1), (x2, y2) in edges:
                if (y1 <= at) != (y2 <= at):
                    cuts.append(x1 + (at - y1) * (x2 - x1) / (y2 - y1))
            cuts.sort()
            for a, b in zip(cuts[::2], cuts[1::2]):
                a, b = max(round(a), 0), min(round(b), self.w)
                if b > a:
                    yield y, a, b

    def fill(self, points, color):
        color = self.index(color)
        for y, a, b in self.spans(points):
            self.rows[y][a:b] = bytes([color]) * (b - a)

    def hatch(self, points, color, gap, part, angle, shift):
        color, cos, sin = self.index(color), math.cos(angle), math.sin(angle)
        for y, a, b in self.spans(points):
            row = self.rows[y]
            for x in range(a, b):
                along = x * sin - y * cos
                if (x * cos + y * sin + 0.2 * gap * math.sin(along / gap * 0.7 + shift) + shift * gap) % gap < gap * part:
                    row[x] = color

    def pencil(self, points, width, color, is_open, rng):
        off = width * 0.45
        for _ in range(2):
            line = []
            for a, b in zip(points, points[1:] if is_open else points[1:] + points[:1]):
                steps = max(round(math.dist(a, b) / (width * 14)), 1)
                line += [(a[0] + (b[0] - a[0]) * i / steps + rng.uniform(-off, off), a[1] + (b[1] - a[1]) * i / steps + rng.uniform(-off, off))
                         for i in range(steps)]
            line.append(points[-1] if is_open else line[0])
            half = width / 2
            for a, b in zip(line, line[1:]):
                length = math.dist(a, b)
                if length > 0:
                    nx, ny = (a[1] - b[1]) / length * half, (b[0] - a[0]) / length * half
                    self.fill([(a[0] + nx, a[1] + ny), (b[0] + nx, b[1] + ny), (b[0] - nx, b[1] - ny), (a[0] - nx, a[1] - ny)], color)
            for x, y in line:
                self.fill([(x + half * math.cos(i * 0.785), y + half * math.sin(i * 0.785)) for i in range(8)], color)

    def finish(self):
        mixed, done = {}, []
        for y in range(0, self.h, FINE):
            one, two, row = self.rows[y], self.rows[y + 1], bytearray()
            for four in zip(one[::2], one[1::2], two[::2], two[1::2]):
                if four not in mixed:
                    solid = [self.colors[i] for i in four if i]
                    mixed[four] = (bytes(sum(c[j] for c in solid) // len(solid) for j in range(3)) + bytes([255 * len(solid) // 4])
                                   if solid else b"\0\0\0\0")
                row += mixed[four]
            done.append(bytes(row))
        return done


def draw_item(file):
    number, kind, text = ITEMS[file]
    width, height, _ = load(os.path.join(SPRITES, file))
    is_weapon = number < 100
    scale = (6 if is_weapon else 4) * FINE
    drawing, rng = Drawing(width * scale, height * scale), random.Random(number)
    main = KINDS[kind] if is_weapon else GROUPS[number // 100]

    if text.startswith("@"):
        turn_y, radius = BASES[width]
        shapes = read(text.replace("@;", ""))
        base = radius / 15
        reach = max(abs(x - 50) for points, _, _ in shapes for x, _ in points)
        across = min(base, (width / 2 - 0.5) / reach)
        up = (turn_y - 0.8) / (80 - min(y for points, _, _ in shapes for _, y in points))
        parts = [([(width / 2 + (x - 50) * base, turn_y + (y - 80) * base) for x, y in points], is_open, color) for points, is_open, color in read(BASE)]
        parts += [([(width / 2 + (x - 50) * across, turn_y + (y - 80) * up) for x, y in points], is_open, color) for points, is_open, color in shapes]
        line, gap = 0.5, 1.5
    else:
        size = min(width, height) / 102
        parts = [([(width / 2 + (x - 50) * size, height / 2 + (y - 50) * size) for x, y in points], is_open, color) for points, is_open, color in read(text)]
        line, gap = (0.5, 1.5) if is_weapon else (0.6, 1.7)

    for points, is_open, color in parts:
        points, shift = [(x * scale, y * scale) for x, y in points], rng.random()
        if is_open:
            drawing.pencil(points, line * (1.6 if color in "ab" else 1) * scale, main if color in "ab" else SOFT if color == "w" else GRAPHITE, True, rng)
            continue
        if color != "n":
            drawing.fill(points, {"a": mix(PAPER, main, 0.45), "b": (255, 240, 170), "k": mix(PAPER, GRAPHITE, 0.6), "m": mix(PAPER, GRAPHITE, 0.14)}.get(color, PAPER))
        if color == "k":
            drawing.hatch(points, GRAPHITE, gap * scale, 0.6, 0.8, shift)
        elif color == "m":
            drawing.hatch(points, SOFT, gap * 1.4 * scale, 0.3, 0.8, shift)
        elif color == "a":
            drawing.hatch(points, main, gap * scale, 0.62, 0.6, shift)
        drawing.pencil(points, line * scale, GRAPHITE, False, rng)
    return width * scale // FINE, drawing.finish()


def draw(file):
    done = draw_item(file) if file in ITEMS else draw_picture(file)
    if done:
        save(file, *done)
    return file if done is None else None


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    files = sorted(file for file in os.listdir(SPRITES) if file.endswith(".png"))
    if len(sys.argv) > 1:
        files = [file for file in files if file.split(".")[0] in sys.argv[1:]]
    # The biggest first, so that nobody waits for it at the end
    files.sort(key=lambda file: -os.path.getsize(os.path.join(SPRITES, file)))
    with Pool(8) as pool:
        empty = [file for file in pool.imap_unordered(draw, files) if file]
    print(len(files) - len(empty), "pictures drawn", "empty: " + ", ".join(empty) if empty else "")
