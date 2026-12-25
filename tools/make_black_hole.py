"""Draws the black hole behind the last fights, ui/black_hole.png. Needs nothing but Python.

Run it again after changing something here: python tools/make_black_hole.py
It takes about a minute. With a file and a width as arguments it only makes a small one there.

A flat disk of gas around a black hole, seen nearly from its edge. The hole bends the light,
so the part of the disk behind it can be seen above and below its shadow. How far the light
comes at every angle is calculated once (make_paths), and then every pixel only looks up where
its light has crossed the disk. All lengths are in radii of the horizon.
"""

import math
import os
import random
import struct
import sys
import zlib
from multiprocessing import Pool

FILE = os.path.join(os.path.dirname(__file__), "..", "ui", "black_hole.png")

# Twice as wide as high. ui/black_hole.gdshader puts it into the middle of a square.
WIDTH = 3840

# Rays for each pixel in both directions
RAYS = 2

# How big the shadow looks, because of the bent light
SHADOW = math.sqrt(27.0) / 2.0

# What the picture shows, in shadows from its middle to its left edge
REACH = 4.4

# The disk: where it starts and ends, how far it is seen from above, and how it leans
INNER, OUTER = 1.56, 12.2
BEHIND = 5.6
ABOVE = math.radians(6.2)
LEAN = math.radians(6.0)

# From cold to hot gas, as the screen shows it
HEAT = [
    (0.00, (0.10, 0.03, 0.015)),
    (0.18, (0.36, 0.13, 0.05)),
    (0.38, (0.72, 0.31, 0.12)),
    (0.58, (0.93, 0.52, 0.25)),
    (0.78, (1.00, 0.72, 0.42)),
    (1.00, (1.00, 0.86, 0.71)),
]

TURNS = 3
ANGLES = 300 * TURNS
ANGLE_STEP = math.pi / 300
PATHS = 3000
MOST = REACH * SHADOW * 1.15

NOISE = 256
_random = random.Random(11)
GRID = [[_random.random() for _ in range(NOISE)] for _ in range(NOISE)]


def smooth(low, high, value):
    t = min(max((value - low) / (high - low), 0.0), 1.0)
    return t * t * (3.0 - 2.0 * t)


def mix(a, b, t):
    return a + (b - a) * t


def noise(x, y, cells):
    """Around the disk it starts again after that many cells, so that there is no seam."""
    ix, iy = math.floor(x), math.floor(y)
    fx, fy = x - ix, y - iy
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    row, below = GRID[iy % NOISE], GRID[(iy + 1) % NOISE]
    left, right = ix % cells % NOISE, (ix + 1) % cells % NOISE
    return mix(mix(row[left], row[right], fx), mix(below[left], below[right], fx), fy)


def get_heat(value):
    value = min(max(value, 0.0), 1.0)
    for (low, a), (high, b) in zip(HEAT, HEAT[1:]):
        if value <= high:
            t = (value - low) / (high - low)
            return tuple(mix(p, q, t) for p, q in zip(a, b))
    return HEAT[-1][1]


# Most of the paths are close to the edge of the shadow, where the light turns the most
def get_impact(place):
    return MOST * place * place


def make_path(impact):
    """1 / distance at every angle, for light that passes at this distance."""
    u, speed = 0.0, 1.0 / impact
    path = [0.0]
    parts = 6
    step = ANGLE_STEP / parts
    for _ in range(ANGLES):
        for _ in range(parts):
            if 0.0 <= u < 1.0:
                speed += (1.5 * u * u - u) * step / 2
                u += speed * step
                speed += (1.5 * u * u - u) * step / 2
        # Behind the horizon, or away for good
        u = min(max(u, -0.001), 1.0)
        path.append(u)
    return path


def make_paths():
    return [make_path(max(get_impact(i / PATHS), 0.01)) for i in range(PATHS + 1)]


def look_up(impact, angle):
    place = math.sqrt(impact / MOST) * PATHS
    turn = angle / ANGLE_STEP
    i, j = int(place), int(turn)
    if i >= PATHS or j >= ANGLES:
        return 0.0
    a, b = _paths[i], _paths[i + 1]
    t, s = place - i, turn - j
    return mix(mix(a[j], a[j + 1], s), mix(b[j], b[j + 1], s), t)


def get_gas(distance, angle):
    """How hot the disk is at a place, and how much it covers."""
    # Straight behind the hole it ends earlier, or the arch above the shadow would be too high,
    # and in front it is colder, or there would be a white line across the shadow
    front = math.sin(angle)
    outer = mix(OUTER, BEHIND, smooth(0.0, 1.0, -front))
    away = math.log(distance / INNER)
    # Long threads that wind themselves up on their way in
    turn = angle / math.tau + away * 0.16
    bend = noise(turn * 6, away * 3.0 + 50, 6) - 0.5
    line = away + bend * 0.22
    wide = noise(turn * 5, line * 7.0, 5)
    thread = noise(turn * 9 + 3, line * 24.0 + 90, 9)
    hair = noise(turn * 14 + 5, line * 70.0 + 30, 14)
    streaks = wide * 0.48 + thread * 0.38 + hair * 0.14

    part = (distance - INNER) / (outer - INNER)
    heat = 0.92 * math.exp(-part * 4.2) + 0.34 * (1.0 - part * 0.8)
    rough = smooth(0.0, 0.25, part)
    heat *= 1.0 + (streaks - 0.5) * mix(0.5, 1.6, rough)

    heat *= 1.0 - 0.5 * smooth(-0.1, 0.6, front)

    # The outer edge is torn
    edge = 1.0 - smooth(0.45, 1.0, part + (streaks - 0.5) * 0.4)
    start = smooth(0.0, 0.03, part)
    cover = start * edge * mix(0.97, 0.62 + 0.65 * streaks, rough)
    return heat * mix(0.6, 1.0, edge), min(max(cover, 0.0), 1.0)


def trace(x, y):
    """Color (already multiplied) and cover of one ray, in shadows from the middle."""
    x, y = x * math.cos(LEAN) + y * math.sin(LEAN), y * math.cos(LEAN) - x * math.sin(LEAN)
    away = math.hypot(x, y)
    impact = max(away * SHADOW, 0.02)
    cos, sin = x / max(away, 1e-6), y / max(away, 1e-6)
    red = green = blue = cover = 0.0

    # The light crosses the disk once every half turn around the hole
    crossing = math.atan2(math.tan(ABOVE), -sin)
    for order in range(TURNS):
        u = look_up(impact, crossing + order * math.pi)
        if u <= 0.0 or u >= 1.0:
            break
        distance = 1.0 / u
        if INNER < distance < OUTER:
            angle = crossing + order * math.pi
            place_x = math.sin(angle) * cos
            place_z = math.cos(angle) * math.cos(ABOVE) - math.sin(angle) * sin * math.sin(ABOVE)
            heat, gas = get_gas(distance, math.atan2(place_z, place_x) % math.tau)
            if order > 0:
                heat *= 0.92
            color = get_heat(heat)
            left = (1.0 - cover) * gas
            red += color[0] * left
            green += color[1] * left
            blue += color[2] * left
            cover += left

    if away < 1.0:
        # Nothing shines through the shadow
        return red, green, blue, 1.0

    left = 1.0 - cover

    # A faint ring far outside, brown on its inside and blue-gray on its outside
    ring = math.exp(-((away - 1.74) / 0.11) ** 2)
    warm = math.exp(-((away - 1.60) / 0.07) ** 2)
    glow = 0.30 * math.exp(-(away - 1.0) * 5.0)
    red += left * (0.10 * ring + 0.10 * warm + glow)
    green += left * (0.125 * ring + 0.055 * warm + glow * 0.5)
    blue += left * (0.15 * ring + 0.035 * warm + glow * 0.22)

    # Dark around it, so that the clouds behind it don't wash it out
    dark = 0.9 * (1.0 - smooth(1.5, 2.2, away))
    cover += left * max(dark, 0.9 * ring)

    # Light needs a cover too, or it can't be saved
    cover = max(cover, red, green, blue)
    return red, green, blue, cover


def start_worker(paths):
    global _paths
    _paths = paths


def make_row(job):
    y, width = job
    height = width // 2
    row = bytearray([0])
    for x in range(width):
        red = green = blue = cover = 0.0
        for i in range(RAYS * RAYS):
            px = (x + (i % RAYS + 0.5) / RAYS) / width * 2.0 - 1.0
            py = 1.0 - (y + (i // RAYS + 0.5) / RAYS) / height * 2.0
            r, g, b, a = trace(px * REACH, py * REACH / 2.0)
            red, green, blue, cover = red + r, green + g, blue + b, cover + a
        # The edge of the picture is empty, so that it never ends in a line
        border = 1.0 - smooth(0.92, 0.995, max(abs(x / width * 2 - 1), abs(y / height * 2 - 1)))
        alpha = cover / RAYS ** 2
        parts = [min(part / max(cover, 1e-6), 1.0) for part in (red, green, blue)]
        row += bytes(int(part * 255 + 0.5) for part in parts)
        row.append(int(min(alpha * border, 1.0) * 255 + 0.5))
    return bytes(row)


def save(path, width, rows):
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    header = struct.pack(">IIBBBBB", width, len(rows), 8, 6, 0, 0, 0)
    with open(path, "wb") as file:
        file.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header)
                   + chunk(b"IDAT", zlib.compress(b"".join(rows), 9)) + chunk(b"IEND", b""))


def main():
    path = sys.argv[1] if len(sys.argv) > 1 else FILE
    width = int(sys.argv[2]) if len(sys.argv) > 2 else WIDTH
    with Pool(initializer=start_worker, initargs=(make_paths(),)) as pool:
        rows = pool.map(make_row, [(y, width) for y in range(width // 2)], chunksize=4)
    save(path, width, rows)


if __name__ == "__main__":
    main()
