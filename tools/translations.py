"""Finds every English text of the game and keeps the other languages up to date.

    python tools/translations.py          looks what is missing or wrong
    python tools/translations.py --add    also writes what is missing into the files, still empty

English is the key: it stays in the code (scripts/), the data (data/*.tres) and the scenes, and
translations/*.po say what it is in each language. A text that this finds and that nobody ever
reads belongs into NOT_TEXT or NOT_TEXT_LINE below.
"""
import glob
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FOLDER = os.path.join(ROOT, "translations")

# What players read in the data and the scenes
FIELDS = {
    "SquadName", "EncounterName", "Objective", "BossLine", "LayoutName", "Text", "Result", "FightResult",
    "NeedName", "EventName", "Description", "Fails", "ItemName", "ShipName", "text", "placeholder_text",
    "tooltip_text", "Hint", "Tip",
}

# Names of values in the code that are shown as they are
FROM_CODE = [
    "Combat", "Event", "Elite", "Repair", "Market", "Salvage", "Boss",
    "Small", "Medium", "Large", "Shield", "Utility", "Engine", "Hangar", "Reactor",
    "Common", "Uncommon", "Rare", "Easy", "Normal", "Hard", "Brutal",
    "Energy", "Kinetic", "Plasma", "energy", "kinetic", "plasma",
    "Space", "Up", "Down", "Left", "Right",

    # Single small words, which this can't tell apart from names in the code
    "speed", "accel", "turn", "reverse", "brakes", "power", "shield", "dmg/s", "ready", "done", "market", "package",
    "Energy damage", "Kinetic damage", "Plasma damage",
    "attack", "defend", "landing", "inside", "blocked", "jammed", "used", "replaces", "full", "off", "broken",
    "wings", "lost", "free", "destroyed", "none", "once", "ships", "bombers", "fighters", "tool",
    " credits", " missiles",
    "north", "northeast", "east", "southeast", "south", "southwest", "west", "northwest",

    # On the touch screen
    "FOCUS", "MARK", "WINGS", "CLOAK", "REWIND", "LINK", "MENU", "FIRE",
]

NOT_TEXT_FILES = {"UiLook.cs", "Pointer.cs", "VisualStyle.cs", "Words.cs", "RunLog.cs", "SheetScene.cs", "LobbyManager.cs", "FightSounds.cs", "Sounds.cs"}

# A line of code with one of these never has a text for players
NOT_TEXT_LINE = re.compile(
    r"ThemeTypeVariation|GD\.Load|GD\.Print|PushError|PushWarning|AddTheme|res://|user://|HasNode|FindChild|"
    r"SetMeta|GetMeta|HasMeta|Exception|SetShaderParam|TweenProperty|Name = \"|GetTheme|"
    r"\[\"\w+\"\] = new|AddButton\(\"\w+Button\"|case \"|case \[|PortMapping|LoadThreaded|EndsWith|StartsWith|Say\((_line|line),|Log\?"
)

NOT_TEXT = re.compile(
    r"^(margin_|utility_|seat_|key:|mouse:|AddressPanel/|Ship_\{|Enemy_\{|Use\{|HOST |JOIN |/\{0\}|"
    r"No preview scene|Previewing ship|Mount: |Selected mount|Not enough money for|Bought )|^[A-Z][a-z]+_[a-z]+$|^([A-Z][a-z]+([A-Z][a-z]+)+|Bow|CollisionShape2D|Sprite2D|M\{0\})$|^\w+(Button|Row|Toggle)$|^[\w/]+\.(png|tscn|ttf|cfg|json)$|\|\{"
)


def find_strings(code):
    """Every string in C#: start, end, prefix, text with {0} for what is in it, number of those."""
    found = []

    def scan(i, inside):
        depth = 0
        while i < len(code):
            c = code[i]
            if code.startswith("//", i):
                i = code.find("\n", i)
                if i < 0:
                    return len(code)
            elif code.startswith("/*", i):
                i = code.find("*/", i) + 2
            elif c == "'":
                i += 1
                while code[i] != "'":
                    i += 2 if code[i] == "\\" else 1
                i += 1
            elif match := re.match(r'(\$@|@\$|\$|@)?"', code[i:i + 3]):
                i = read(i, match.group(1) or "")
            else:
                if inside:
                    if c in "([{":
                        depth += 1
                    elif c == "}" and depth == 0 or c == ":" and depth == 0:
                        return i
                    elif c in ")]}":
                        depth -= 1
                i += 1
        return i

    def read(start, prefix):
        i = start + len(prefix) + 1
        text = ""
        count = 0
        while True:
            c = code[i]
            if c == '"':
                if "@" in prefix and code[i + 1] == '"':
                    text += '"'
                    i += 2
                    continue
                break
            if c == "\\" and "@" not in prefix:
                text += {"n": "\n", "t": "\t"}.get(code[i + 1], code[i + 1])
                i += 2
            elif "$" in prefix and c in "{}" and code[i + 1] == c:
                text += c
                i += 2
            elif "$" in prefix and c == "{":
                i = scan(i + 1, True)
                if code[i] == ":":
                    i = code.index("}", i)
                text += "{%d}" % count
                count += 1
                i += 1
            else:
                text += c
                i += 1
        found.append((start, i + 1, prefix, text, count))
        return i + 1

    scan(0, False)
    return sorted(found)


def join_strings(code, strings):
    """Those with a + between them are one text."""
    levels = {}
    for string in strings:
        level = sum(1 for other in strings if other[0] < string[0] and string[1] <= other[1])
        levels.setdefault(level, []).append(string)

    for same in levels.values():
        start, end, prefix, text, count = same[0]
        for other in same[1:]:
            if re.fullmatch(r"\s*\+\s*", code[end:other[0]]):
                text += re.sub(r"\{(\d+)\}", lambda m: "{%d}" % (int(m.group(1)) + count), other[3]) \
                    if other[4] else other[3]
                end, prefix, count = other[1], prefix + other[2], count + other[4]
                continue
            yield start, prefix, text, count
            start, end, prefix, text, count = other
        yield start, prefix, text, count


def looks_like_text(text, count):
    letters = re.sub(r"\{\d+\}", "", text)
    if not re.search(r"[A-Za-z]", letters):
        return False
    if count:
        return True
    return " " in text.strip() and re.search(r"[A-Za-z]{2}", text) or re.match(r"^[A-Z][a-z]", text)


def read_code(texts):
    for path in sorted(glob.glob(os.path.join(ROOT, "scripts", "*.cs"))):
        name = os.path.basename(path)
        if name in NOT_TEXT_FILES:
            continue
        code = open(path, encoding="utf-8-sig", newline="").read().replace("\r\n", "\n")
        for start, _, text, count in join_strings(code, find_strings(code)):
            line = code[code.rfind("\n", 0, start) + 1:(code.find("\n", start) + 1 or len(code) + 1) - 1]
            # The name of a node, but what it shows can be in the same line
            if re.search(r"GetNode(OrNull)?(<\w+>)?\($", code[max(0, start - 60):start]):
                continue
            is_shown = re.search(r"(Words\.T|FightInput\.Adapt)\([^\"]*$", line[:start - code.rfind("\n", 0, start) - 1])
            if NOT_TEXT.search(text) or not is_shown and NOT_TEXT_LINE.search(line):
                continue
            if looks_like_text(text, count) or is_shown and re.search("[A-Za-z]", re.sub(r"\{\d+\}", "", text)):
                texts.setdefault(text, "scripts/" + name)


def read_resources(texts):
    paths = sorted(glob.glob(os.path.join(ROOT, "data", "*.tres")))
    paths += sorted(glob.glob(os.path.join(ROOT, "*.tscn")))
    for folder in ("encounters", "enemies", "weapons", "components"):
        paths += sorted(glob.glob(os.path.join(ROOT, folder, "**", "*.tscn"), recursive=True))
    for path in paths:
        source = open(path, encoding="utf-8", newline="").read().replace("\r\n", "\n")
        for name, text in re.findall(r'^(\w+) = "((?:[^"\\]|\\.)*)"', source, re.S | re.M):
            text = re.sub(r"\\(.)", lambda m: {"n": "\n", "t": "\t"}.get(m.group(1), m.group(1)), text)
            if name in FIELDS and re.search("[A-Za-z]{2}", text):
                texts.setdefault(text, os.path.relpath(path, ROOT).replace("\\", "/"))


def read_enemies(texts):
    """Their names come from the names of their files, see Enemy.GetName. OddNames there has
    the others, and read_code finds those."""
    code = open(os.path.join(ROOT, "scripts", "Enemy.cs"), encoding="utf-8-sig").read()
    odd = set(re.findall(r'\["(\w+)"\] = "', code[code.index("OddNames = new()"):].split("};")[0]))
    for path in sorted(glob.glob(os.path.join(ROOT, "enemies", "*.tscn"))):
        if re.search(r'^Tip = "', open(path, encoding="utf-8").read(), re.M):
            name = os.path.basename(path)[:-5]
            if name in odd:
                continue
            texts.setdefault(" ".join(word.capitalize() for word in name.split("_")), "enemies/" + name + ".tscn")


def find_texts():
    texts = {}
    read_code(texts)
    read_resources(texts)
    read_enemies(texts)
    for text in FROM_CODE:
        texts.setdefault(text, "names in the code")
    return texts


def quote(text):
    return '"' + text.replace("\\", "\\\\").replace('"', '\\"').replace("\n", "\\n") + '"'


def unquote(text):
    return re.sub(r"\\(.)", lambda m: {"n": "\n", "t": "\t"}.get(m.group(1), m.group(1)), text)


def read_po(path):
    found = {}
    for key, text in re.findall(r'^msgid "((?:[^"\\]|\\.)*)"\nmsgstr "((?:[^"\\]|\\.)*)"', open(path, encoding="utf-8").read(), re.M):
        if key:
            found[unquote(key)] = unquote(text)
    return found


def write_po(path, language, texts, translated):
    with open(path, "w", encoding="utf-8", newline="\n") as file:
        file.write('msgid ""\nmsgstr "Language: %s\\nContent-Type: text/plain; charset=UTF-8\\n'
                   'Content-Transfer-Encoding: 8bit\\n"\n' % language)
        last = None
        for text, source in texts.items():
            file.write("\n")
            if source != last:
                file.write("#: %s\n" % source)
                last = source
            file.write("msgid %s\nmsgstr %s\n" % (quote(text), quote(translated.get(text, ""))))


def check(language, texts, translated):
    problems = ["missing: " + repr(text) + "   " + source for text, source in texts.items() if not translated.get(text)]
    problems += ["not used any more: " + repr(text) for text in translated if text not in texts]
    for text, other in translated.items():
        if not other:
            continue
        if set(re.findall(r"\{\d+\}", text)) != set(re.findall(r"\{\d+\}", other)):
            problems.append("other {0} than in English: " + repr(text))
        for name, side in (("start", 0), ("end", -1)):
            if text[side].isspace() != other[side].isspace():
                problems.append("other space at the %s: %r" % (name, text))
        if text.count("\n") != other.count("\n"):
            problems.append("other number of lines: " + repr(text))
        # A label translates what it gets, also when that is translated already
        if other != text and translated.get(other, other) != other:
            problems.append("is translated twice: %r -> %r -> %r" % (text, other, translated[other]))
    print("%s: %d texts, %d problems" % (language, len(texts), len(problems)))
    return problems


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    texts = find_texts()
    has_problems = False
    for path in sorted(glob.glob(os.path.join(FOLDER, "*.po"))):
        language = os.path.basename(path)[:-3]
        translated = read_po(path)
        problems = check(language, texts, translated)
        has_problems |= bool(problems)
        for problem in problems:
            print("   " + problem)
        if "--add" in sys.argv:
            write_po(path, language, texts, translated)
    sys.exit(1 if has_problems else 0)


if __name__ == "__main__":
    main()
