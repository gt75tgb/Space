using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Inside a dead capital ship: one straight corridor from the hangar at the stern to
// the bridge at the bow, where its core still runs. It never bends, but what is in it
// changes from section to section. More players get more sections and a wider corridor.
public partial class HulkLayout : BuiltLayout
{
	[Export]
	public PackedScene CoreScene;

	[Export]
	public PackedScene GunScene;

	[Export]
	public PackedScene CacheScene;

	[Export]
	public PackedScene CargoScene;

	// Ships that have broken apart in here, only pictures
	[Export]
	public Godot.Collections.Array<Texture2D> WreckTextures { get; set; } = new();

	// Dark, so that nobody tries to fly around them
	[Export]
	public Color WreckColor = new(0.42f, 0.42f, 0.48f);

	private enum Section
	{
		Hangar,
		Engines,
		Cargo,
		Crew,
		Cables,
		Bridge
	}

	// Squares from the start of one section to the next
	private const int SectionWidth = 9;

	// Squares of wall above and below, enough for a block that breaks
	private const int WallHeight = 3;

	// How many sections, for one to four players
	private static readonly int[] SectionCounts = { 5, 6, 6, 7 };

	private const int WrecksPerSection = 3;

	// How far they are from both ends, or they would stick out of the hull
	private const float WreckRoom = 480f;

	// Corners along the line where a ship has broken
	private const int BreakPoints = 8;

	private readonly record struct WreckPiece(Texture2D Texture, Vector2[] Points, Vector2[] Uvs);

	private Section[] _sections;

	private readonly List<WallVent> _vents = new();
	private readonly List<CableCurtain> _curtains = new();
	private readonly List<WreckPiece> _wrecks = new();

	// Columns of the upper and the lower wall where something hangs, so no block goes there
	private readonly HashSet<(int Column, bool IsTop)> _taken = new();

	// The corridor in squares: how wide it is, its first row and the one behind its last
	private int Wide => Players <= 2 ? 6 : 8;
	private int Top => WallHeight;
	private int Bottom => WallHeight + Wide;

	protected override Vector2I PickSize()
	{
		int count = SectionCounts[Players - 1];

		_sections = new Section[count];
		_sections[0] = Section.Hangar;
		_sections[^1] = Section.Bridge;

		// Never the same twice in a row
		var middle = new List<Section> { Section.Engines, Section.Cargo, Section.Crew, Section.Cables };
		Section last = Section.Hangar;

		for (int i = 1; i < count - 1; i++)
		{
			Section[] options = middle.Where(section => section != last).ToArray();
			last = Pick(options);
			_sections[i] = last;
		}

		return new Vector2I(count * SectionWidth + 1, Wide + WallHeight * 2);
	}

	protected override void Carve()
	{
		Dig(1, Top, Columns - 2, Wide);

		// Close to the stern, so that the whole ship is ahead
		StartArea = new Rect2I(1, Top, 6, Wide);

		// One group in the middle of every section, and one in front of the core
		for (int i = 1; i < _sections.Length - 1; i++)
			Rooms.Add(GetCenter(new Rect2I(i * SectionWidth + 1, Top, SectionWidth - 1, Wide)));

		Rooms.Add(GetCenter(new Rect2I((_sections.Length - 1) * SectionWidth + 1, Top, 2, Wide)));
	}

	protected override void Furnish()
	{
		for (int i = 0; i < _sections.Length; i++)
		{
			int left = i * SectionWidth;

			switch (_sections[i])
			{
				case Section.Engines: FurnishEngines(left); break;
				case Section.Cargo: FurnishCargo(left); break;
				case Section.Crew: FurnishCrew(left); break;
				case Section.Cables: FurnishCables(left); break;
				case Section.Bridge: FurnishBridge(left); break;
			}
		}

		// Last, because they only go where nothing hangs from the wall
		AddBlocks(_sections.Length + 1, 5, cell =>
			!_taken.Contains((cell.X, cell.Y < Top)) && !_taken.Contains((cell.X + 1, cell.Y < Top)));

		ScatterWrecks();
	}

	// =========================
	// SECTIONS
	// =========================

	// The pipes leak everywhere here
	private void FurnishEngines(int left)
	{
		AddVents(left + 2, left + 4);
		AddVents(left + 6, left + 8);
	}

	// Stacks of cargo along the walls, which can be shot away
	private void FurnishCargo(int left)
	{
		AddVents(left + 4, left + 5);

		if (CargoScene != null)
		{
			bool isTopFirst = Random.Next(2) == 0;

			foreach (bool isFirst in new[] { true, false })
			{
				int column = isFirst ? left + 2 : left + 8;

				// The corridor of a big party has room for one on both sides
				if (Players >= 3 || isFirst == isTopFirst)
					AddSpawned(CargoScene, GetCorner(column, Top + 1), Random.Next(4) * Mathf.Pi / 2f);

				if (Players >= 3 || isFirst != isTopFirst)
					AddSpawned(CargoScene, GetCorner(column, Bottom - 1), Random.Next(4) * Mathf.Pi / 2f);
			}
		}

		if (CacheScene != null)
			AddSpawned(CacheScene, GetCenter(left + 5, Random.Next(Top + 1, Bottom - 1)), Random.NextSingle() * Mathf.Tau);
	}

	// Cables that hide who is behind them
	private void FurnishCrew(int left)
	{
		AddVents(left + 4, left + 5);

		foreach (int column in new[] { left + 2, left + 6 })
		{
			AddCurtain(new Rect2(GetCorner(column, Top), new Vector2(1.5f, Wide) * Cell));
			Take(column);
			Take(column + 1);
		}
	}

	// Live cables from one wall to the other
	private void FurnishCables(int left)
	{
		AddVents(left + 4, left + 5);
		AddCable(left + 2);
		AddCable(left + 7);
	}

	// The core in the middle, and guns in the corners
	private void FurnishBridge(int left)
	{
		var room = new Rect2I(left + 1, Top, SectionWidth - 1, Wide);

		if (CoreScene != null)
			AddSpawned(CoreScene, GetCenter(room) + new Vector2(Cell / 2f, 0f), -Mathf.Pi / 2f);

		if (GunScene == null)
			return;

		foreach (int row in new[] { Top, Bottom - 1 })
		{
			AddSpawned(GunScene, GetCenter(room.Position.X + 1, row), 0f);

			if (Players >= 3)
				AddSpawned(GunScene, GetCenter(room.End.X - 1, row), 0f);
		}
	}

	// =========================
	// THINGS IN THE CORRIDOR
	// =========================

	private void Take(int column)
	{
		_taken.Add((column, true));
		_taken.Add((column, false));
	}

	// One in each wall, never opposite of each other, so that there is a way past both
	private void AddVents(int first, int second)
	{
		bool isTopFirst = Random.Next(2) == 0;

		AddVent(isTopFirst ? first : second, true);
		AddVent(isTopFirst ? second : first, false);
	}

	private void AddVent(int column, bool isTop)
	{
		var vent = new WallVent
		{
			Position = GetCorner(column, isTop ? Top : Bottom) + new Vector2(Cell / 2f, 0f),
			Rotation = isTop ? 0f : Mathf.Pi
		};

		_taken.Add((column, isTop));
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

	private void AddCable(int column)
	{
		Vector2 from = GetCorner(column, Top) + new Vector2(Cell / 2f, 0f);
		Vector2 to = from + new Vector2(0f, Wide * Cell);

		var cable = new LiveCable();
		cable.Setup(Run, from, to, Random.NextDouble() * LiveCable.Period);
		Take(column);
		AddChild(cable);
	}

	public override bool IsInCloud(Vector2 point)
	{
		return base.IsInCloud(point) ||
			_vents.Any(vent => vent.Covers(point)) ||
			_curtains.Any(curtain => curtain.Covers(point));
	}

	// =========================
	// BROKEN SHIPS
	// =========================

	private void ScatterWrecks()
	{
		if (WreckTextures.Count == 0)
			return;

		var left = new List<Texture2D>();
		int count = _sections.Length * WrecksPerSection;
		float length = Size.X - WreckRoom * 2f;
		float step = length / count;

		for (int i = 0; i < count; i++)
		{
			// Every ship comes once before one comes again
			if (left.Count == 0)
			{
				left.AddRange(WreckTextures);
				Shuffle(left);
			}

			Texture2D texture = left[^1];
			left.RemoveAt(left.Count - 1);

			var place = new Vector2(
				(i + Random.NextSingle()) * step - length / 2f,
				(Random.NextSingle() - 0.5f) * Wide * Cell * 0.8f
			);

			BreakShip(texture, place);
		}
	}

	// Two halves that have drifted apart, or only one of them
	private void BreakShip(Texture2D texture, Vector2 place)
	{
		Vector2 size = texture.GetSize();
		float scale = Mathf.Lerp(1.1f, 1.7f, Random.NextSingle());
		float rotation = Random.NextSingle() * Mathf.Tau;
		float middle = Mathf.Lerp(0.38f, 0.62f, Random.NextSingle());
		int only = Random.Next(3);

		// The jagged line where it broke, from left to right
		var line = new Vector2[BreakPoints];

		for (int i = 0; i < BreakPoints; i++)
			line[i] = new Vector2(i / (BreakPoints - 1f), middle + (Random.NextSingle() - 0.5f) * 0.16f);

		for (int half = 0; half < 2; half++)
		{
			float side = half == 0 ? -1f : 1f;
			float gap = Mathf.Lerp(25f, 80f, Random.NextSingle());
			float turn = (Random.NextSingle() - 0.5f) * 0.7f;

			if (only == half)
				continue;

			Vector2[] uvs = half == 0
				? line.Reverse().Prepend(new Vector2(1f, 0f)).Prepend(Vector2.Zero).ToArray()
				: line.Append(Vector2.One).Append(new Vector2(0f, 1f)).ToArray();

			Vector2 offset = place + new Vector2(0f, side * gap).Rotated(rotation);
			Vector2[] points = uvs
				.Select(uv => offset + ((uv - Vector2.One / 2f) * size * scale).Rotated(rotation + turn))
				.ToArray();

			_wrecks.Add(new WreckPiece(texture, points, uvs));
		}
	}

	public override void _Ready()
	{
		base._Ready();

		// After the floor, so that they lie on it
		var wrecks = new Node2D { ZIndex = FloorZ };
		wrecks.Draw += () =>
		{
			// White paper would look like something solid
			Color color = VisualStyle.IsPaper ? WreckColor.Darkened(0.35f) : WreckColor;

			foreach (WreckPiece piece in _wrecks)
				wrecks.DrawColoredPolygon(piece.Points, color, piece.Uvs, piece.Texture);
		};
		AddChild(wrecks);
	}
}
