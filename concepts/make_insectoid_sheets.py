"""Puts the ships from make_insectoids.py together on one page, next to the ships of the players.

Needs Edge or Chrome, like make_boss_fights.py. Run it after make_insectoids.py:
python concepts/make_insectoid_sheets.py
"""

from pathlib import Path

import make_boss_fights as fights
import make_insectoids as ships
from make_boss_fights import Picture

fights.OUT = Path(ships.OUT)

# Place and size on the page, and what it is
ROWS = (("Barb", 130, 300, 1.7, "Fighter"), ("Sickle", 350, 300, 1.7, "Attack ship"), ("Pincer", 640, 300, 1.5, "Frigate"),
        ("Husk", 1000, 300, 1.4, "Shield ship"), ("Spindle", 1290, 300, 1.2, "Artillery"),
        ("Harrow", 400, 790, 1.2, "Carrier"), ("Maw", 1060, 780, 0.79, "Flagship"))


def fleet(folder, name, title):
    p = Picture(11, "#0c2230", 1440, 1420)
    p.title(title, 28, 46, 28)
    for ship, x, y, size, line in ROWS:
        p.sprite(folder + ship, x, y, size * p.file(ship)[1] / p.file(folder + ship)[1])
        below = y + p.file(ship)[2] * size / 2 + 8
        p.label(x, below + 18, ship, None, "#fff", "middle", 20)
        p.label(x, below + 38, line, None, "#b9c7dd", "middle", 15)
    p.add('<rect x="0" y="1098" width="1440" height="322" fill="#05070e" opacity="0.6"/>')
    p.label(28, 1126, "True sizes", None, "#94a8c4", size=16)
    things, s, base = ["Interceptor", "Ship.png"] + [row[0] for row in ROWS], 0.38, 1386
    wide = [p.file(thing)[1] * s for thing in things]
    gap, x = (1360 - sum(wide)) / (len(things) - 1), 40
    for thing, w in zip(things, wide):
        is_own = thing in ("Interceptor", "Ship.png")
        path = thing if is_own else folder + thing
        p.sprite(path, x + w / 2, base - p.file(thing)[2] * s / 2, w / p.file(path)[1], 0, 'style="filter: brightness(1.6)"' if is_own else "")
        p.label(x + w / 2, 1408, {"Ship.png": "Hauler"}.get(thing, thing), None, "#94a8c4" if is_own else "#fff", "middle", 14)
        x += w + gap
    p.save(name)


if __name__ == "__main__":
    fleet("large/", "Fleet", "Insectoid ships")
    fleet("workshop/", "Pencil_style", "The same ones in the Workshop style")
