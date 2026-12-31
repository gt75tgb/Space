"""Adds up the logs of all runs and prints what they say about the balance.

The host of every run writes one file, see scripts/RunLog.cs.

    python tools/read_runs.py                   all runs on this PC
    python tools/read_runs.py folder            files that somebody else has sent
    python tools/read_runs.py --version 0.8.3   only runs with this version
    python tools/read_runs.py --players 2       only fights that two players started
    python tools/read_runs.py --mode arena      arenas, which are left out otherwise
    python tools/read_runs.py --mode invasion   the same for invasions, with what invaders did
"""

import argparse
import json
import os
import sys
from collections import defaultdict
from pathlib import Path

FORMAT = 1

# With fewer than this, a number says very little
FEW = 5


def default_folder():
    return Path(os.environ.get("APPDATA", "")) / "Godot" / "app_userdata" / "Space" / "runs"


def read(folder, version, mode):
    runs = []

    for path in sorted(folder.glob("*.json")):
        try:
            run = json.loads(path.read_text(encoding="utf-8"))
        except (OSError, ValueError) as error:
            print(f"Left out {path.name}: {error}")
            continue

        if not isinstance(run, dict) or run.get("Format") != FORMAT:
            print(f"Left out {path.name}: it has another format")
        # Older files don't say it, because there were only runs
        elif version in (None, run["Version"]) and (run.get("Mode") or "Run").lower() == mode:
            runs.append(run)

    return runs


def table(title, columns, rows, note=""):
    print(f"\n{title}")

    if not rows:
        print("  nothing yet")
        return

    rows = [[str(cell) for cell in row] for row in rows]
    widths = [max(len(row[i]) for row in [columns] + rows) for i in range(len(columns))]

    # Names to the left, numbers to the right
    for row in [columns, ["-" * width for width in widths]] + rows:
        print("  " + "  ".join(
            cell.ljust(width) if i == 0 else cell.rjust(width)
            for i, (cell, width) in enumerate(zip(row, widths))))

    if note:
        print(f"  {note}")


def share(part, whole):
    return f"{100 * part / whole:.0f}%" if whole else "-"


def few(count):
    return f"{count} (few)" if count < FEW else str(count)


def show_runs(runs):
    results = defaultdict(int)

    for run in runs:
        results[run["Result"] or "left before the end"] += 1

    print(f"{len(runs)} runs: " + ", ".join(f"{count} {name}" for name, count in sorted(results.items())))
    print("Versions: " + ", ".join(sorted({run["Version"] for run in runs})))


def fight_row(name, fights):
    players = [player for fight in fights for player in fight["Players"]]
    lost = sum(player["HullLost"] for player in players)

    return [
        name,
        few(len(fights)),
        share(sum(fight["IsWon"] for fight in fights), len(fights)),
        f"{sum(fight['Seconds'] for fight in fights) / len(fights):.0f} s",
        f"{lost / len(players):.0f}" if players else "-",
        share(lost, sum(player["MaxHull"] for player in players)),
        share(sum(player["HullLostToCollisions"] for player in players), lost),
        sum(player["IsDestroyed"] for player in players),
    ]


FIGHT_COLUMNS = ["", "Fights", "Won", "Length", "Hull lost", "Of its hull", "By collisions", "Ships lost"]


# Older files don't have it, and ten stops in every sector
def get_sector(fight):
    return fight.get("Sector") or (fight["Stop"] - 1) // 10 + 1


def show_fights(fights, mode):
    groups = [
        ("Fights by wave", lambda fight: f"Wave {fight['Wave']:2}") if mode == "arena"
        else ("Fights by sector", lambda fight: f"Sector {get_sector(fight)}"),
        ("Fights by players", lambda fight: "1 player" if len(fight["Players"]) == 1 else f"{len(fight['Players'])} players"),
        ("Fights by ship", None),
        ("Fights by name", lambda fight: fight["Name"]),
    ]

    for title, key in groups:
        found = defaultdict(list)

        for fight in fights:
            if key is not None:
                found[key(fight)].append(fight)
                continue

            # Only those who flew it
            for ship in {player["Ship"] for player in fight["Players"]}:
                found[ship].append(
                    fight | {"Players": [player for player in fight["Players"] if player["Ship"] == ship]})

        table(title, FIGHT_COLUMNS, [fight_row(name, found[name]) for name in sorted(found)],
              "Hull lost is for one player and one fight." if key is None else "")


def show_weapons(fights):
    found = defaultdict(lambda: defaultdict(float))

    for fight in fights:
        for player in fight["Players"]:
            whole = sum(weapon["Damage"] for weapon in player["Weapons"])

            for weapon in player["Weapons"]:
                entry = found[(weapon["Size"], weapon["Name"])]
                entry["fights"] += 1
                entry["damage"] += weapon["Damage"]
                entry["whole"] += whole
                entry["seconds"] += player["Seconds"] * weapon["Count"]
                entry["destroyed"] += weapon["Destroyed"]
                entry["shot down"] += weapon["ShotDown"]

    sizes = ["Small", "Medium", "Large", "Hangar"]

    for size in sizes + sorted({size for size, _ in found} - set(sizes)):
        names = [name for other, name in found if other == size]
        rows = []

        for name in sorted(names, key=lambda name: -found[(size, name)]["damage"] / max(found[(size, name)]["seconds"], 1)):
            entry = found[(size, name)]
            rows.append([
                name,
                few(int(entry["fights"])),
                f"{entry['damage'] / entry['seconds']:.1f}" if entry["seconds"] else "-",
                share(entry["damage"], entry["whole"]),
                f"{entry['damage']:.0f}",
                int(entry["destroyed"]),
                int(entry["shot down"]),
            ])

        if rows:
            table(
                f"{size} weapons" if size else "Everything else",
                ["", "Fights", "Damage per second", "Of the player's", "All damage", "Destroyed", "Shot down"],
                rows,
                "Damage per second is for one weapon, over the whole fight and not only while it fires."
                if size == "Small" else "")


def show_primes(fights):
    found = defaultdict(list)

    for fight in fights:
        # Fights from before there were tricks don't have it
        for prime in fight.get("Primes") or []:
            found[prime["Trick"]].append((prime, fight))

    rows = []

    for trick, entries in sorted(found.items()):
        # Every fight only once, also when two of them were there
        there = {id(fight): fight for _, fight in entries}.values()
        players = [player for fight in there for player in fight["Players"]]
        gone = [prime["Seconds"] for prime, _ in entries if prime["IsDestroyed"]]

        rows.append([
            trick,
            few(len(entries)),
            share(len(gone), len(entries)),
            f"{sum(gone) / len(gone):.0f} s" if gone else "-",
            share(sum(fight["IsWon"] for fight in there), len(there)),
            share(sum(player["HullLost"] for player in players), sum(player["MaxHull"] for player in players)),
        ])

    if rows:
        table("Prime enemies by trick", ["", "Seen", "Destroyed", "After", "Fights won", "Hull lost"], rows,
              "Hull lost is in the whole fight, for one player, as a part of its hull.")


def show_enemies(fights):
    """How much more an enemy does when an invader flies it. The threat stays the same, so this
    says how much harder an invasion really is."""
    kinds = defaultdict(lambda: defaultdict(lambda: [0, 0.0, 0.0, 0]))

    for fight in fights:
        for enemy in fight.get("Enemies") or []:
            entry = kinds[enemy["Name"]][enemy["IsFlown"]]
            entry[0] += enemy["Count"]
            entry[1] += enemy["Seconds"]
            entry[2] += enemy["Damage"]
            entry[3] += enemy["Destroyed"]

    rows = []

    def rate(entry):
        return entry[2] / entry[1] if entry[1] else 0

    for name, both in sorted(kinds.items(), key=lambda pair: -pair[1][True][0]):
        flown, game = both[True], both[False]

        if not flown[0]:
            continue

        rows.append([
            name, few(flown[0]), few(game[0]),
            f"{flown[1] / flown[0]:.0f}", f"{game[1] / game[0]:.0f}" if game[0] else "-",
            f"{rate(flown):.2f}", f"{rate(game):.2f}" if game[0] else "-",
            f"{rate(flown) / rate(game):.1f}x" if rate(game) else "-",
        ])

    table("Enemies that invaders flew, and the same ones without",
          ["Enemy", "Flown", "Not", "Seconds", "Not", "Damage/s", "Not", "Better"], rows,
          "Damage is before shields and armor. Seconds are for each one, until it was lost or left.")


def show_upgrades(runs):
    found = defaultdict(lambda: [0, 0])

    for run in runs:
        for upgrade in run["Upgrades"]:
            found[(upgrade["Type"], upgrade["Picked"])][0] += 1
            found[(upgrade["Type"], upgrade["Picked"])][1] += 1
            found[(upgrade["Type"], upgrade["Refused"])][1] += 1

    rows = [
        [f"{kind}: {name}", few(offered), picked, share(picked, offered)]
        for (kind, name), (picked, offered) in sorted(
            found.items(), key=lambda pair: (pair[0][0], -pair[1][0] / pair[1][1]))
    ]
    table("Upgrades", ["", "Offered", "Picked", "How often"], rows,
          "Only offers where somebody took one of the two. 50% means that both are as good.")


def show_augments(runs):
    found = defaultdict(lambda: [0, 0])

    for run in runs:
        # Runs from before there were any don't have it
        for augment in run.get("Augments", []):
            found[augment["Picked"]][0] += 1

            for name in augment["Offered"]:
                found[name][1] += 1

    rows = [
        [name, few(offered), picked, share(picked, offered)]
        for name, (picked, offered) in sorted(found.items(), key=lambda pair: (-pair[1][0] / max(pair[1][1], 1), pair[0]))
    ]

    if rows:
        table("Augments", ["", "Offered", "Picked", "How often"], rows,
              "Only offers where somebody took one.")


def main():
    parser = argparse.ArgumentParser(description="Adds up the logs of all runs.")
    parser.add_argument("folder", nargs="?", type=Path, default=default_folder())
    parser.add_argument("--version", help="only runs with this version of the game")
    parser.add_argument("--players", type=int, help="only fights that so many players started")
    parser.add_argument("--mode", choices=["run", "arena", "daily", "invasion"], default="run",
                        help="normal runs, or those of another mode")
    options = parser.parse_args()

    # Names of players can have any letters
    sys.stdout.reconfigure(encoding="utf-8")

    runs = read(options.folder, options.version, options.mode)

    if not runs:
        print(f"No {options.mode}s in {options.folder}")
        return

    fights = [
        fight for run in runs for fight in run["Fights"]
        if options.players in (None, len(fight["Players"]))
    ]

    show_runs(runs)
    show_fights(fights, options.mode)
    show_weapons(fights)
    show_primes(fights)

    if options.mode == "invasion":
        show_enemies(fights)
    show_upgrades(runs)
    show_augments(runs)


if __name__ == "__main__":
    main()
