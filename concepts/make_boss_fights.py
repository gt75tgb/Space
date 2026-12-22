"""Draws a sketch of the fight against every new boss, and sheets that compare the sizes.

Needs the pictures from make_bosses.py, and Edge or Chrome, which turns the drawing into a
picture. Only to look at: nothing here is used by the game.
Run it again after changing something: python concepts/make_boss_fights.py
"""

import math
import os
import random
import struct
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

HERE = Path(__file__).resolve().parent
GAME = HERE.parent
OUT = HERE / "bosses"
BROWSERS = (r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", r"C:\Program Files\Google\Chrome\Application\chrome.exe")

W, H = 1152, 648
RED, HOT, SAFE, PALE, TEXT = "#ff4a38", "#ffb066", "#8ff29a", "#dfe8f5", "#e8eef8"
VIOLET, SHIELD, GOLD = "#a050ff", "#4d99ff", "#ffcf4d"
PLAYERS = ("#66f28c", "#ff9940", "#b380ff", "#ff8cd9")
SHIPS = {"Interceptor": "Interceptor", "Hauler": "Ship.png", "Juggernaut": "Juggernaut", "Broadside": "Broadside", "Guardian": "Guardian", "Nest": "Nest"}


class Picture:
    def __init__(self, seed, tint="#0a1220", width=W, height=H):
        self.w, self.h, self.parts, self.clips = width, height, [], 0
        self.rng = random.Random(seed)
        self.add(f'<rect width="{width}" height="{height}" fill="#05070e"/>')
        self.add(f'<ellipse cx="{width * 0.6}" cy="{height * 0.4}" rx="{width * 0.7}" ry="{height * 0.8}" fill="url(#haze)" opacity="0.8"/>')
        self.tint = tint
        for _ in range(width * height // 4200):
            x, y, r = self.rng.randrange(width), self.rng.randrange(height), self.rng.choice((0.6, 0.6, 0.9, 1.3))
            self.add(f'<circle cx="{x}" cy="{y}" r="{r}" fill="#cfe0ff" opacity="{self.rng.uniform(0.2, 0.7):.2f}"/>')

    def add(self, text):
        self.parts.append(text)

    @staticmethod
    def file(name):
        for path in (OUT / f"{name}.png", GAME / "sprites" / f"{name}.png"):
            if path.exists():
                with open(path, "rb") as file:
                    head = file.read(24)
                return path.as_uri(), *struct.unpack(">II", head[16:24])
        raise FileNotFoundError(name)

    def sprite(self, name, x, y, size=1.0, turn=0.0, look=""):
        """Turn is in degrees, 0 is up."""
        uri, w, h = self.file(name)
        self.add(f'<image href="{uri}" x="{-w / 2}" y="{-h / 2}" width="{w}" height="{h}" transform="translate({x:.1f} {y:.1f}) rotate({turn:.1f}) scale({size})" {look}/>')

    def ship(self, name, x, y, size, turn, player=0):
        color = PLAYERS[player]
        self.glow(x, y, 170 * size, color, 0.15)
        self.sprite(SHIPS[name], x, y, size, turn, f'style="filter: brightness(1.7) drop-shadow(0 0 2px {color})"')

    def glow(self, x, y, r, color, strength=0.8):
        self.add(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{r:.1f}" fill="{color}" opacity="{strength}" filter="url(#soft)" style="mix-blend-mode: screen"/>')

    def blast(self, x, y, r):
        self.glow(x, y, r * 1.5, "#ff5a20", 0.5)
        for part, color in ((1, "#c8321e"), (0.72, "#ff6a32"), (0.42, "#ffd08a"), (0.2, "#fffbe8")):
            points = " ".join(f"{x + math.cos(i * 0.483) * r * part * self.rng.uniform(0.78, 1.12):.1f},{y + math.sin(i * 0.483) * r * part * self.rng.uniform(0.78, 1.12):.1f}" for i in range(13))
            self.add(f'<polygon points="{points}" fill="{color}" opacity="0.95"/>')

    def line(self, x1, y1, x2, y2, color, width=2.0, more=""):
        self.add(f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" stroke="{color}" stroke-width="{width}" {more}/>')

    def shot(self, x, y, angle, length=22, color=HOT, width=4):
        dx, dy = math.cos(math.radians(angle)), math.sin(math.radians(angle))
        self.line(x - dx * length * 1.6, y - dy * length * 1.6, x + dx * length, y + dy * length, color, width * 2.4, 'stroke-linecap="round" opacity="0.28"')
        self.line(x - dx * length, y - dy * length, x + dx * length, y + dy * length, "#fff4dc", width, 'stroke-linecap="round"')

    def lane(self, x1, y1, x2, y2, width, color=RED, strength=0.2, more=""):
        self.line(x1, y1, x2, y2, color, width, f'opacity="{strength}" {more}')
        length = math.hypot(x2 - x1, y2 - y1)
        nx, ny = -(y2 - y1) / length * width / 2, (x2 - x1) / length * width / 2
        for side in (1, -1):
            self.line(x1 + nx * side, y1 + ny * side, x2 + nx * side, y2 + ny * side, color, 1.6, 'opacity="0.85"')

    def curve(self, points, color, width=2.0, more=""):
        self.add(f'<polyline points="{" ".join(f"{x:.1f},{y:.1f}" for x, y in points)}" fill="none" stroke="{color}" stroke-width="{width}" stroke-linejoin="round" {more}/>')

    def arc(self, x, y, r, a1, a2, color, width=2.0, more=""):
        steps = max(int(abs(a2 - a1) / 3), 2)
        self.curve([(x + math.cos(math.radians(a1 + (a2 - a1) * i / steps)) * r, y + math.sin(math.radians(a1 + (a2 - a1) * i / steps)) * r) for i in range(steps + 1)], color, width, more)

    def cone(self, x, y, r, middle, half, color, strength=0.3):
        points = [(x, y)] + [(x + math.cos(math.radians(middle - half + i * half / 10)) * r, y + math.sin(math.radians(middle - half + i * half / 10)) * r) for i in range(21)]
        self.add(f'<polygon points="{" ".join(f"{a:.1f},{b:.1f}" for a, b in points)}" fill="{color}" opacity="{strength}" filter="url(#little)" style="mix-blend-mode: screen"/>')

    def cloud(self, x, y, r, color="#1d5a4c"):
        for _ in range(9):
            a, d = self.rng.uniform(0, math.tau), self.rng.uniform(0, r * 0.6)
            self.add(f'<circle cx="{x + math.cos(a) * d:.0f}" cy="{y + math.sin(a) * d:.0f}" r="{self.rng.uniform(0.35, 0.65) * r:.0f}" fill="{color}" opacity="0.2" filter="url(#soft)"/>')

    def rock(self, x, y, r, size=None):
        self.sprite("Asteroid_large", x, y, r / 90, self.rng.randrange(360))

    def swords(self, x, y, size=15, color=RED):
        for side in (1, -1):
            self.line(x - side * size, y + size, x + side * size, y - size, color, 3.4, 'stroke-linecap="round"')
            self.line(x - side * size * 0.75, y + size * 0.15, x - side * size * 0.1, y + size * 0.8, color, 3.4, 'stroke-linecap="round"')

    def shield_mark(self, x, y, size=16, color=PALE):
        self.add(f'<path d="M{x - size},{y - size} L{x},{y - size * 1.25} L{x + size},{y - size} L{x + size * 0.9},{y + size * 0.3} L{x},{y + size * 1.3} L{x - size * 0.9},{y + size * 0.3} Z" fill="none" stroke="{color}" stroke-width="3.4"/>')

    def wing(self, name, x, y, turn, count, size, gap=15):
        for i in range(count):
            row = (i + 1) // 2
            side = row * gap * (1 if i % 2 else -1)
            a = math.radians(turn)
            px, py = side, row * gap * 0.9
            self.sprite(name, x + px * math.cos(a) - py * math.sin(a), y + px * math.sin(a) + py * math.cos(a), size, turn, 'style="filter: brightness(1.8)"' if "Enemy" in name else "")

    def label(self, x, y, text, to=None, color=TEXT, anchor="start", size=15):
        lines = text.split("\n")
        if to:
            y0 = y + (len(lines) - 1) * size * 0.62 - size * 0.3
            wide = max(map(len, lines)) * size * 0.47
            x0 = {"start": x - 6 if to[0] < x else x + wide + 4, "end": x + 6 if to[0] > x else x - wide - 4, "middle": x}[anchor]
            if anchor == "middle" or x - 6 <= to[0] <= x + wide:
                x0 = min(max(to[0], x), x + wide) if anchor == "start" else x
                y0 = y - size if to[1] < y else y + (len(lines) - 1) * size * 1.25 + 6
            self.line(x0, y0, *to, color, 1.3, 'opacity="0.8"')
            self.add(f'<circle cx="{to[0]}" cy="{to[1]}" r="3" fill="{color}"/>')
        for i, line in enumerate(lines):
            self.add(f'<text x="{x}" y="{y + i * size * 1.25:.1f}" font-size="{size}" fill="{color}" text-anchor="{anchor}" class="t">{line}</text>')

    def title(self, text, x=20, y=31, size=20):
        self.add(f'<text x="{x}" y="{y}" font-size="{size}" fill="#fff" font-weight="600" class="t">{text}</text>')

    def panels(self, titles):
        """A line in the middle, for two moments of the same fight."""
        half = self.w / 2
        self.line(half, 0, half, self.h, "#4a6a90", 2)
        for i, text in enumerate(titles):
            self.title(text, 20 + i * half, 31, 17)

    def begin(self, x, y, w, h):
        self.clips += 1
        self.add(f'<clipPath id="c{self.clips}"><rect x="{x}" y="{y}" width="{w}" height="{h}"/></clipPath><g clip-path="url(#c{self.clips})">')

    def end(self):
        self.add("</g>")

    def save(self, name, is_clear=False):
        parts = self.parts
        svg = f'''<!DOCTYPE html><meta charset="utf-8"><style>html,body{{margin:0;overflow:hidden;background:{"transparent" if is_clear else "#05070e"}}}
.t{{font-family:"Segoe UI",sans-serif;paint-order:stroke;stroke:#05070e;stroke-width:4px;stroke-linejoin:round}}</style>
<svg xmlns="http://www.w3.org/2000/svg" width="{self.w}" height="{self.h}" viewBox="0 0 {self.w} {self.h}">
<defs><filter id="soft" x="-100%" y="-100%" width="300%" height="300%"><feGaussianBlur stdDeviation="16"/></filter>
<filter id="little" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="4"/></filter>
<radialGradient id="haze"><stop offset="0" stop-color="{self.tint}"/><stop offset="1" stop-color="#05070e"/></radialGradient></defs>
{"".join(parts)}</svg>'''
        browser = next(path for path in BROWSERS if os.path.exists(path))
        # It takes 2 seconds, but now and then one hangs when it starts. Then once more.
        for limit in (15, 30):
            with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as folder:
                page = Path(folder) / "page.html"
                page.write_text(svg, encoding="utf8")
                try:
                    # Its own profile, so that the browser of the player is left alone
                    subprocess.run([browser, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--allow-file-access-from-files", "--no-first-run",
                                    "--force-device-scale-factor=1", "--default-background-color=00000000", f"--user-data-dir={folder}/profile",
                                    f"--window-size={self.w},{self.h}", f"--screenshot={OUT / (name + '.png')}", page.as_uri()],
                                   check=True, capture_output=True, timeout=limit)
                    break
                except subprocess.TimeoutExpired:
                    if limit == 30:
                        raise
        print(name)


BORDER, DEEP, CORE = "#0d1a2c", "#0b2420", "#26120f"


# =========================
# SECTOR 1
# =========================


def fight_flagship():
    p = Picture(1, BORDER)
    x, y, s = 560, 205, 0.6
    p.arc(x, y, 214, 0, 360, PALE, 2.5, 'stroke-dasharray="10 9" opacity="0.8"')
    p.sprite("Flagship", x, y, s, 180)
    # Turned around, so the left hangar is on the right
    left, right, bow = (x + 93, y + 30), (x - 93, y + 30), (x, y + 95)
    a, b = (250, 520), (905, 505)
    p.curve([bow, (x - 40, 400), (a[0] + 60, a[1] - 60)], RED, 3)
    p.curve([right, (x - 210, 330), (a[0] - 10, a[1] - 85)], RED, 3)
    p.ship("Interceptor", *a, 0.6, 32, 0)
    p.ship("Hauler", *b, 0.6, -30, 1)
    p.swords(a[0], a[1] - 2, 20)
    p.wing("Enemy_bomber", 510, 428, 215, 4, 1.0, 17)
    p.wing("Enemy_fighter", 352, 330, 205, 4, 1.0, 17)
    for i in range(4):
        angle = math.radians(-20 + i * 26)
        p.sprite("Enemy_fighter", x + math.cos(angle) * 214, y + math.sin(angle) * 214, 1.0, -20 + i * 26 + 180, 'style="filter: brightness(1.8)"')
    p.shield_mark(x + 176, y - 122)
    p.title("1A  The Flagship: every hangar shows its next order")
    p.label(28, 236, "Red line and swords:\nthese two wings attack\nthis ship in 2.5 seconds", (346, 320), RED)
    p.label(860, 96, "White ring and shield:\nthis wing stays at home", (x + 203, 142), PALE)
    p.label(900, 318, "Nobody attacks the Hauler,\nso its strong shot can go\nfor a hangar now", (884, 445), PLAYERS[1])
    p.label(64, 612, "Small weapons and an own wing at home stop most of them", None, PLAYERS[0])
    for i in range(3):
        p.shot(822 - i * 52, 415 - i * 57, 228, 12, "#66d9ff")
    p.save("Fight_1A_Flagship")


def fight_deck():
    p = Picture(2, BORDER)
    p.panels(("1B  The deck is full: hit it now", "The strike is out: defend yourself"))
    p.begin(0, 0, W / 2 - 1, H)
    p.sprite("Flight_deck", 300, 262, 0.62, 180)
    for x, y, r in ((302, 268, 26), (318, 240, 20), (296, 220, 15)):
        p.blast(x, y, r)
    p.ship("Hauler", 318, 560, 0.55, 0, 1)
    for i in range(3):
        p.shot(314, 480 - i * 60, -90, 13, "#ffb066")
    p.label(20, 120, "6 bombers\nand 6 fighters\nwait here for\n6 seconds", (276, 250), RED)
    p.label(402, 470, "One that burns\nsets fire to the next,\nand to the ship", (330, 282), HOT)
    p.label(20, 560, "Come close.\nThe deck is only full\nfor a moment", None, PLAYERS[1])
    p.end()
    p.begin(W / 2 + 1, 0, W / 2, H)
    o = W / 2
    p.sprite("Flight_deck_empty", o + 420, 170, 0.5, 200)
    for i, (x, y, turn) in enumerate(((o + 236, 282, 206), (o + 158, 330, 200), (o + 312, 338, 212))):
        p.wing("Enemy_bomber" if i != 1 else "Enemy_fighter", x, y, turn, 4, 1.0, 17)
        p.curve([(x - 12, y + 22), (x - 40, y + 82)], RED, 2.4, 'opacity="0.8"')
    p.ship("Hauler", o + 150, 540, 0.55, 26, 1)
    for a in (-88, -72, -58, -46):
        p.shot(o + 160 + math.cos(math.radians(a)) * 92, 530 + math.sin(math.radians(a)) * 92, a, 7, "#ffe0a0", 3)
    p.swords(o + 150, 540, 18)
    p.label(o + 20, 76, "All of them at once.\nAfter two runs they fly home", (o + 220, 262), RED)
    p.label(o + 330, 470, "The deck is empty now, so\nthere is nothing to burn.\nThen they land again", (o + 392, 226), PALE)
    p.label(o + 250, 600, "Small weapons, and a wing at home", None, PLAYERS[1])
    p.end()
    p.save("Fight_1B_Flight_deck")


def fight_ironclad():
    p = Picture(3, BORDER)
    x, y, s = 576, 330, 0.62
    for i, gun in enumerate((218, 284, 350, 416, 482)):
        at = y + (gun - 350) * s * 1.0
        for side in (1, -1):
            if side > 0 and i == 2:
                continue
            p.lane(x + side * 110, at, x + side * 640, at + (gun - 350) * s * 1.25, 30, RED, 0.2)
    p.cone(x, y - 190, 230, -90, 32, SAFE, 0.13)
    p.cone(x, y + 190, 230, 90, 32, SAFE, 0.13)
    p.sprite("Ironclad", x, y, s, 0)
    p.blast(x + 82, y, 17)
    for i in (0, 1, 3, 4):
        p.glow(x + 118, y + (i - 2) * 41, 15, "#ff7a3a", 0.9)
    for i in range(5):
        p.glow(x - 118, y + (i - 2) * 41, 15, "#ff7a3a", 0.9)
    p.ship("Interceptor", 916, 330, 0.6, -90, 0)
    p.ship("Juggernaut", 566, 588, 0.36, 0, 3)
    for i in range(3):
        p.shot(842 - i * 56, 330, 180, 12, "#66d9ff")
    p.title("1C  The Ironclad: five guns on each side, one volley")
    p.label(800, 100, "Five lanes for 2.5 seconds,\nthen five heavy shells", (856, 214), RED)
    p.label(880, 432, "A gun that is destroyed\nleaves a gap. Stay in it", (916, 372), PLAYERS[0])
    p.label(330, 74, "In front and behind\nno big gun can hit,\nbut the ram can", (548, 112), SAFE, "end")
    p.label(40, 560, "It turns slowly to bring\na side around", None, PALE)
    p.save("Fight_1C_Ironclad")


# =========================
# SECTOR 2
# =========================


def arm(p, points, size, count=15):
    """Pieces along a line, smaller toward the claw."""
    way = []
    for i in range(len(points) - 1):
        a, b, c, d = points[max(i - 1, 0)], points[i], points[i + 1], points[min(i + 2, len(points) - 1)]
        for step in range(40):
            t = step / 40
            way.append(tuple(0.5 * (2 * r + (s - q) * t + (2 * q - 5 * r + 4 * s - u) * t * t + (3 * r - q - 3 * s + u) * t ** 3) for q, r, s, u in zip(a, b, c, d)))
    way.append(points[-1])
    total, gone, spots = sum(math.dist(a, b) for a, b in zip(way, way[1:])), 0.0, [way[0]]
    for a, b in zip(way, way[1:]):
        gone += math.dist(a, b)
        if gone >= total / count:
            gone = 0.0
            spots.append(b)
    for i, (a, b) in enumerate(zip(spots, spots[1:])):
        fit = total / count / 47
        p.sprite("Kraken_arm", *a, max(size * (1 - 0.036 * i), 0.2) * max(fit / size, 1) ** 0.5, math.degrees(math.atan2(b[1] - a[1], b[0] - a[0])) + 90)
    a, b = way[-9], way[-1]
    p.sprite("Kraken_claw", *b, size * 0.95, math.degrees(math.atan2(b[1] - a[1], b[0] - a[0])) + 90)


def fight_kraken():
    p = Picture(4, DEEP)
    for x, y, r in ((120, 130, 150), (1050, 200, 170), (560, 40, 160)):
        p.cloud(x, y, r)
    x, y, s = 576, 150, 0.56
    p.lane(505, 262, 342, 610, 66, RED, 0.22)
    arm(p, [(x - 62, y + 40), (x - 170, y - 20), (x - 280, y - 60), (x - 400, y + 10), (x - 380, y + 90)], s, 20)
    arm(p, [(x + 40, y + 80), (x + 60, y + 190), (x + 50, y + 300), (x + 78, y + 410)], s, 16)
    arm(p, [(x + 60, y + 50), (x + 190, y + 20), (x + 300, y + 80), (x + 340, y + 190), (x + 318, y + 250)], s, 20)
    arm(p, [(x - 38, y + 80), (x - 78, y + 130), (x - 40, y + 190), (x - 86, y + 236), (x - 60, y + 272)], s, 11)
    p.sprite("Kraken_body", x, y, s, 180)
    p.ship("Hauler", 894, 452, 0.5, -50, 1)
    p.ship("Interceptor", 336, 500, 0.55, 60, 0)
    p.ship("Guardian", 800, 580, 0.5, -60, 3)
    p.glow(654, 555, 60, "#ffb066", 0.45)
    for i in range(3):
        p.shot(744 - i * 26, 570 - i * 4, 190, 8, "#66d9ff", 3)
    p.title("2A  The Kraken: four to six arms, and only the claws can be hit")
    p.label(28, 404, "The lane shows where\nthis arm will hit\nin 3 seconds", (392, 480), RED)
    p.label(420, 612, "After a hit it lies still\nfor 3 seconds: shoot the claw", (640, 566), HOT)
    p.label(945, 330, "Caught: it pulls the ship\nto its mouth. Hurt the claw,\nand it lets go", (905, 424), PLAYERS[1])
    p.label(700, 78, "The mouth is shut until half of the\narms are gone, or it wants to eat", (596, 214), PALE)
    p.save("Fight_2A_Kraken")


def fight_angler():
    p = Picture(5, DEEP)
    p.panels(("2B  Three lights in the dark, one is real", "It missed: the mouth stays open"))
    p.begin(0, 0, W / 2 - 1, H)
    for x, y, r in ((120, 180, 170), (420, 130, 180), (300, 300, 150), (480, 400, 160), (80, 440, 120)):
        p.cloud(x, y, r, "#1f6a58")
    p.sprite("Angler", 412, 190, 0.5, 220, 'opacity="0.14"')
    for x, y, turn in ((322, 296, 128), (110, 208, 60), (500, 452, 170)):
        p.cone(x, y, 215, turn, 24, "#7feaff", 0.3)
        p.glow(x, y, 46, "#5fe0ff", 0.8)
        p.sprite("Angler_lantern", x, y, 0.55)
    p.ship("Interceptor", 206, 440, 0.55, 40, 0)
    p.label(24, 560, "Whoever is in the light for 2 seconds\nis found, and it bites", (214, 470), RED)
    p.label(24, 92, "A false light bursts\nwhen it is hit", (104, 184), PALE)
    p.label(300, 76, "Only this light is real.\nThe body hides in the cloud", (400, 160), PALE)
    p.end()
    p.begin(W / 2 + 1, 0, W / 2, H)
    o = W / 2
    for x, y, r in ((o + 90, 130, 150), (o + 500, 520, 170), (o + 520, 110, 120)):
        p.cloud(x, y, r, "#1f6a58")
    p.lane(o + 520, 60, o + 130, 580, 190, RED, 0.13)
    p.sprite("Angler_open", o + 296, 360, 0.6, 217)
    p.glow(o + 262, 405, 46, "#ff7a40", 0.7)
    p.ship("Interceptor", o + 72, 330, 0.55, 82, 0)
    p.ship("Juggernaut", o + 300, 600, 0.48, 0, 3)
    for i in range(3):
        p.shot(o + 128 + i * 36, 346 + i * 16, 22, 11, "#66d9ff")
    p.label(o + 330, 108, "The lane of the bite,\nshown for 2.2 seconds", (o + 428, 190), RED)
    p.label(o + 380, 470, "4 seconds of double\ndamage in the mouth", (o + 276, 410), HOT)
    p.end()
    p.save("Fight_2B_Angler")


def fight_bloom():
    p = Picture(6, DEEP)
    p.panels(("2C  Shut: two petals are gone, so there is a way in", "Open: a ring of pollen with two gaps"))
    p.begin(0, 0, W / 2 - 1, H)
    for x, y, r in ((90, 330, 130), (500, 300, 120)):
        p.cloud(x, y, r)
    x, y, s = 276, 352, 0.5
    p.cone(x + 6, y - 14, 320, -60, 56, SAFE, 0.12)
    p.sprite("Bloom_two_lost", x, y, s, 0)
    p.ship("Hauler", 432, 150, 0.5, 218, 1)
    for i in range(3):
        p.shot(394 - i * 32, 198 + i * 41, 128, 11, "#ffb066")
    p.blast(x + 14, y - 18, 13)
    p.arc(x - 40, y + 45, 122, 60, 215, GOLD, 5, 'opacity="0.9"')
    p.label(28, 100, "From here the core can\nalways be hit", (330, 226), SAFE)
    p.label(20, 610, "From here nothing gets through (gold ring)", (210, 498), GOLD)
    p.label(450, 420, "Pods heal\nthe petals", (516, 540), PALE)
    p.end()
    p.begin(W / 2 + 1, 0, W / 2, H)
    o = W / 2
    x, y = o + 288, 340
    p.sprite("Bloom_open", x, y, 0.36, 12)
    for start, end in ((-20, 118), (176, 288)):
        for width, strength in ((30, 0.16), (14, 0.35), (4, 0.95)):
            p.arc(x, y, 250, start, end, "#ff9a5c", width, f'opacity="{strength}"')
    for a in (-46, 147):
        p.arc(x, y, 250, a - 26, a + 26, SAFE, 2.5, 'stroke-dasharray="4 8"')
    p.ship("Interceptor", x + 183, y - 190, 0.52, 226, 0)
    p.ship("Broadside", x - 206, y + 140, 0.4, 60, 2)
    for i in range(3):
        p.shot(x + 120 - i * 28, y - 124 + i * 29, 134, 9, "#66d9ff")
    p.label(o + 18, 78, "The ring grows slowly.\nThe gaps are shown\n3 seconds before", (x - 128, y - 214), HOT)
    p.label(o + 330, 624, "Open for 5 seconds: all sides can be hit", None, PALE, "middle")
    p.end()
    p.save("Fight_2C_Bloom")


# =========================
# SECTOR 3
# =========================


def put_ring(p, x, y, s, turn=0.0, lost=(), size=1.0):
    """The middle of the ring is 1590 + 12 below the top of the picture of a section."""
    for i in range(8):
        a = turn + i * 45
        _, w, h = p.file("Ring_section")
        away = (1602 - h / 2) * s
        r = math.radians(a)
        p.sprite("Ring_section_lost" if i in lost else "Ring_section", x + math.sin(r) * away, y - math.cos(r) * away, s, a)


def fight_ring():
    p = Picture(7, CORE)
    x, y, s = 576, 324, 0.196
    put_ring(p, x, y, s, 22.5, (1, 4))
    beam = 20
    a = math.radians(beam)
    p.cone(x, y, 246, beam - 13, 13, RED, 0.22)
    for width, color, strength in ((26, "#ff3a20", 0.35), (12, "#ff8a50", 0.8), (4, "#fff0d0", 1)):
        p.line(x + math.cos(a) * 40, y + math.sin(a) * 40, x + math.cos(a) * 244, y + math.sin(a) * 244, color, width, f'opacity="{strength}" stroke-linecap="round"')
    p.sprite("Ring_eye", x, y, 0.27, beam + 90)
    p.arc(x, y, 78, beam + 8, beam + 60, RED, 3)
    p.add(f'<polygon points="{x + 27},{y + 74} {x + 45},{y + 66} {x + 42},{y + 86}" fill="{RED}"/>')
    p.arc(x, y, 118, beam + 14, beam + 346, SAFE, 2, 'stroke-dasharray="5 7" opacity="0.7"')
    # Wreckage from the section that was lost
    p.sprite("Debris_chunk1", x + 112, y - 89, 0.34, 30)
    p.sprite("Debris_chunk2", x - 59, y + 134, 0.36, 80)
    p.ship("Interceptor", x + 156, y - 124, 0.2, 230, 0)
    p.ship("Hauler", x - 104, y - 28, 0.2, 96, 1)
    p.ship("Juggernaut", x - 88, y + 200, 0.2, 30, 3)
    for i in range(2):
        p.shot(x - 74 + i * 20, y - 22 + i * 4, 12, 6, "#ffb066", 3)
    for angle in (150, 205, 262):
        r = math.radians(angle)
        p.shot(x + math.cos(r) * 206, y + math.sin(r) * 206, angle + 180, 7, "#ff7a50", 3)
    p.title("3A  The Ring: everybody is inside")
    p.label(20, 110, "Eight sections, each\nwith two turrets and\na shield generator", (300, 196), PALE)
    p.label(20, 330, "Within 600 px every ship\nis faster than the beam,\nbut close to the Eye\nits guns hit more often", (468, 296), SAFE)
    p.label(925, 90, "A lost section stops\nfiring. What breaks off\ndrifts inside and stops\nthe beam", (702, 232), PLAYERS[0])
    p.label(925, 420, "The beam turns all\nthe time, 5 degrees\nevery second", (800, 404), RED)
    p.label(20, 560, "When half of the sections\nare gone, a second beam\ncomes out of the other side", (544, 336), HOT)
    p.save("Fight_3A_Ring")


def fight_lance():
    p = Picture(8, CORE)
    s, turn = 0.36, 62
    a = math.radians(turn - 90)
    dx, dy = math.cos(a), math.sin(a)
    x, y = 330, 424
    nose = (x + dx * 950 * s, y + dy * 950 * s)
    p.lane(nose[0], nose[1], nose[0] + dx * 700, nose[1] + dy * 700, 96, "#ff4fc0", 0.2)
    for width, color, strength in ((40, "#d646a0", 0.16), (16, "#ffbef0", 0.2)):
        p.line(*nose, nose[0] + dx * 700, nose[1] + dy * 700, color, width, f'opacity="{strength}"')
    p.sprite("Lance", x, y, s, turn)
    p.glow(*nose, 46, "#ff7ad6", 0.85)
    p.rock(1010, 64, 26)
    # From the middle of the picture into the scene
    def on(px, py):
        px, py = (px - 400) * s, (py - 950) * s
        c, d = math.cos(math.radians(turn)), math.sin(math.radians(turn))
        return x + px * c - py * d, y + px * d + py * c
    p.blast(*on(700, 1600), 17)
    p.ship("Hauler", 318, 594, 0.36, -20, 1)
    ship = (nose[0] + dx * 190, nose[1] + dy * 190)
    p.ship("Interceptor", *ship, 0.36, turn + 180, 0)
    p.ship("Nest", 560, 520, 0.36, -62, 3)
    for i in range(3):
        p.shot(ship[0] - dx * (50 + i * 38), ship[1] - dy * (50 + i * 38), turn + 90, 8, "#66d9ff", 3)
    for i in range(3):
        p.shot(300 - i * 9, 545 - i * 24, -110, 7, "#ffb066", 3)
    reactor = on(576, 1500)
    p.blast(*reactor, 13)
    p.title("3B  The Lance: a ship built around one gun")
    p.label(840, 300, "The lane crosses the whole arena.\n6 seconds, and it can't turn any\nmore for the last 3", (960, 142), "#ff8ad8")
    p.label(706, 408, "The only way to hurt the core\nat the end: shoot into the muzzle\nwhile it loads", (ship[0] + 6, ship[1] + 34), PLAYERS[0])
    p.label(20, 90, "Without the thrusters on one\nside it turns slowly that way", (on(56, 850)[0], on(56, 850)[1]), PALE)
    p.label(20, 232, "Two reactors feed the gun.\nEach one that is lost makes\nit load 2 seconds longer", on(224, 1500), "#ff8ad8")
    p.label(520, 622, "Next to the hull the gun can't hit, but six turrets can", (548, 536), PLAYERS[3])
    p.save("Fight_3B_Lance")


def fight_gate():
    p = Picture(9, CORE)
    p.panels(("3C  The gate brings back what you have beaten", "The last 90 seconds"))
    p.begin(0, 0, W / 2 - 1, H)
    x, y, s = 288, 262, 0.4
    p.glow(x, y, 210, "#5a1ec0", 0.5)
    p.sprite("Gate", x, y, s, 0)
    p.sprite("Vanguard", x + 8, y + 116, 0.4, 176, 'style="filter: hue-rotate(250deg) saturate(1.6) brightness(1.5)" opacity="0.92"')
    p.glow(x + 6, y + 60, 40, "#b060ff", 0.6)
    p.wing("Enemy_fighter", x - 66, y + 196, 190, 3, 0.8, 13)
    p.wing("Enemy_bomber", x + 86, y + 192, 170, 3, 0.8, 13)
    p.ship("Hauler", 96, 520, 0.4, 34, 1)
    p.ship("Interceptor", 486, 520, 0.4, -30, 0)
    for i in range(3):
        p.shot(462 - i * 9, 482 - i * 24, -110, 7, "#66d9ff", 3)
    p.label(20, 84, "Four pylons\nhold it open", (128, 128), PALE)
    p.label(330, 610, "The Vanguard again, with 35%\nof its hull and only one hangar", (x + 30, y + 190), "#c79aff", "start")
    p.label(20, 610, "A new visitor every 30 seconds", None, PALE)
    p.end()
    p.begin(W / 2 + 1, 0, W / 2, H)
    o = W / 2
    x, y, s = o + 288, 246, 0.4
    p.glow(x, y, 220, "#6a20d8", 0.7)
    p.sprite("Gate_last_seconds", x, y, s, 0)
    for side in (1, -1):
        p.blast(x + side * 152, y + 152, 24)
    p.blast(x - 152, y - 152, 24)
    p.ship("Hauler", o + 280, 548, 0.4, 0, 1)
    p.ship("Interceptor", o + 526, 236, 0.4, -60, 0)
    p.ship("Juggernaut", o + 96, 572, 0.36, 30, 3)
    for i in range(3):
        p.shot(o + 502 - i * 16, 196 - i * 24, -124, 7, "#66d9ff", 3)
    for i in range(14):
        a = p.rng.uniform(0, 360)
        p.arc(x, y, p.rng.uniform(225, 300), a, a + p.rng.uniform(8, 22), VIOLET, 2, 'opacity="0.55"')
    p.label(o + 16, 452, "A dreadnought comes\nthrough. How far it is\nis the only clock", (x - 22, y + 176), RED)
    p.label(o + 360, 490, "Destroy the last pylon in time,\nand the gate shuts and\ncuts it in half", (x + 162, y - 136), SAFE)
    p.label(o + 288, 634, "The hole pulls more with every lost pylon", None, "#c79aff", "middle")
    p.end()
    p.save("Fight_3C_Gate")


# =========================
# SIZES, AND THE WHOLE RING
# =========================


def sizes(name, title, tint, scale, items, width=1500, height=640):
    """Items: picture, x, and what is written below."""
    p = Picture(20, tint, width, height)
    p.title(title, 24, 38, 22)
    base = height - 74
    for picture, x, text, is_new in items:
        if picture == "Ring":
            put_ring(p, x, base - 1590 * scale - 6, scale, 22.5)
            p.sprite("Ring_eye", x, base - 1590 * scale - 6, scale)
        else:
            _, w, h = p.file(picture)
            look = 'style="filter: brightness(1.5)"' if picture in ("Interceptor", "Ship.png") else ""
            p.sprite(picture, x, base - h * scale / 2, scale, 0, look)
        p.label(x, height - 40, text, None, "#ffffff" if is_new else "#94a8c4", "middle", 16)
    p.save(name)


def whole_ring():
    p = Picture(30, CORE, 1040, 1040)
    p.parts.clear()
    put_ring(p, 520, 520, 0.32, 22.5)
    p.sprite("Ring_eye", 520, 520, 0.32)
    p.save("Ring_whole_small", True)


def all_sizes():
    ship, big = ("Interceptor", "Interceptor"), ("Ship.png", "Hauler")
    sizes("Sizes_1", "Sector 1, the border", BORDER, 0.72, (
        (ship[0], 90, ship[1], False), (big[0], 236, big[1], False), ("Vanguard", 432, "The Vanguard (now)", False),
        ("Flagship", 738, "1A  The Flagship", True), ("Flight_deck", 1070, "1B  The Flagship, one deck", True), ("Ironclad", 1356, "1C  The Ironclad", True)))
    p = Picture(20, DEEP, 1640, 640)
    p.title("Sector 2, the deep", 24, 38, 22)
    s, base = 0.44, 566
    p.sprite("Interceptor", 50, base - 100 * s, s, 0, 'style="filter: brightness(1.5)"')
    p.sprite("Ship.png", 120, base - 150 * s, s, 0, 'style="filter: brightness(1.5)"')
    # The Hive with seven segments, as for two players
    places = [(222, 190), (262, 236), (296, 290), (300, 352), (270, 406), (224, 444), (196, 496), (214, 548)]
    kinds = ["Hive_gun", "Hive_missile", "Hive_brood", "Hive_mine", "Hive_gun", "Hive_missile", "Hive_brood"]
    for (x, y), kind in reversed(list(zip(places[1:], kinds))):
        p.sprite(kind, x, y, s)
    p.sprite("Hive_head", *places[0], s, -40)
    p.sprite("Kraken", 630, base - 465 * s, s)
    p.sprite("Angler_open", 1030, base - 300 * s, s)
    p.sprite("Bloom_open", 1384, base - 510 * s, s)
    for x, text, new in ((50, "Interceptor", 0), (128, "Hauler", 0), (262, "The Hive (now)", 0), (630, "2A  The Kraken", 1), (1030, "2B  The Angler", 1), (1384, "2C  The Bloom", 1)):
        p.label(x, 600, text, None, "#ffffff" if new else "#94a8c4", "middle", 16)
    p.save("Sizes_2")
    sizes("Sizes_3", "Sector 3, the core (about four times smaller than sector 1)", CORE, 0.168, (
        ("Ship.png", 36, "Hauler", False), ("Capital_ship", 480, "The Capital ship (now)", False), ("Ring", 1158, "3A  The Ring", True),
        ("Lance", 1520, "3B  The Lance", True), ("Gate", 1720, "3C  The Last Gate", True)), 1860, 660)


def pencil():
    """All of them as pencil on paper, which is what most players see."""
    p = Picture(40, BORDER, 1500, 960)
    p.title("The same nine in the Workshop style", 24, 38, 22)
    cells = (("Flagship", "1A"), ("Flight_deck", "1B"), ("Ironclad", "1C"), ("Lance", "3B"), ("Kraken", "2A"),
             ("Angler_open", "2B"), ("Bloom_open", "2C"), ("Gate", "3C"), ("Ring_section", "3A, one of eight sections"), ("Ring_eye", "3A, the Eye"))
    for i, (name, text) in enumerate(cells):
        x, y = 150 + i % 5 * 300, 270 + i // 5 * 450
        _, w, h = p.file("workshop/" + name)
        fit = min(280 / w, 380 / h)
        p.sprite("workshop/" + name, x, y, fit, 0, 'style="image-rendering: auto"')
        p.label(x, y + 215, text, None, TEXT, "middle", 16)
    p.save("Pencil_style")


SKETCHES = {
    "1A": fight_flagship, "1B": fight_deck, "1C": fight_ironclad, "2A": fight_kraken, "2B": fight_angler, "2C": fight_bloom,
    "3A": fight_ring, "3B": fight_lance, "3C": fight_gate, "ring": whole_ring, "sizes": all_sizes, "pencil": pencil,
}

if __name__ == "__main__":
    # A few at once, because the browser takes 2 seconds for each. Not more, they are heavy.
    with ThreadPoolExecutor(4) as pool:
        for done in [pool.submit(SKETCHES[key]) for key in sys.argv[1:] or SKETCHES]:
            done.result()
