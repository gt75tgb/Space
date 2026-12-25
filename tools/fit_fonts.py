"""Makes the handwriting of the Logbook look bigger, so that every text size in the game
fits both looks. Only two numbers inside the font files change: how many units a letter
has, and how high a line is. The license (ui/fonts/OFL-*.txt) allows that.

	python tools/fit_fonts.py <folder with the original PatrickHand files>
"""
import struct
import sys
from pathlib import Path

# 1000 in the original. Fewer units make the letters bigger.
UNITS = 885

# Together the height of a line, about the same as in the font that Godot brings along
ASCENT, DESCENT = 925, 280

OUT = Path(__file__).parent.parent / "ui" / "fonts"


def fit(source: Path, target: Path):
	data = bytearray(source.read_bytes())
	count = struct.unpack(">H", data[4:6])[0]
	tables = {}

	for i in range(count):
		at = 12 + i * 16
		start, length = struct.unpack(">II", data[at + 8:at + 16])
		tables[bytes(data[at:at + 4])] = (at, start, length)

	_, head, _ = tables[b"head"]
	_, hhea, _ = tables[b"hhea"]
	_, os2, _ = tables[b"OS/2"]
	struct.pack_into(">H", data, head + 18, UNITS)
	struct.pack_into(">hhh", data, hhea + 4, ASCENT, -DESCENT, 0)
	struct.pack_into(">hhhHH", data, os2 + 68, ASCENT, -DESCENT, 0, ASCENT, DESCENT)

	# Every table says what the sum of its numbers is
	struct.pack_into(">I", data, head + 8, 0)

	for at, start, length in tables.values():
		struct.pack_into(">I", data, at + 4, add_up(data[start:start + length]))

	struct.pack_into(">I", data, head + 8, (0xB1B0AFBA - add_up(data)) & 0xFFFFFFFF)
	target.write_bytes(data)


def add_up(data) -> int:
	data = bytes(data) + bytes(-len(data) % 4)
	return sum(struct.unpack(f">{len(data) // 4}I", data)) & 0xFFFFFFFF


if __name__ == "__main__":
	folder = Path(sys.argv[1])

	for name in ("PatrickHand-Regular", "PatrickHandSC-Regular"):
		fit(folder / f"{name}.ttf", OUT / f"{name.replace('-Regular', '-Fitted')}.ttf")
