"""Draws the sheets about the precursors: the Relic, the three Echo weapons and the Caretakers.

The pictures themselves come from tools/make_precursors.py, and here Midnight has seven lamps. Needs Edge or Chrome, like make_boss_fights.py.
Run it again after changing something: python concepts/make_precursors.py
With names it only makes those sheets: python concepts/make_precursors.py layout fight
"""

import math
import os
import sys
from pathlib import Path

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "tools"))

import make_boss
import make_pictures
import make_precursors
import make_workshop
import make_boss_fights as fights
from make_boss_fights import Picture, PLAYERS, RED, PALE, SAFE, GOLD

OUT = os.path.join(HERE, "precursors")
NORMAL, LARGE = make_boss.Canvas, 3

SHEET_TINT = "#10212a"


PICTURES = {name: make_precursors.PICTURES[name] for name in (
    "Relic", "Echo_blaster", "Echo_cannon", "Echo_battery", "Tick", "Pendulum", "Sundial", "Hourglass", "Escapement")}
PICTURES["Midnight"] = lambda: make_precursors.midnight(7)


def draw(name):
    make_boss.SPRITES = OUT
    make_boss.Canvas = make_pictures.Canvas = NORMAL
    PICTURES[name]().save(name)

    make_workshop.FineCanvas.scale = LARGE
    make_boss.Canvas = make_pictures.Canvas = make_workshop.FineCanvas
    fine = PICTURES[name]()
    big = NORMAL(fine.w * LARGE, fine.h * LARGE)
    big.rows = fine.rows
    make_boss.SPRITES = os.path.join(OUT, "large")
    big.save(name)
    make_boss.Canvas = make_pictures.Canvas = NORMAL


# =========================
# SHEETS
# =========================

# Place from the middle of the ship, what fits, and where it points when nothing is there
MOUNTS = [(0, 27, "L", 0), (-81, 27, "M", 0), (81, 27, "M", 0), (0, -104, "S", 0), (0, -60, "S", 0), (-43, 114, "S", 180), (43, 114, "S", 180)]
GUNS = ["Echo_battery", "Echo_cannon", "Echo_cannon"] + ["Echo_blaster"] * 4
OFFSET = {"S": 11.5, "M": 15.5, "L": 20}
COLOR = {"S": "#8ff29a", "M": "#66d9ff", "L": "#ffb066"}
ECHO = "#7fe6f5"


def turned(x, y, turn):
    a = math.radians(turn)
    return x * math.cos(a) - y * math.sin(a), x * math.sin(a) + y * math.cos(a)


def thing(p, name, x, y, size=1.0, turn=0.0, look=""):
    p.sprite("large/" + name, x, y, size / LARGE, turn, look)


def armed(p, x, y, size, turn=0.0, aim=None, player=None):
    look = f"filter: drop-shadow(0 0 2px {PLAYERS[player]})" if player is not None else ""
    if player is not None:
        p.glow(x, y, 190 * size, PLAYERS[player], 0.13)
    thing(p, "Relic", x, y, size, turn, f'style="{look}"')
    for i, ((mx, my, slot, rest), gun) in enumerate(zip(MOUNTS, GUNS)):
        way = aim if aim is not None and i < 3 else rest
        ox, oy = turned(0, -OFFSET[slot], way)
        dx, dy = turned((mx + ox) * size, (my + oy) * size, turn)
        thing(p, gun, x + dx, y + dy, size, turn + way)


def ghost(p, name, x, y, size, turn, color=ECHO, strength=0.35):
    thing(p, name, x, y, size, turn, f'opacity="{strength}" style="filter: grayscale(1) brightness(1.6) drop-shadow(0 0 3px {color})"')


def layout():
    p = Picture(5, SHEET_TINT, 1152, 720)
    p.title("The Relic: 1 large, 2 medium, 4 small", 24, 40, 24)
    size, x, y = 1.75, 300, 385
    thing(p, "Relic", x, y, size)
    for mx, my, slot, _ in MOUNTS:
        r = {"S": 13, "M": 18, "L": 23}[slot]
        p.add(f'<circle cx="{x + mx * size}" cy="{y + my * size}" r="{r}" fill="#05070e" fill-opacity="0.72" stroke="{COLOR[slot]}" stroke-width="2.5"/>')
        p.add(f'<text x="{x + mx * size}" y="{y + my * size + 6}" font-size="17" font-weight="600" fill="{COLOR[slot]}" text-anchor="middle" class="t">{slot}</text>')
    armed(p, 840, 385, size)
    p.label(560, 130, "Two small guns\non the bow", (322, 215), COLOR["S"], "middle")
    p.label(560, 330, "The large one sits\nin a broken ring", (345, 424), COLOR["L"], "middle")
    p.label(560, 520, "A medium one on\neach crescent", (460, 440), COLOR["M"], "middle")
    p.label(560, 660, "Two small ones\nwatch the stern", (392, 588), COLOR["S"], "middle")
    p.save("Layout_Relic")


def sizes():
    p = Picture(20, SHEET_TINT, 1152, 520)
    p.title("True sizes", 24, 38, 22)
    items = (("Interceptor", "Interceptor"), ("Wraith", "Wraith"), ("Reactor", "Reactor"), ("Relic", "Relic"), ("Juggernaut", "Juggernaut"),
             ("Broadside", "Broadside"), ("Dreadnought", "Dreadnought"))
    wide = [p.file(name)[1] for name, _ in items]
    scale = min(1.0, 1040 / sum(wide))
    gap = (1112 - sum(wide) * scale) / (len(items) - 1)
    x = 20
    for (name, text), w in zip(items, wide):
        w *= scale
        if name == "Relic":
            thing(p, name, x + w / 2, 460 - p.file(name)[2] * scale / 2, scale)
        else:
            p.sprite(name, x + w / 2, 460 - p.file(name)[2] * scale / 2, scale, 0, 'style="filter: brightness(1.6)"')
        p.label(x + w / 2, 495, text, None, "#ffffff" if name == "Relic" else "#94a8c4", "middle", 16)
        x += w + gap
    p.save("Sizes")


def bolt(p, x, y, angle, size=1.0, strength=1.0):
    p.glow(x, y, 20 * size, ECHO, 0.55 * strength)
    p.shot(x, y, angle, 13 * size, ECHO, 4.5 * size)


def weapons():
    p = Picture(11, SHEET_TINT, 1152, 640)
    p.title("The Echo weapons: every shot happens more than once")
    rows = (("Echo_blaster", "Echo blaster", "Small", 150), ("Echo_cannon", "Echo cannon", "Medium", 325), ("Echo_battery", "Echo battery", "Large", 520))
    for name, text, size, y in rows:
        thing(p, name, 90, y, 2.0)
        p.label(160, y - 6, text, None, "#ffffff", "start", 21)
        p.label(160, y + 20, size, None, COLOR[size[0]], "start", 16)
    for y in (232, 415):
        p.line(30, y, 1122, y, "#4a6a90", 1.2, 'opacity="0.6"')

    # Out and back again
    thing(p, "Echo_blaster", 430, 150, 1.5, 90)
    p.curve([(465, 143), (700, 122), (930, 122), (985, 150), (930, 178), (700, 178), (465, 157)], ECHO, 1.8, 'opacity="0.55" stroke-dasharray="7 6"')
    for x in (610, 720, 830):
        p.sprite("Drone", x, 150, 0.62, 270)
    bolt(p, 770, 121, 0)
    bolt(p, 560, 172, 180, 0.8, 0.7)
    p.label(1010, 128, "It goes through\neverything, turns\naround and does\nit again", None, PALE, "start", 14)

    # Where the ship was, the shot comes again
    for y, times, name in ((325, 1, "Echo_cannon"), (520, 2, "Echo_battery")):
        places = [(430 + 88 * i, y + 38 - 38 * i) for i in range(times + 1)]
        for i, (gx, gy) in enumerate(places):
            now = i == times
            if now:
                thing(p, name, gx, gy, 1.35, 90)
            else:
                ghost(p, name, gx, gy, 1.35, 90)
            ahead = 740 + 55 * i
            p.line(gx + 42, gy, ahead - 24, gy, ECHO, 1.4, f'opacity="{0.55 if now else 0.3}" stroke-dasharray="6 6"')
            bolt(p, ahead, gy, 0, 1.0 if name == "Echo_cannon" else 1.5, 1 if now else 0.7)
        p.sprite("Monitor" if times == 1 else "Cruiser", 950, y + 4, 0.62 if times == 1 else 0.4, 270)
        p.label(1032, y - 12, "2 seconds later\nthe same shot,\nfor nothing" if times == 1 else "After 2 seconds,\nand once more\nafter 4", None, PALE, "start", 14)
    p.save("Echo_weapons")


def caretakers():
    p = Picture(31, "#1c1418", 1320, 640)
    p.title("The Caretakers, in true size next to an Interceptor and the Relic")
    items = (("Tick", 55, 1), ("Pendulum", 165, 1), ("Sundial", 335, 1), ("Hourglass", 525, 1), ("Escapement", 760, 1))
    for name, x, size in items:
        thing(p, name, x, 190, size)
        p.label(x, 350, name, None, "#ffffff", "middle", 17)
    for name, x, text in (("Interceptor", 130, "Interceptor"),):
        p.sprite(name, x, 480, 1, 0, 'style="filter: brightness(1.6)"')
        p.label(x, 622, text, None, "#94a8c4", "middle", 16)
    thing(p, "Relic", 330, 470, 0.8)
    p.label(330, 622, "Relic (at 80%)", None, "#94a8c4", "middle", 16)
    thing(p, "Midnight", 1120, 320, 1)
    p.label(1120, 582, "Midnight, the elite", None, "#ffffff", "middle", 17)
    p.label(560, 440, "Rare ones: Hourglass and Escapement.\nAll of them glow red, and their hull is\ndark, so that nobody takes the Relic\nfor one of them.", None, PALE, "start", 15)
    p.save("Caretakers")


def fight():
    p = Picture(44, "#1c1418")
    p.panels(["1  A Pendulum swings its beam, and you dodge", "2  Three seconds later it happens again, where it was"])
    for half in (0, 576):
        p.begin(half, 0, 575, 648)
        x, y = half + 300, 170
        ship_x, ship_y = half + (165 if half == 0 else 395), (470 if half == 0 else 480)
        if half == 0:
            p.cone(x, y + 20, 430, 90, 35, "#ff4a38", 0.12)
            p.line(x, y + 24, x - 215, y + 395, "#ff4a38", 9, 'opacity="0.45"')
            p.line(x, y + 24, x - 215, y + 395, "#fff0e0", 3)
            p.arc(x, y, 330, 112, 72, RED, 3, 'stroke-dasharray="8 6"')
            thing(p, "Pendulum", x, y, 0.8, 200)
        else:
            nx = x - 150
            p.cone(x, y + 20, 430, 90, 35, "#ff4a38", 0.08)
            p.line(x, y + 24, x + 60, y + 440, "#ff4a38", 8, 'opacity="0.35"')
            p.line(x, y + 24, x + 60, y + 440, "#ffd0c0", 2.4, 'opacity="0.8"')
            ghost(p, "Pendulum", x, y, 0.8, 175, "#ff4a38", 0.4)
            thing(p, "Pendulum", nx, y - 10, 0.8, 165)
        p.ship("Interceptor", ship_x + (250 if half == 0 else -185), ship_y + (10 if half == 0 else 20), 0.5, 80 if half == 0 else 250, 0)
        p.end()
    p.label(30, 110, "The beam sweeps\nfrom one side to\nthe other", (212, 330), PALE)
    p.label(395, 590, "Cross behind it", (415, 512), PLAYERS[0])
    p.label(1000, 110, "A red afterimage\nstays, and swings\nthe same beam", (905, 165), RED)
    p.label(960, 560, "Whoever comes back\ngets hit", (930, 500), RED)
    p.label(610, 590, "Now also watch the real one", (690, 230), PALE)
    p.save("Fight_Echo")


def fight_midnight():
    p = Picture(52, "#1c1418")
    x, y = 640, 290
    spots = [(220, 180, 120), (330, 520, 40), (960, 540, -40), (1010, 150, 240), (470, 130, 160), (180, 400, 90)]
    for i, (gx, gy, turn) in enumerate(spots):
        ghost(p, "Tick", gx, gy, 1.1, turn, "#ff4a38", 0.75)
        p.arc(gx, gy, 38, 0, 360, RED, 1.6, 'opacity="0.7" stroke-dasharray="5 5"')
    p.glow(x, y, 210, "#ff4a38", 0.14)
    thing(p, "Midnight", x, y, 0.85)
    armed(p, 380, 350, 0.42, 70, 10, 0)
    p.ship("Broadside", 860, 520, 0.42, 300, 1)
    p.shot(906, 532, 12, 9, PLAYERS[1], 3)
    p.title("Midnight: everything it has fired comes back at twelve")
    p.label(790, 70, "Seven of twelve lamps are lit.\nOne more every 8 seconds", (735, 150), PALE)
    p.label(40, 590, "Each afterimage is one of its attacks.\nFly through it or shoot it, and it is gone", (300, 535), RED)
    p.label(1125, 610, "Someone has to clean up,\nor all of them fire at once", (985, 560), PLAYERS[1], "end")
    p.save("Fight_Midnight")


SHEETS = {"layout": layout, "sizes": sizes, "weapons": weapons, "caretakers": caretakers, "fight": fight, "midnight": fight_midnight}

if __name__ == "__main__":
    from concurrent.futures import ThreadPoolExecutor
    from multiprocessing import Pool

    os.makedirs(os.path.join(OUT, "large"), exist_ok=True)
    fights.OUT = Path(OUT)

    # With names it only makes those sheets, and doesn't draw the pictures again
    if len(sys.argv) == 1:
        with Pool(4) as pool:
            pool.map(draw, PICTURES, 1)

    with ThreadPoolExecutor(3) as pool:
        for done in [pool.submit(SHEETS[key]) for key in sys.argv[1:] or SHEETS]:
            done.result()
