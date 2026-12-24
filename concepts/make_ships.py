"""Draws the sheets about the two big ships, the Mothership and the Dreadnought.

The mounts here are the same numbers as in their scenes. Needs Edge or Chrome,
like make_boss_fights.py. This folder has a .gdignore, so Godot doesn't import any of it.
Run it again after changing something: python concepts/make_ships.py
"""

import math
import os
import sys
from pathlib import Path

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "tools"))

import make_boss
import make_pictures
import make_workshop
import make_boss_fights as fights
from make_boss_fights import Picture, PLAYERS, RED, PALE, SAFE, GOLD

OUT = os.path.join(HERE, "ships")
NORMAL, LARGE = make_boss.Canvas, 3


# The ships are in the game now, so tools/make_pictures.py draws them
PICTURES = {name: make_pictures.PICTURES[name] for name in ("Mothership", "Dreadnought")}

# Place from the middle of the ship, what fits, and where it points when nothing is there
MOUNTS = {
    "Mothership": [(-34, 0, "H", 0), (34, 0, "H", 0), (-34, 66, "H", 0), (34, 66, "H", 0), (0, -84, "M", 0),
                   (-54, -146, "S", 0), (54, -146, "S", 0), (-82, -67, "S", -90), (82, -67, "S", 90), (-82, -5, "S", -90),
                   (82, -5, "S", 90), (-82, 57, "S", -90), (82, 57, "S", 90), (-52, 143, "S", 180), (52, 143, "S", 180)],
    "Dreadnought": [(-50, -62, "L", -90), (50, -62, "L", 90), (-50, 62, "L", -90), (50, 62, "L", 90),
                    (-20, -122, "S", 0), (20, -122, "S", 0), (-28, 160, "S", 180), (28, 160, "S", 180)],
}
GUNS = {
    "Mothership": ["Bomber_deck", "Bomber_deck", "Fighter_hangar", "Fighter_hangar", "Salvo_cannon"] + ["Pulse_blaster", "Static_coil"] * 5,
    "Dreadnought": ["Main_battery"] * 4 + ["Pulse_blaster"] * 4,
}
OFFSET = {"S": 11.5, "M": 15.5, "L": 20, "H": 0}
COLOR = {"S": "#8ff29a", "M": "#66d9ff", "L": "#ffb066", "H": "#c9a6ff"}
CLOSE = "large/"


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

    make_workshop.SPRITES, make_workshop.OUT = OUT, os.path.join(OUT, "workshop")
    make_pictures.PICTURES.update(PICTURES)
    make_workshop.save(name + ".png", *make_workshop.draw_picture(name + ".png"))
    os.remove(os.path.join(OUT, "workshop", name + ".png.import"))


# =========================
# SHEETS
# =========================


def turned(x, y, turn):
    a = math.radians(turn)
    return x * math.cos(a) - y * math.sin(a), x * math.sin(a) + y * math.cos(a)


def armed(p, name, x, y, size, turn=0.0, aims=None, player=None, folder=CLOSE, bright=1.5):
    """The ship with its weapons. Aims says where the first ones point, seen from the ship."""
    width = p.file(name)[1]
    look = f"filter: brightness({bright})" + (f" drop-shadow(0 0 2px {PLAYERS[player]})" if player is not None else "")
    if player is not None:
        p.glow(x, y, 210 * size, PLAYERS[player], 0.13)
    p.sprite(folder + name, x, y, size * width / p.file(folder + name)[1], turn, f'style="{look}"')
    for i, ((mx, my, slot, rest), gun) in enumerate(zip(MOUNTS[name], GUNS[name])):
        way = aims[i] if aims and i < len(aims) else rest
        ox, oy = turned(0, -OFFSET[slot], way)
        dx, dy = turned((mx + ox) * size, (my + oy) * size, turn)
        gun_file = ("workshop/" if folder == "workshop/" else "") + gun
        p.sprite(gun_file, x + dx, y + dy, size * p.file(gun)[1] / p.file(gun_file)[1], turn + way, 'style="filter: brightness(1.35)"')


def marks(p, name, x, y, size):
    for mx, my, slot, _ in MOUNTS[name]:
        r = {"S": 13, "M": 17, "L": 21, "H": 18}[slot]
        p.add(f'<circle cx="{x + mx * size}" cy="{y + my * size}" r="{r}" fill="#05070e" fill-opacity="0.72" stroke="{COLOR[slot]}" stroke-width="2.5"/>')
        p.add(f'<text x="{x + mx * size}" y="{y + my * size + 6}" font-size="17" font-weight="600" fill="{COLOR[slot]}" text-anchor="middle" class="t">{slot}</text>')


def layout(name, title, tint):
    p = Picture(5, tint, 1152, 720)
    p.title(title, 24, 40, 24)
    size = 1.45
    p.sprite(CLOSE + name, 290, 382, size / LARGE, 0, 'style="filter: brightness(1.5)"')
    marks(p, name, 290, 382, size)
    if name == "Dreadnought":
        for side in (-1, 1):
            p.cone(850, 382, 285, 90 - 90 * side, 60, "#ffb066", 0.22)
            for edge in (-60, 60):
                a = math.radians(90 - 90 * side + edge)
                p.line(850, 382, 850 + math.cos(a) * 285, 382 + math.sin(a) * 285, "#ffb066", 1.4, 'opacity="0.7" stroke-dasharray="6 5"')
        p.label(850, 100, "60° without a big gun", None, "#ff8c78", "middle")
        p.label(850, 692, "60° without a big gun", None, "#ff8c78", "middle")
        p.label(1010, 540, "Two big guns", None, "#ffb066")
        p.label(690, 540, "Two big guns", None, "#ffb066", "end")
    armed(p, name, 850, 382, 1.2 if name == "Dreadnought" else size)
    p.save("Layout_" + name)


def sizes(folder, name, title):
    p = Picture(20, "#0d1a2c", 1300, 560)
    p.title(title, 24, 38, 22)
    items = (("Interceptor", "Interceptor"), ("Ship.png", "Hauler"), ("Nest", "Nest"), ("Mothership", "Mothership"),
             ("Broadside", "Broadside"), ("Dreadnought", "Dreadnought"), ("Juggernaut", "Juggernaut"), ("Vanguard", "The Vanguard (boss)"))
    scale, base = 0.98, 490
    wide = [p.file(picture)[1] * scale for picture, _ in items]
    scale *= min(1, 1180 / (sum(wide) + 7 * 14))
    wide = [p.file(picture)[1] * scale for picture, _ in items]
    gap = (1250 - sum(wide)) / (len(items) - 1)
    x = 25
    for (picture, text), w in zip(items, wide):
        is_new = picture in PICTURES
        path = folder + picture
        p.sprite(path, x + w / 2, base - p.file(picture)[2] * scale / 2, w / p.file(path)[1], 0,
                 "" if folder == "workshop/" or picture == "Vanguard" else 'style="filter: brightness(1.5)"')
        p.label(x + w / 2, 528, text, None, "#ffffff" if is_new else "#94a8c4", "middle", 16)
        x += w + gap
    p.save(name)


def fight_mothership():
    p = Picture(8, "#0d1a2c")
    x, y = 330, 380
    p.rock(105, 575, 42)
    # Bombers at the big one
    p.sprite("Monitor", 905, 190, 0.62, 215)
    p.sprite("Drone", 650, 330, 0.7, 230)
    p.sprite("Drone", 700, 372, 0.7, 240)
    p.sprite("Drone", 612, 385, 0.7, 250)
    p.wing("Own_bomber", 735, 210, 88, 8, 0.95)
    p.curve([(x + 40, y - 60), (470, 230), (660, 205)], PLAYERS[0], 1.6, 'opacity="0.5" stroke-dasharray="7 6"')
    p.swords(905, 88, 13)
    for dx, dy in ((0, 0), (18, 22), (-20, 14)):
        p.shot(805 + dx, 204 + dy, 0, 8, "#ffb066", 3)
    p.blast(862, 212, 17)
    # Fighters around the friend
    p.ship("Broadside", 770, 500, 0.4, 70, 1)
    for i in range(6):
        a = i * math.tau / 6 + 0.3
        p.sprite("Own_fighter", 770 + math.cos(a) * 112, 500 + math.sin(a) * 94, 1.0, math.degrees(a) + 180)
    p.shield_mark(770, 392, 11, PLAYERS[0])
    armed(p, "Mothership", x, y, 0.62, 62, [0, 0, 0, 0, 4] + [15, 8, -60, 20, -80, 30, -100, 50, 180, 120], 0)
    for tx, ty in ((590, 384), (632, 334), (520, 372)):
        p.shot(tx - 60, ty + 4, -8, 9, "#66d9ff", 2.5)
    p.title("The Mothership: four hangars, and two wings out at once")
    p.label(560, 78, "A wing of bombers\nattacks the big one", (690, 172), PALE, "end")
    p.label(905, 610, "A wing of fighters\nguards a friend", (815, 580), PLAYERS[1])
    p.label(40, 130, "Two hangars wait.\nAn order calls their\nwing, and another lands", (292, 396), PALE)
    p.label(430, 560, "Ten small guns, but\nonly one to aim", (372, 440), PLAYERS[0])
    p.save("Fight_Mothership")


def fight_dreadnought():
    p = Picture(9, "#26120f")
    p.panels(["1  Fire one side, and swing the bow across", "2  Fire the other side while the first one loads"])
    for half, turn, side in ((0, -36, 1), (576, 36, -1)):
        x, y, ex, ey = half + 288, 440, half + 288, 160
        p.begin(half, 0, 575, 648)
        for way in (1, -1):
            strength = 0.32 if way == side else 0.07
            p.cone(x, y, 400, turn - 90 + 90 * way, 60, "#ffb066", strength)
        p.sprite("Cruiser", ex, ey, 0.52, 180)
        aims = []
        for mx, my, slot, rest in MOUNTS["Dreadnought"][:4]:
            gx, gy = turned(mx * 0.5, my * 0.5, turn)
            to = math.degrees(math.atan2(ey - y - gy, ex - x - gx)) + 90 - turn
            to = (to + 180) % 360 - 180
            aims.append(to if mx * side > 0 else rest + 60 * (1 if mx < 0 else -1))
            if mx * side > 0:
                start = (x + gx, y + gy)
                length = math.dist(start, (ex, ey))
                for part, off in ((0.42, -9), (0.45, 0), (0.42, 9), (0.66, -7), (0.69, 1), (0.66, 8)):
                    p.shot(start[0] + (ex - start[0]) * part + off, start[1] + (ey - start[1]) * part, math.degrees(math.atan2(ey - start[1], ex - start[0])), 7, "#ff9a4a", 3)
                mxx, myy = start[0] + (ex - start[0]) * 34 / length, start[1] + (ey - start[1]) * 34 / length
                p.glow(mxx, myy, 20, "#ff9a4a", 0.9)
        armed(p, "Dreadnought", x, y, 0.5, turn, aims, 1)
        p.blast(ex + 14 * side, ey + 24, 19)
        p.end()
    p.arc(288, 440, 178, -118, -66, GOLD, 3)
    p.curve([(349, 266), (361, 278), (343, 284)], GOLD, 3)
    p.label(395, 300, "Swing 60° or more", None, GOLD)
    p.label(26, 575, "These two are loading", (210, 470), PALE)
    p.label(1130, 575, "Nothing big can fire straight\nahead or behind", None, RED, "end")
    p.save("Fight_Dreadnought")


SHEETS = {
    "layout_m": lambda: layout("Mothership", "The Mothership: 4 hangars, 1 medium, 10 small", "#0d1a2c"),
    "layout_d": lambda: layout("Dreadnought", "The Dreadnought: 4 large, 4 small", "#26120f"),
    "sizes": lambda: sizes("", "Sizes", "True sizes"),
    "pencil": lambda: sizes("workshop/", "Pencil_style", "The same in the Workshop style"),
    "fight_m": fight_mothership,
    "fight_d": fight_dreadnought,
}

if __name__ == "__main__":
    from concurrent.futures import ThreadPoolExecutor
    from multiprocessing import Pool

    for folder in ("large", "workshop"):
        os.makedirs(os.path.join(OUT, folder), exist_ok=True)
    fights.OUT = Path(OUT)

    # With names it only makes those sheets, and doesn't draw the ships again
    if len(sys.argv) == 1:
        with Pool(2) as pool:
            pool.map(draw, PICTURES, 1)

    # A few at once, because the browser takes 2 seconds for each. Not more, they are heavy.
    with ThreadPoolExecutor(4) as pool:
        for done in [pool.submit(SHEETS[key]) for key in sys.argv[1:] or SHEETS]:
            done.result()
