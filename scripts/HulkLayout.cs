using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Inside a dead capital ship, from the hangar at the stern to the bridge at the
// bow, where its core still runs. Sections one after the other, with bulkheads
// in between. More players get more sections, and a wider and higher hull.
public partial class HulkLayout : BuiltLayout
{
	[Export]
	public PackedScene CoreScene;

	[Export]
	public PackedScene GunScene;

	[Export]
	public PackedScene DoorScene;

	[Export]
	public PackedScene CacheScene;

	[Export]
	public PackedScene CargoScene;

	private enum Section
	{
		Hangar,
		Engines,
		Cargo,
		Crew,
		Tunnel,
		Bridge
	}

	// Squares from one bulkhead to the next
	private const int SectionWidth = 9;

	// How many sections, for one to four players
	private static readonly int[] SectionCounts = { 5, 6, 6, 7 };

	private Section[] _sections;

	// Corridors are this many squares wide
	private int Wide => Players <= 2 ? 3 : 4;

	private readonly List<Action> _furniture = new();
	private readonly List<CoolantVent> _vents = new();
	private readonly List<CableCurtain> _curtains = new();

	protected override Vector2I PickSize()
	{
		int count = SectionCounts[Players - 1];

		_sections = new Section[count];
		_sections[0] = Section.Hangar;
		_sections[^1] = Section.Bridge;

		// Never the same twice in a row
		var middle = new List<Section> { Section.Engines, Section.Cargo, Section.Crew, Section.Tunnel };
		Section last = Section.Hangar;

		for (int i = 1; i < count - 1; i++)
		{
			Section[] options = middle.Where(section => section != last).ToArray();
			last = Pick(options);
			_sections[i] = last;
		}

		return new Vector2I(count * SectionWidth + 1, Players <= 2 ? 17 : 21);
	}

	protected override void Carve()
	{
		for (int i = 0; i < _sections.Length; i++)
		{
			int left = i * SectionWidth;

			switch (_sections[i])
			{
				case Section.Hangar: CarveHangar(left); break;
				case Section.Engines: CarveEngines(left); break;
				case Section.Cargo: CarveCargo(left); break;
				case Section.Crew: CarveCrew(left); break;
				case Section.Tunnel: CarveTunnel(left); break;
				case Section.Bridge: CarveBridge(left); break;
			}
		}

		for (int i = 1; i < _sections.Length; i++)
			CarveDoorways(i * SectionWidth);
	}

	protected override void Furnish()
	{
		foreach (Action furnish in _furniture)
			furnish();

		AddBlocks(_sections.Length + 1, 5);
	}

	private int Middle => Rows / 2;

	// =========================
	// SECTIONS
	// =========================

	private void CarveHangar(int left)
	{
		Dig(left + 1, 3, SectionWidth - 1, Rows - 6);

		// Close to the stern, so that the whole ship is ahead
		StartArea = new Rect2I(left + 1, 3, 6, Rows - 6);
	}

	// A big room around the reactor, with vents that blow coolant
	private void CarveEngines(int left)
	{
		Dig(left + 1, 2, SectionWidth - 1, Rows - 4);
		Fill(left + 3, Middle - 2, 4, 5);

		Rooms.Add(GetCenter(new Rect2I(left + 1, 2, SectionWidth - 1, Middle - 4)));
		Rooms.Add(GetCenter(new Rect2I(left + 1, Middle + 3, SectionWidth - 1, Rows - Middle - 5)));

		_furniture.Add(() =>
		{
			AddVent(GetCorner(left + 2, Middle) + new Vector2(0f, Cell / 2f));
			AddVent(GetCorner(left + 8, Middle) + new Vector2(0f, Cell / 2f));
		});
	}

	// Stacks of cargo in the middle, which can be shot away, and lanes around them
	private void CarveCargo(int left)
	{
		Dig(left + 1, 2, SectionWidth - 1, Rows - 4);

		Rooms.Add(GetCenter(new Rect2I(left + 1, 2, 3, Rows - 4)));
		Rooms.Add(GetCenter(new Rect2I(left + 6, 2, 3, Rows - 4)));

		_furniture.Add(() =>
		{
			for (int y = 3; y + 2 <= Rows - 3; y += 4)
			{
				if (CargoScene != null)
					AddSpawned(CargoScene, GetCorner(left + 5, y + 1), Random.Next(4) * Mathf.Pi / 2f);
			}

			if (CacheScene != null)
			{
				int x = Random.Next(2) == 0 ? left + 1 : left + 8;
				int y = Random.Next(2) == 0 ? 2 : Rows - 3;
				AddSpawned(CacheScene, GetCenter(x, y), Random.NextSingle() * Mathf.Tau);
			}
		});
	}

	// Two long corridors, one way between them and cables that hide who is behind
	private void CarveCrew(int left)
	{
		int top = 2;
		int bottom = Rows - 2 - Wide;
		int across = left + 1 + Random.Next(SectionWidth - Wide);

		Dig(left + 1, top, SectionWidth - 1, Wide);
		Dig(left + 1, bottom, SectionWidth - 1, Wide);
		Dig(across, top, Wide, bottom - top + Wide);

		Rooms.Add(GetCenter(new Rect2I(left + 1, top, SectionWidth - 1, Wide)));
		Rooms.Add(GetCenter(new Rect2I(left + 1, bottom, SectionWidth - 1, Wide)));

		_furniture.Add(() =>
		{
			foreach (int row in new[] { top, bottom })
			{
				// Cables need a wall to hang from, and not only the way across opens it
				int[] places = new[] { left + 2, left + 6 }
					.Where(x => IsWall(x, row - 1) && IsWall(x + 1, row - 1))
					.ToArray();

				if (places.Length == 0)
					continue;

				int place = across > left + 4 ? places[0] : places[^1];
				AddCurtain(new Rect2(GetCorner(place, row), new Vector2(1.5f, Wide) * Cell));
			}
		});
	}

	// One narrow way that bends, with live cables across it. Its ends are never
	// higher or lower than the hangar and the bridge, so that it always meets them.
	private void CarveTunnel(int left)
	{
		int first = 3 + Random.Next(Rows - 5 - Wide);
		int second = 3 + Random.Next(Rows - 5 - Wide);
		int bend = left + 3 + Random.Next(SectionWidth - Wide - 3);

		DigCorridor(new Vector2I(left + 1, first), new Vector2I(bend, second), Wide);
		DigCorridor(new Vector2I(bend, second), new Vector2I(left + SectionWidth - Wide, second), Wide);

		Rooms.Add(GetCenter(new Rect2I(bend, second, Wide, Wide)));

		_furniture.Add(() =>
		{
			AddCable(left + 1 + (bend - left - 1) / 2, first);
			AddCable(Math.Min(bend + Wide + 1, left + SectionWidth - 1), second);
		});
	}

	// The core in the middle, and guns in the corners
	private void CarveBridge(int left)
	{
		var room = new Rect2I(left + 1, 3, SectionWidth - 2, Rows - 6);

		Dig(room.Position.X, room.Position.Y, room.Size.X, room.Size.Y);
		Rooms.Add(GetCenter(new Rect2I(left + 1, 3, 2, Rows - 6)));

		_furniture.Add(() =>
		{
			if (CoreScene != null)
				AddSpawned(CoreScene, GetCenter(room) + new Vector2(Cell / 2f, 0f), -Mathf.Pi / 2f);

			if (GunScene == null)
				return;

			var corners = new List<Vector2I>
			{
				new(room.Position.X + 1, room.Position.Y), new(room.Position.X + 1, room.End.Y - 1)
			};

			if (Players >= 3)
			{
				corners.Add(new Vector2I(room.End.X - 1, room.Position.Y));
				corners.Add(new Vector2I(room.End.X - 1, room.End.Y - 1));
			}

			foreach (Vector2I corner in corners)
				AddSpawned(GunScene, GetCenter(corner.X, corner.Y), 0f);
		});
	}

	// =========================
	// BULKHEADS
	// =========================

	// One or two doorways through the bulkhead in this column. A door shuts one of
	// them now and then, but only when there is another one.
	private void CarveDoorways(int column)
	{
		List<int> straight = FindOpenings(column - 1).Intersect(FindOpenings(column + 1)).ToList();

		var doorways = new List<int>();

		if (straight.Count > 0)
		{
			doorways.Add(Pick(straight));

			// Far enough apart that the door fits into the wall between them
			int[] second = straight
				.Where(row => Math.Abs(row - doorways[0]) >= Wide * 2 + 2)
				.ToArray();

			if (second.Length > 0)
				doorways.Add(Pick(second));
		}
		else
		{
			doorways.Add(JoinCrew(column));
		}

		foreach (int row in doorways)
			Dig(column, row, 1, Wide);

		if (doorways.Count < 2 || DoorScene == null)
			return;

		int shut = doorways[Random.Next(doorways.Count)];
		int other = doorways.First(row => row != shut);

		// It opens into the wall away from the other doorway
		float rotation = other > shut ? 0f : Mathf.Pi;

		_furniture.Add(() => AddSpawned(DoorScene, GetCorner(column, shut) + new Vector2(Cell / 2f, Wide * Cell / 2f), rotation));
	}

	// Only the two corridors of the crew can miss the section next to them. The one
	// that is closest gets a way up or down beside the bulkhead, as wide as all
	// others, or ships would be stuck where the two only touch at a corner. Returns
	// the row of the doorway.
	private int JoinCrew(int column)
	{
		bool isCrewAhead = _sections[column / SectionWidth] == Section.Crew;
		int crewColumn = isCrewAhead ? column + 1 : column - 1;
		int otherColumn = isCrewAhead ? column - 1 : column + 1;

		var pairs = FindOpenings(crewColumn)
			.SelectMany(crew => FindOpenings(otherColumn).Select(other => (Crew: crew, Other: other)))
			.ToList();
		int least = pairs.Min(pair => Math.Abs(pair.Crew - pair.Other));
		var (from, to) = Pick(pairs.Where(pair => Math.Abs(pair.Crew - pair.Other) == least).ToList());

		Dig(isCrewAhead ? column + 1 : column - Wide, Math.Min(from, to), Wide, least + Wide);
		return to;
	}

	// The rows where a whole corridor fits through this column
	private List<int> FindOpenings(int column) =>
		Enumerable.Range(1, Rows - 1 - Wide)
			.Where(row => Enumerable.Range(row, Wide).All(y => IsFloor(column, y)))
			.ToList();

	// =========================
	// THINGS IN THE ROOMS
	// =========================

	private void AddVent(Vector2 place)
	{
		var vent = new CoolantVent();
		vent.Setup(Run, place, Random.NextDouble() * 15.0);
		_vents.Add(vent);
		AddChild(vent);
	}

	private void AddCurtain(Rect2 area)
	{
		var curtain = new CableCurtain();
		curtain.Setup(Run, area, Random.Next());
		_curtains.Add(curtain);
		AddChild(curtain);
	}

	// Across a corridor that runs from left to right, at this column
	private void AddCable(int column, int top)
	{
		Vector2 from = GetCorner(column, top) + new Vector2(Cell / 2f, 0f);
		Vector2 to = from + new Vector2(0f, Wide * Cell);

		var cable = new LiveCable();
		cable.Setup(Run, from, to, Random.NextDouble() * 8.0);
		AddChild(cable);
	}

	public override bool IsInCloud(Vector2 point)
	{
		return base.IsInCloud(point) ||
			_vents.Any(vent => vent.Covers(point)) ||
			_curtains.Any(curtain => curtain.Covers(point));
	}
}
