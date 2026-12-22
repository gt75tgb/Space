"""Draws the two Reavers that are not in the game yet. The others are in
tools/make_pictures.py.

This folder has a .gdignore, so Godot doesn't import any of it.
Run it again after changing something: python concepts/make_reavers.py
"""

import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "tools"))

import make_boss
from make_pictures import (
    BLACK, D2, D3, D4, L1, R1, R2, R3, HOT, WARM, S3, S4, U2, U3, U4, P1, P2, K1, K2, K3, WHITE,
    Canvas, both, both_rect, grate, middle, on_hull, outlined, weld)


def ram(lit=False):
    """The heavy one, behind a piece of armor from somebody else's ship."""
    c = Canvas(72, 76)
    both(c, [(26, 30), (9, 38), (7, 60), (15, 64), (28, 54)], BLACK)
    both(c, [(26, 33), (12, 40), (10, 57), (15, 60), (27, 52)], D3)
    both(c, [(26, 33), (12, 40), (12, 43), (26, 37)], L1)
    outlined(c, [(0, 18), (12, 22), (15, 40), (13, 62), (0, 64)], D4, None, D2, 2)
    grate(c, 29, 42, 14, 18, HOT if lit else R1, 5)
    c.circle(36, 33, 6, BLACK)
    c.circle(36, 33, 4.5, HOT if lit else R2)
    c.circle(36, 33, 2, WHITE if lit else WARM)
    # The plate in front
    half = [(0, 2), (14, 4), (28, 13), (33, 24), (28, 27), (16, 19), (0, 16)]
    outlined(c, half, S4, None, None, 2)
    middle(c, [(0, 4), (13, 6), (26, 14), (27, 16), (13, 9), (0, 7)], WARM if lit else K2)
    on_hull(c, lambda p: [p.poly([(x, 8), (x + 7, 8), (x + 1, 28), (x - 6, 28)], P1) for x in (16, 52)])
    on_hull(c, lambda p: p.poly([(40, 6), (50, 8), (45, 20), (38, 18)], U3))
    weld(c, (39, 8), (37, 17), P2)
    # Two engines
    for x in (17, 55):
        c.rect(x - 7, 46, 14, 26, BLACK)
        c.rect(x - 5, 48, 10, 18, U2)
        c.rect(x - 5, 48, 10, 3, U4)
        c.rect(x - 5, 56, 10, 2, P1)
        c.rect(x - 5, 66, 10, 5, WARM if lit else HOT)
        c.rect(x - 2, 67, 4, 4, WHITE if lit else WARM)
    return c


def grappler():
    """Shoots a hook on a cable, and then pulls."""
    c = Canvas(62, 70)
    both(c, [(24, 30), (7, 40), (3, 60), (10, 62), (26, 52)], BLACK)
    both(c, [(24, 33), (9, 42), (6, 58), (9, 59), (25, 49)], D3)
    both(c, [(24, 33), (9, 42), (9, 45), (25, 37)], L1)
    outlined(c, [(0, 20), (9, 23), (13, 34), (11, 56), (0, 60)], D4, None, D2, 2)
    on_hull(c, lambda p: p.rect(18, 44, 12, 18, S3))
    weld(c, (19, 44), (30, 44), P1)
    # The winch with its cable
    c.circle(31, 40, 10, BLACK)
    c.circle(31, 40, 8.5, U3)
    for radius, color in ((7, K1), (5.5, K2), (4.5, K1), (3.2, K2), (2, R3)):
        c.circle(31, 40, radius, color)
    # The hook
    c.rect(29, 12, 4, 20, BLACK)
    c.rect(30, 12, 2, 20, K2)
    both(c, [(31, 0), (27, 8), (17, 4), (14, 14), (18, 19), (19, 11), (28, 14), (31, 14)], BLACK)
    both(c, [(31, 3), (28, 10), (18, 6), (16, 13), (18, 16), (19, 9), (28, 12), (31, 12)], K3)
    c.rect(26, 23, 10, 4, BLACK)
    c.rect(27, 24, 8, 2, P2)
    both_rect(c, 21, 58, 8, 8, BLACK)
    both_rect(c, 22, 61, 6, 4, HOT)
    return c


if __name__ == "__main__":
    make_boss.SPRITES = os.path.join(HERE, "reavers")
    for name, picture in {"Ram": ram(), "Ram_lit": ram(True), "Grappler": grappler()}.items():
        picture.save(name)
