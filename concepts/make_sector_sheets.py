"""Puts the enemies from make_sector_enemies.py together: a sheet for every theme with close
pictures and true sizes, a sketch of a fight for each, and one page with all of them.

Needs Edge or Chrome, like make_boss_fights.py. Only to look at, the game uses nothing of it.
Run it again after changing something: python concepts/make_sector_sheets.py
"""

import math
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import make_boss_fights as fights
import make_sector_enemies as enemies
from make_boss_fights import Picture, W, H, RED, HOT, PALE, TEXT, PLAYERS

fights.OUT = OUT = Path(enemies.OUT)
GHOST, FROST, FIRE = "#8fe8dc", "#cfeeff", "#ff8a3a"
CLOSE = "large/"

# Title, what holds it together, background, and one line for each enemy
THEMES = {
    "Brood": ("2A  The Brood", "Living things. Nothing goes to waste: they eat what is left of each other", "#0b2416", (
        ("Mite", "Eats, and grows into a Mantis"), ("Mantis", "Waits behind you, then jumps"), ("Spitter", "Leaves puddles that eat armor"),
        ("Ray", "Flies over you and drops spores"), ("Brooder", "Glues eggs to rocks"), ("Matriarch", "Elite. Three sacks, three kinds of young"))),
    "Drowned": ("2B  The Drowned Fleet", "Ships that sank long ago. They get up again, unless you break the wreck", "#0a2228", (
        ("Wisp", "Wakes a wreck up"), ("Hollow", "Weak, but gets up again"), ("Lamplighter", "Who stands in its light is everybody's target"),
        ("Bell", "Every ring wakes the dead"), ("Drifter", "Swings around its own anchor"), ("Ferryman", "Elite. Collects wrecks and unloads them"))),
    "Winter": ("2C  The Long Winter", "Ice that thinks. Every hit leaves frost on you, and only flying fast shakes it off", "#10233c", (
        ("Splinter", "Six of them aim, then fire in turn"), ("Prism", "Turns one shot of a friend into three"), ("Rime", "Builds a wall of ice behind it"),
        ("Halo", "Four beams that turn slowly"), ("Glacier", "Ice that breaks off in pieces"), ("Winter_queen", "Elite. Six spires that grow back"))),
    "Crown": ("3A  The Crown", "The guard of the emperor. They hold formation and share what hits them", "#2a1016", (
        ("Squire", "Takes hits for somebody bigger"), ("Pikeman", "Never be in front of it"), ("Herald", "Its horn makes all fire at once"),
        ("Organ", "Its shells land row by row"), ("Executioner", "Goes for the weakest of you"), ("Regent", "Elite. Four jewels, four powers"))),
    "Assembly": ("3B  The Assembly", "Machines that build machines. They learn what hurts them", "#1c1d24", (
        ("Cell", "Six of them become one big gun"), ("Metronome", "Jumps on every beat"), ("Magnet", "Bends your shells and missiles"),
        ("Observer", "Looks at you, and copies your weapon"), ("Printer", "Prints what you have destroyed"), ("Architect", "Elite. Builds walls around you"))),
    "Furnace": ("3C  The Furnace", "Whoever lives this close to the sun burns. Fire on your ship goes out when you slow down", "#301308", (
        ("Cinder", "Leaves a burning spot"), ("Salamander", "Breathes fire, and hates its tail"), ("Bellows", "Blows you and the fire away"),
        ("Corona", "Fire on all sides but one"), ("Crucible", "Pours a river of metal"), ("Icarus", "Elite. Six sails feed its gun"))),
}


def name_of(name):
    return name.replace("_", " ")


def sheet(theme):
    title, text, tint, rows = THEMES[theme]
    p = Picture(20, tint, 1560, 1130)
    p.title(title, 28, 46, 30)
    p.label(28, 76, text, None, "#b9c7dd", size=18)
    for i, (name, line) in enumerate(rows):
        x, y = 260 + i % 3 * 520, 262 + i // 3 * 380
        _, w, h = p.file(CLOSE + name)
        size = min(470 / w, 296 / h, 1.4)
        p.sprite(CLOSE + name, x, y, size)
        p.label(x, y + 172, name_of(name), None, "#fff", "middle", 21)
        p.label(x, y + 195, line, None, "#b9c7dd", "middle", 16)
    # The same ones next to the ships of the players
    p.add('<rect x="0" y="862" width="1560" height="268" fill="#05070e" opacity="0.55"/>')
    p.label(28, 888, "True sizes", None, "#94a8c4", size=16)
    s, base = 0.4, 1094
    things = [("Interceptor", 'style="filter: brightness(1.6)"'), ("Ship.png", 'style="filter: brightness(1.6)"')] + [(name, "") for name, _ in rows]
    wide = [p.file(name)[1] * s for name, _ in things]
    gap = (1500 - sum(wide)) / (len(things) - 1)
    x = 30
    for (name, look), w in zip(things, wide):
        h = p.file(name)[2] * s
        p.sprite(CLOSE + name if name in enemies.PICTURES else name, x + w / 2, base - h / 2, s / (enemies.LARGE if name in enemies.PICTURES else 1), 0, look)
        p.label(x + w / 2, 1118, {"Ship.png": "Hauler"}.get(name, name_of(name)), None, "#94a8c4" if look else "#fff", "middle", 14)
        x += w + gap
    p.save(f"Theme_{theme}")


# =========================
# FIGHTS
# =========================


def put(p, name, x, y, size, turn=0.0, look=""):
    """In a sharp version, because it is turned."""
    p.sprite(CLOSE + name, x, y, size / enemies.LARGE, turn, look)


def ring(p, x, y, r, color, width=2.0, more="", fill=0.0):
    p.add(f'<circle cx="{x}" cy="{y}" r="{r}" fill="{color}" fill-opacity="{fill}" stroke="{color}" stroke-width="{width}" {more}/>')


def blob(p, x, y, r, color, strength=0.6, points=14, wild=0.25):
    spots = " ".join(f"{x + math.cos(i * math.tau / points) * r * (1 + p.rng.uniform(-wild, wild)):.1f},{y + math.sin(i * math.tau / points) * r * (1 + p.rng.uniform(-wild, wild)):.1f}" for i in range(points))
    p.add(f'<polygon points="{spots}" fill="{color}" opacity="{strength}" stroke="{color}" stroke-width="6" stroke-linejoin="round"/>')


def flesh(p, x, y, r=17):
    blob(p, x, y, r, "#4a1e34", 1, 11)
    blob(p, x, y, r * 0.7, "#b05460", 1, 9)
    p.add(f'<circle cx="{x - 3}" cy="{y - 3}" r="{r * 0.22}" fill="#e28e84"/>')


def fire(p, x, y, r):
    p.glow(x, y, r * 1.2, "#ff5a10", 0.6)
    for i in range(int(r / 3)):
        a, d = p.rng.uniform(0, math.tau), p.rng.uniform(0, r * 0.8)
        fx, fy, h = x + math.cos(a) * d, y + math.sin(a) * d * 0.7, p.rng.uniform(9, 19)
        p.add(f'<path d="M{fx - 5:.1f},{fy:.1f} Q{fx - 5:.1f},{fy - h * 0.5:.1f} {fx:.1f},{fy - h:.1f} Q{fx + 5:.1f},{fy - h * 0.5:.1f} {fx + 5:.1f},{fy:.1f} Q{fx:.1f},{fy + 5:.1f} {fx - 5:.1f},{fy:.1f}" fill="{p.rng.choice(("#de4e14", "#ff9e30", "#ffe496"))}"/>')


def fight_brood():
    p = Picture(1, THEMES["Brood"][2])
    for x, y, r in ((140, 200, 150), (980, 520, 170), (640, 80, 140)):
        p.cloud(x, y, r, "#2a5a2c")
    p.title("2A  The Brood: whatever dies feeds the others")
    # A rock with eggs, and the one who laid them
    p.rock(955, 180, 74)
    for x, y, r in ((905, 150, 13), (928, 128, 12), (918, 180, 12), (960, 116, 13), (948, 156, 14)):
        ring(p, x, y, r, "#16100f", 3, "", 1)
        ring(p, x, y, r - 3, "#b05460", 2, "", 1)
        ring(p, x + 1, y + 1, 4, "#f55c3e", 1, "", 1)
    p.arc(935, 146, 52, -90, 170, HOT, 4)
    put(p, "Brooder", 1066, 268, 0.62, -120)
    # Flesh, and who eats it
    for x, y in ((232, 232), (292, 292), (196, 306), (560, 300)):
        flesh(p, x, y)
    for x, y, turn in ((200, 212, 120), (262, 262, -40), (222, 330, 210), (322, 262, 230), (170, 270, 80)):
        put(p, "Mite", x, y, 0.95, turn)
    for i in range(3):
        put(p, "Mite", 415 + i * 26, 306 + (i % 2) * 22, 0.95, 88)
    put(p, "Mantis", 112, 420, 0.9, 118)
    p.curve([(172, 336), (140, 356), (128, 376)], HOT, 2.5, 'stroke-dasharray="6 5"')
    # The ray above a ship
    p.ship("Interceptor", 560, 470, 0.6, 20, 0)
    p.lane(330, 600, 790, 340, 92, RED, 0.13)
    put(p, "Ray", 716, 384, 0.74, 60, 'style="filter: drop-shadow(0 14px 8px #000)"')
    for i in range(5):
        x, y = 634 - i * 46, 428 + i * 26
        ring(p, x, y, 11, "#b05460", 2, "", 0.7)
        ring(p, x, y, 4, "#ffb0a0", 1, "", 1)
    # Acid
    blob(p, 850, 520, 58, "#6f8e2c", 0.55)
    blob(p, 850, 520, 36, "#d6a030", 0.5)
    p.curve([(1010, 560), (960, 500), (900, 494), (862, 512)], "#d6a030", 3, 'stroke-dasharray="3 8" stroke-linecap="round"')
    put(p, "Spitter", 1050, 580, 0.8, -72)
    p.label(28, 96, "Mites eat what is left.\nTwo pieces, and one\nbecomes a Mantis", (196, 194), HOT)
    p.label(360, 214, "Burn it first: plasma and\nexplosions destroy the flesh", (548, 288), PALE)
    p.label(700, 104, "Eggs hatch after\n12 seconds", (886, 130), HOT)
    p.label(404, 622, "The lane shows where the Ray drops its spores", (494, 520), RED)
    p.label(770, 622, "The puddle stays for 10 seconds", (846, 560), "#d6c060")
    p.label(28, 540, "It waits behind you\nuntil you look at\nsomething else", (106, 466), RED)
    p.save("Fight_Brood")


def wreck(p, x, y, size, turn):
    put(p, "Hollow", x, y, size, turn, 'style="filter: grayscale(0.8) brightness(0.5)"')


def fight_drowned():
    p = Picture(2, THEMES["Drowned"][2])
    for x, y, r in ((160, 470, 170), (560, 130, 180), (1020, 160, 150), (760, 560, 150)):
        p.cloud(x, y, r, "#1d5560")
    p.title("2B  The Drowned Fleet: nothing here stays dead")
    # The bell and its ring
    for r, strength in ((86, 0.9), (150, 0.5), (222, 0.3)):
        ring(p, 560, 176, r, GHOST, 3, f'opacity="{strength}"')
    put(p, "Bell", 560, 176, 0.62)
    # Those that get up
    wreck(p, 398, 318, 0.7, 60)
    p.glow(398, 318, 44, GHOST, 0.45)
    put(p, "Wisp", 330, 250, 0.9, 135)
    p.curve([(286, 206), (330, 250), (374, 296)], GHOST, 2, 'stroke-dasharray="5 6"')
    put(p, "Hollow", 706, 316, 0.7, 170)
    p.glow(706, 322, 50, GHOST, 0.4)
    wreck(p, 130, 232, 0.7, -50)
    p.blast(136, 236, 20)
    for i in range(3):
        p.shot(174 + i * 22, 322 + i * 50, 246, 11, "#66d9ff", 3)
    # The one with the anchor
    ax, ay, r = 944, 430, 176
    ring(p, ax, ay, r, RED, 2, 'stroke-dasharray="9 8" opacity="0.8"')
    angle = math.radians(-128)
    dx, dy = ax + math.cos(angle) * r, ay + math.sin(angle) * r
    p.add(f'<path d="M{ax},{ay} L{dx:.0f},{dy:.0f} A{r},{r} 0 0 1 {ax + math.cos(math.radians(-60)) * r:.0f},{ay + math.sin(math.radians(-60)) * r:.0f} Z" fill="{RED}" opacity="0.14"/>')
    for i in range(1, 15):
        ring(p, round(ax + (dx - ax) * i / 15, 1), round(ay + (dy - ay) * i / 15, 1), 4.4, "#9a98a0", 2.6)
    put(p, "Drifter_anchor", ax, ay, 0.62, 180)
    put(p, "Drifter_empty", dx, dy, 0.52, math.degrees(angle) + 180)
    p.ship("Guardian", 1040, 520, 0.42, -50, 3)
    # The lamp
    p.cone(420, 612, 290, -158, 17, "#c4f4ea", 0.4)
    put(p, "Lamplighter", 456, 598, 0.62, -68)
    p.ship("Interceptor", 236, 516, 0.56, 28, 0)
    for x, y in ((40, 420), (60, 600), (330, 420)):
        p.shot(x + (236 - x) * 0.45, y + (516 - y) * 0.45, math.degrees(math.atan2(516 - y, 236 - x)), 10, RED, 3)
    p.label(206, 118, "A Wisp flies into a\nwreck and wakes it up", (318, 226), GHOST)
    p.label(24, 88, "Shoot the wreck,\nand it is over", (118, 206), PLAYERS[0])
    p.label(690, 74, "Every wreck that the ring\nof the Bell reaches gets up", (636, 134), GHOST)
    p.label(742, 616, "It drops its anchor and swings around it.\nStay outside, or go right to the anchor", (908, 602), RED)
    p.label(500, 480, "In its light you are\neverybody's target", (352, 562), PALE)
    p.save("Fight_Drowned")


def beam(p, x1, y1, x2, y2, color, width=7):
    p.line(x1, y1, x2, y2, color, width * 2.6, 'opacity="0.25" stroke-linecap="round"')
    p.line(x1, y1, x2, y2, color, width, 'stroke-linecap="round"')
    p.line(x1, y1, x2, y2, "#fff", width * 0.4, 'stroke-linecap="round"')


def fight_winter():
    p = Picture(3, THEMES["Winter"][2])
    p.title("2C  The Long Winter: keep moving, or freeze")
    # The wall and its builder
    places = [(300 + i * 34, 446 - math.sin(i * 0.31) * 112) for i in range(11)]
    for i, (x, y) in enumerate(places):
        r = 25 if i < 9 else 18
        spots = [(x + math.cos(k * math.tau / 7 + i) * r * (1.05 if k % 2 else 0.8), y + math.sin(k * math.tau / 7 + i) * r * (1.05 if k % 2 else 0.8)) for k in range(7)]
        for k in range(7):
            a, b = spots[k], spots[(k + 1) % 7]
            shade = ("#cee6f0", "#96bad0", "#6284a4", "#3a5474")[min(int((math.sin(math.atan2((a[1] + b[1]) / 2 - y, (a[0] + b[0]) / 2 - x) - 0.8) + 1) * 2), 3)]
            p.add(f'<polygon points="{x:.1f},{y:.1f} {a[0]:.1f},{a[1]:.1f} {b[0]:.1f},{b[1]:.1f}" fill="{shade}" stroke="#121218" stroke-width="1.4"/>')
    put(p, "Rime", 712, 424, 0.68, 74)
    # Four beams
    hx, hy, turn = 926, 224, 24
    p.arc(hx, hy, 118, turn - 76, turn - 34, HOT, 2.5)
    p.add(f'<polygon points="{hx + math.cos(math.radians(turn - 32)) * 126:.0f},{hy + math.sin(math.radians(turn - 32)) * 126:.0f} {hx + math.cos(math.radians(turn - 40)) * 108:.0f},{hy + math.sin(math.radians(turn - 40)) * 108:.0f} {hx + math.cos(math.radians(turn - 43)) * 128:.0f},{hy + math.sin(math.radians(turn - 43)) * 128:.0f}" fill="{HOT}"/>')
    for i in range(4):
        a = math.radians(turn + i * 90)
        beam(p, hx + math.cos(a) * 62, hy + math.sin(a) * 62, hx + math.cos(a) * 240, hy + math.sin(a) * 240, "#ff8a6a", 5)
    put(p, "Halo", hx, hy, 0.7, turn)
    p.ship("Broadside", 1060, 404, 0.5, -30, 1)
    # One shot becomes three
    p.sprite("Lancer", 300, 86, 0.8, 192)
    beam(p, 291, 122, 268, 196, HOT, 5)
    for a in (74, 103, 132):
        beam(p, 262 + math.cos(math.radians(a)) * 44, 224 + math.sin(math.radians(a)) * 44, 262 + math.cos(math.radians(a)) * 262, 224 + math.sin(math.radians(a)) * 262, HOT, 3)
    put(p, "Prism", 262, 224, 0.62, 193)
    # The one that stands still
    p.ship("Hauler", 150, 536, 0.5, 34, 3)
    p.glow(150, 536, 80, "#bfe6ff", 0.32)
    for i in range(16):
        a, d = p.rng.uniform(0, math.tau), p.rng.uniform(10, 74)
        x, y, r = 150 + math.cos(a) * d * 0.7, 536 + math.sin(a) * d, p.rng.uniform(4, 10)
        for k in range(3):
            q = k * math.pi / 3 + a
            p.line(x - math.cos(q) * r, y - math.sin(q) * r, x + math.cos(q) * r, y + math.sin(q) * r, "#eafaff", 1.7)
    for i in range(5):
        ring(p, 124 + i * 14, 622, 5, FROST, 1.6, "", 1 if i < 4 else 0)
    # Splinters
    for i in range(6):
        x, y = 560 + i * 38, 600 - abs(i - 2.5) * 9
        put(p, "Splinter", x, y, 0.72, math.degrees(math.atan2(1040 - x, y - 540)))
        p.line(x + 22, y - 4, 1010, 420 + i * 6, RED, 1, f'opacity="{0.8 if i == 5 else 0.28}"')
    p.shot(880, 494, -36, 12, "#eafaff", 4)
    p.label(372, 176, "A Prism turns one shot\ninto three. Hit it first", (286, 226), HOT)
    p.label(446, 254, "The wall stays for 20 seconds.\nEvery piece can be broken", (482, 322), FROST)
    p.label(600, 76, "Four beams that turn slowly:\nfly with them, not against them", (800, 166), HOT)
    p.label(238, 560, "Who stands still gets\nslower with every hit", (190, 530), PLAYERS[3])
    p.label(826, 590, "They fire one after the other,\nso one dodge isn't enough", (768, 584), RED)
    p.save("Fight_Winter")


def fight_crown():
    p = Picture(4, THEMES["Crown"][2])
    p.title("3A  The Crown: they fight as one")
    # The row of pikes
    row = [(330 + i * 88, 226 + abs(i - 1.5) * 10) for i in range(4)]
    for x, y in row:
        p.lane(x, y + 60, x, y + 196, 34, RED, 0.2)
    for (x, y), (x2, y2) in zip(row, row[1:]):
        p.line(x, y - 34, x2, y2 - 34, "#e8d8b0", 2, 'opacity="0.7" stroke-dasharray="4 4"')
    for x, y in row:
        put(p, "Pikeman", x, y, 0.62, 180)
    # The horn
    for r, strength in ((58, 0.9), (104, 0.55), (156, 0.35)):
        ring(p, 462, 108, r, "#e8d8b0", 2.5, f'opacity="{strength}"')
    put(p, "Herald", 462, 108, 0.56, 180)
    for x, y, t in ((300, 122, 170), (624, 122, 190)):
        put(p, "Squire", x, y, 0.8, t)
        p.line(x, y, 462, 108, "#e8d8b0", 2, 'opacity="0.7" stroke-dasharray="4 4"')
    # The organ plays
    put(p, "Organ", 968, 124, 0.62, 200)
    for k in range(3):
        for i in range(3):
            x, y = 742 + i * 84 + k * 18, 350 + k * 78 - i * 26
            ring(p, x, y, 34, RED, 2.4, f'opacity="{(1, 0.7, 0.4)[k]}"', (0.4, 0.2, 0.06)[k])
            if k == 0:
                p.blast(x, y, 24)
    p.curve([(1012, 318), (1034, 396), (1056, 470)], RED, 3)
    p.add(f'<polygon points="1060,486 1046,466 1066,462" fill="{RED}"/>')
    # Who is next
    p.lane(116, 256, 214, 510, 74, RED, 0.2)
    put(p, "Executioner", 92, 196, 0.6, 160)
    p.ship("Interceptor", 220, 530, 0.56, 20, 0)
    ring(p, 220, 530, 62, RED, 3, 'stroke-dasharray="70 27"')
    p.add(f'<rect x="190" y="600" width="60" height="6" fill="#30101a"/><rect x="190" y="600" width="16" height="6" fill="{RED}"/>')
    p.ship("Juggernaut", 474, 526, 0.44, 0, 1)
    for i in range(3):
        p.shot(436 + i * 38, 430 - i * 4, -90, 10, "#66d9ff", 3)
    p.ship("Guardian", 930, 566, 0.42, -20, 3)
    p.label(646, 240, "Thin lines: they share\nevery hit", (566, 199), PALE)
    p.label(642, 56, "After its horn all of them fire\nat once. Without it they\nbreak formation", (520, 96), "#e8d8b0")
    p.label(278, 616, "It strikes whoever has the least hull.\nHit it hard enough, and it stops", (256, 566), RED)
    p.label(566, 474, "The pikes burn all the time:\ngo around the row", (598, 412), RED)
    p.label(960, 270, "Row by row, always\nin the same rhythm", (926, 306), HOT)
    p.save("Fight_Crown")


def fight_assembly():
    p = Picture(5, THEMES["Assembly"][2])
    p.title("3B  The Assembly: it learns, and it repairs itself")
    # Cells that join
    for i, (x, y) in enumerate(((60, 330), (120, 262), (54, 216))):
        put(p, "Cell", x, y, 0.8, i * 20)
        p.line(x + 20, y, 196, 160 + i * 14, HOT, 1.4, 'stroke-dasharray="4 5" opacity="0.8"')
    beam(p, 268, 208, 452, 438, "#ff6a3a", 12)
    put(p, "Cell_ring", 236, 166, 0.86, 10)
    p.ship("Hauler", 338, 536, 0.48, 40, 1)
    # Bent shots
    put(p, "Magnet", 638, 190, 0.74, 180)
    p.ship("Interceptor", 580, 512, 0.56, 6, 0)
    for side, end in ((-1, (536, 262)), (1, (742, 262))):
        p.curve([(588, 446), (596, 372), (618 if side < 0 else 660, 312), end], "#66d9ff", 2, 'stroke-dasharray="7 7" opacity="0.7"')
    p.curve([(586, 446), (594, 372), (620, 310), (634, 252)], "#66d9ff", 2.4, 'stroke-dasharray="7 7"')
    for x, y, a in ((594, 390, -84), (612, 326, -66), (546, 268, -156), (728, 272, -20)):
        p.shot(x, y, a, 9, "#66d9ff", 3)
    # One beat after the other
    for i, (x, y, strength) in enumerate(((800, 542, 0.18), (880, 478, 0.4), (960, 542, 1))):
        put(p, "Metronome", x, y, 0.56, 0, f'opacity="{strength}"')
    ring(p, 1040, 478, 34, RED, 2.6, 'stroke-dasharray="6 5"', 0.14)
    p.curve([(800, 542), (880, 478), (960, 542), (1040, 478)], RED, 2, 'stroke-dasharray="4 6" opacity="0.8"')
    # It looks
    p.add(f'<polygon points="900,122 506,488 650,552" fill="{RED}" opacity="0.2"/>')
    put(p, "Observer", 900, 122, 0.62)
    p.arc(900, 122, 66, -90, 150, RED, 5)
    # And prints
    put(p, "Printer", 1050, 292, 0.56, 0)
    p.label(24, 92, "Six Cells in a ring\nfire one strong beam", (176, 140), HOT)
    p.label(24, 420, "Three are on their\nway. Shoot those", (64, 352), PLAYERS[1])
    p.label(420, 98, "It bends shells and missiles.\nEnergy goes straight through", (588, 156), "#66d9ff")
    p.label(628, 56, "Looks at you for 5 seconds,\nthen it has your weapon.\nA rock breaks its view", (806, 238), RED)
    p.label(900, 388, "What you destroyed\ncomes out again", (1046, 346), HOT)
    p.label(816, 616, "Every 2 seconds, and always the same distance", (1036, 516), RED)
    p.save("Fight_Assembly")


def fight_furnace():
    p = Picture(6, THEMES["Furnace"][2])
    p.add('<circle cx="1180" cy="-70" r="330" fill="#ff7a20" opacity="0.5" filter="url(#soft)"/><circle cx="1180" cy="-70" r="250" fill="#ffd890" opacity="0.9" filter="url(#soft)"/>')
    p.title("3C  The Furnace: slow down, or keep burning")
    # A river of metal
    way = [(236, 236), (260, 300), (246, 366), (290, 430), (280, 506), (320, 570)]
    way = enemies.smooth(way, 8, True)
    for color, width in (("#801e0e", 62), ("#de4e14", 48), ("#ff9e30", 30), ("#ffe496", 12)):
        p.curve(way, color, width, 'stroke-linecap="round"')
    p.glow(280, 430, 110, "#ff5a10", 0.4)
    put(p, "Crucible", 212, 160, 0.64, 162)
    p.ship("Juggernaut", 116, 486, 0.44, 20, 1)
    # The corona and its gap
    cx, cy = 566, 230
    for a in range(-44, 280, 9):
        q = math.radians(a - 8)
        x, y = cx + math.cos(q) * 176, cy + math.sin(q) * 176
        if y > 44:
            p.add(f'<polygon points="{cx + math.cos(q - 0.06) * 150:.0f},{cy + math.sin(q - 0.06) * 150:.0f} {cx + math.cos(q) * 196:.0f},{cy + math.sin(q) * 196:.0f} {cx + math.cos(q + 0.06) * 150:.0f},{cy + math.sin(q + 0.06) * 150:.0f}" fill="#ff7a24" opacity="0.9"/>')
    p.arc(cx, cy, 158, -50, 268, "#ffe496", 5)
    p.arc(cx, cy, 158, -50, 268, "#ff5a10", 16, 'opacity="0.35"')
    put(p, "Corona", cx, cy, 0.62, 32)
    q = math.radians(-72)
    p.cone(cx, cy, 190, -71, 18, "#8ff29a", 0.22)
    # The bellows push the fire
    put(p, "Bellows", 1060, 398, 0.6, -98)
    for i in range(5):
        y = 344 + i * 27
        p.curve([(994, 388 + (y - 398) * 0.4), (930, y), (846 - (i % 2) * 24, y + (i - 2) * 9)], "#e8d8c8", 2.4, 'opacity="0.7" stroke-linecap="round"')
    for x, y, r in ((882, 404, 34), (806, 470, 27), (838, 338, 23)):
        fire(p, x, y, r)
    p.ship("Interceptor", 700, 500, 0.58, -70, 0)
    for x, y in ((690, 494), (722, 508), (706, 484)):
        fire(p, x, y, 15)
    # And what makes them
    for x, y, t in ((950, 214, 230), (1010, 252, 240), (900, 258, 215)):
        put(p, "Cinder", x, y, 0.8, t)
    p.cone(520, 566, 150, -14, 22, "#ff8a2a", 0.8)
    put(p, "Salamander", 460, 582, 0.66, 78)
    p.label(24, 312, "The river stays for\n12 seconds and\ncuts the arena in two", (226, 330), HOT)
    p.label(706, 52, "Fire goes everywhere,\nbut not through the gap", (622, 84), "#8ff29a")
    p.label(726, 560, "Burning takes 1.5 armor per second.\nIt goes out in 2 seconds when you are slow,\nand in 6 when you are fast", (716, 524), PLAYERS[0])
    p.label(860, 494 + 14, "The Bellows blow fire\nand ships away", (1010, 452), PALE)
    p.label(722, 154, "Each Cinder leaves\na burning spot", (890, 236), HOT)
    p.label(360, 480, "Get behind it", (412, 566), PLAYERS[1])
    p.save("Fight_Furnace")


def overview(folder, name, title):
    p = Picture(9, "#101a2c", 1960, 1500)
    p.title(title, 28, 46, 28)
    for row, (theme, (text, _, tint, rows)) in enumerate(THEMES.items()):
        y = 190 + row * 236
        p.add(f'<rect x="16" y="{y - 112}" width="1928" height="226" rx="8" fill="{tint}" opacity="0.75"/>')
        number, words = text.split("  ")
        p.title(number, 36, y - 14, 34)
        p.label(36, y + 16, words, None, "#fff", size=19)
        for i, (enemy, _) in enumerate(rows):
            x = 366 + i * 288
            _, w, h = p.file(folder + enemy)
            p.sprite(folder + enemy, x, y - 2, min(240 / w, 164 / h), 0, 'style="image-rendering: auto"')
            p.label(x, y + 104, name_of(enemy), None, TEXT, "middle", 15)
    p.save(name)


JOBS = {f"theme {theme}": (lambda theme: lambda: sheet(theme))(theme) for theme in THEMES} | {
    "fight Brood": fight_brood, "fight Drowned": fight_drowned, "fight Winter": fight_winter,
    "fight Crown": fight_crown, "fight Assembly": fight_assembly, "fight Furnace": fight_furnace,
    "all": lambda: overview(CLOSE, "All_enemies", "Six themes with six enemies each"),
    "pencil": lambda: overview("workshop/", "Pencil_style", "The same ones in the Workshop style"),
}

if __name__ == "__main__":
    # A few at once, because the browser takes 2 seconds for each. Not more, they are heavy.
    with ThreadPoolExecutor(4) as pool:
        for done in [pool.submit(JOBS[key]) for key in sys.argv[1:] or JOBS]:
            done.result()
