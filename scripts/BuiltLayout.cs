using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// An arena of walls on a grid of squares, with rooms and corridors in between.
// Every machine builds the same one from the seed, and it grows with the party.
// Most walls can't be destroyed. Some blocks next to a corridor can, but behind
// them is always more wall, so they only make that corridor wider.
public abstract partial class BuiltLayout : ArenaLayout
{
	public const float Cell = 160f;

	protected enum Tile : byte
	{
		Wall,
		Floor,

		// A block that can be shot away, see AddBlocks
		Block
	}

	[Export]
	public Texture2D WallTexture;

	// Drawn below the corridors, nothing when empty
	[Export]
	public Texture2D FloorTexture;

	[Export]
	public Color FloorColor = new(1f, 1f, 1f, 0.55f);

	// The line along the walls
	[Export]
	public Color RimColor = new(0.55f, 0.5f, 0.48f);

	// Two squares wide and two long
	[Export]
	public PackedScene BlockScene;

	public int Columns { get; private set; }
	public int Rows { get; private set; }

	public Vector2 Size => new Vector2(Columns, Rows) * Cell;

	// Where the enemies that are there from the start wait, and where the others
	// jump in
	public List<Vector2> Rooms { get; } = new();

	protected Tile[,] Tiles;
	protected Random Random;
	protected Run Run;
	protected int Players;

	// The squares where the party starts
	protected Rect2I StartArea;

	private readonly List<Rect2> _walls = new();
	private readonly List<Rect2> _floors = new();
	private Vector2[] _rims = Array.Empty<Vector2>();

	// Called before the layout enters the tree, instead of Setup
	public void Build(Run run, int seed, int players)
	{
		Run = run;
		Players = Mathf.Clamp(players, 1, 4);
		Random = new Random(seed);

		Vector2I size = PickSize();
		Columns = size.X;
		Rows = size.Y;
		Tiles = new Tile[Columns, Rows];

		Carve();
		KeepReachable();
		Furnish();
		MakeWalls();
	}

	// In squares, for this many players
	protected abstract Vector2I PickSize();

	// Makes the rooms and corridors. Everything else stays wall.
	protected abstract void Carve();

	// What is in the rooms, once it is clear which of them can be reached
	protected abstract void Furnish();

	public override void _Ready()
	{
		// The pictures of the walls repeat
		TextureRepeat = TextureRepeatEnum.Enabled;

		if (FloorTexture != null)
			ShowFloor();
	}

	// =========================
	// THE GRID
	// =========================

	protected bool IsInGrid(int x, int y) => x >= 0 && y >= 0 && x < Columns && y < Rows;

	protected bool IsFloor(int x, int y) => IsInGrid(x, y) && Tiles[x, y] == Tile.Floor;

	protected bool IsWall(int x, int y) => !IsInGrid(x, y) || Tiles[x, y] == Tile.Wall;

	// The outermost squares always stay wall
	protected void Dig(int x, int y, int width, int height)
	{
		for (int column = Mathf.Max(x, 1); column < Mathf.Min(x + width, Columns - 1); column++)
		{
			for (int row = Mathf.Max(y, 1); row < Mathf.Min(y + height, Rows - 1); row++)
				Tiles[column, row] = Tile.Floor;
		}
	}

	protected void Fill(int x, int y, int width, int height)
	{
		for (int column = Mathf.Max(x, 0); column < Mathf.Min(x + width, Columns); column++)
		{
			for (int row = Mathf.Max(y, 0); row < Mathf.Min(y + height, Rows); row++)
				Tiles[column, row] = Tile.Wall;
		}
	}

	// A corridor this many squares wide from one square to another: first along,
	// then up or down. Both squares are its top left corner.
	protected void DigCorridor(Vector2I from, Vector2I to, int width)
	{
		int step = Math.Sign(to.X - from.X);

		for (int x = from.X; x != to.X; x += step)
			Dig(x, from.Y, width, width);

		step = Math.Sign(to.Y - from.Y);

		for (int y = from.Y; y != to.Y; y += step)
			Dig(to.X, y, width, width);

		Dig(to.X, to.Y, width, width);
	}

	// The middle of a square in the arena
	public Vector2 GetCenter(int x, int y) => GetCorner(x, y) + Vector2.One * Cell / 2f;

	// Its top left corner
	public Vector2 GetCorner(int x, int y) => new Vector2(x, y) * Cell - Size / 2f;

	// The middle of a group of squares
	protected Vector2 GetCenter(Rect2I area) =>
		GetCorner(area.Position.X, area.Position.Y) + (Vector2)area.Size * Cell / 2f;

	// Floor that can't be reached from the start is filled again, so that nothing
	// waits where nobody can get to it
	protected virtual void KeepReachable()
	{
		var reached = new bool[Columns, Rows];
		var open = new Queue<Vector2I>();
		Vector2I start = StartArea.Position + StartArea.Size / 2;

		reached[start.X, start.Y] = true;
		open.Enqueue(start);

		while (open.Count > 0)
		{
			Vector2I cell = open.Dequeue();

			foreach (Vector2I next in new[] { Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down })
			{
				Vector2I other = cell + next;

				if (!IsFloor(other.X, other.Y) || reached[other.X, other.Y])
					continue;

				reached[other.X, other.Y] = true;
				open.Enqueue(other);
			}
		}

		for (int x = 0; x < Columns; x++)
		{
			for (int y = 0; y < Rows; y++)
			{
				if (!reached[x, y])
					Tiles[x, y] = Tile.Wall;
			}
		}
	}

	// =========================
	// BLOCKS THAT BREAK
	// =========================

	// Up to this many blocks of two by two squares in the walls of corridors, at
	// least this many squares apart. Only where the wall around them is thick, so
	// that a hole never leads anywhere. Returns how many there are.
	protected int AddBlocks(int count, int apart, Func<Vector2I, bool> isWanted = null)
	{
		if (BlockScene == null)
			return 0;

		var options = new List<(Vector2I Cell, Vector2I Facing)>();

		for (int x = 1; x < Columns - 2; x++)
		{
			for (int y = 1; y < Rows - 2; y++)
			{
				var cell = new Vector2I(x, y);

				if (FindFacing(cell) is Vector2I facing && (isWanted == null || isWanted(cell)))
					options.Add((cell, facing));
			}
		}

		Shuffle(options);

		var placed = new List<Vector2I>();

		foreach (var (cell, facing) in options)
		{
			if (placed.Count >= count)
				break;

			// Two that are next to each other would make a hole after all
			if (placed.Any(other => Mathf.Max(Math.Abs(other.X - cell.X), Math.Abs(other.Y - cell.Y)) < apart) ||
				FindFacing(cell) == null)
			{
				continue;
			}

			placed.Add(cell);
			Fill(cell.X, cell.Y, 2, 2);

			for (int x = 0; x < 2; x++)
			{
				for (int y = 0; y < 2; y++)
					Tiles[cell.X + x, cell.Y + y] = Tile.Block;
			}

			// Drawn pointing up, so up faces the corridor
			AddSpawned(BlockScene, GetCorner(cell.X + 1, cell.Y + 1), ((Vector2)facing).Angle() + Mathf.Pi / 2f);
		}

		return placed.Count;
	}

	// The side where a block with its top left corner there would face a corridor.
	// Null when it isn't only one side, or when anything else around it isn't wall.
	private Vector2I? FindFacing(Vector2I cell)
	{
		for (int x = 0; x < 2; x++)
		{
			for (int y = 0; y < 2; y++)
			{
				if (Tiles[cell.X + x, cell.Y + y] != Tile.Wall)
					return null;
			}
		}

		Vector2I? facing = null;

		foreach (Vector2I side in new[] { Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down })
		{
			Vector2I[] next = GetSide(cell, side);

			if (next.All(other => IsFloor(other.X, other.Y)))
			{
				if (facing != null)
					return null;

				facing = side;
			}
			else if (!next.All(other => IsWall(other.X, other.Y)))
			{
				return null;
			}
		}

		if (facing == null)
			return null;

		// The corners count too, except those on the side of the corridor
		foreach (Vector2I corner in new[] { new Vector2I(-1, -1), new Vector2I(2, -1), new Vector2I(-1, 2), new Vector2I(2, 2) })
		{
			Vector2I other = cell + corner;
			bool isBeside =
				(facing.Value.X != 0 && Math.Sign(corner.X - 0.5f) == facing.Value.X) ||
				(facing.Value.Y != 0 && Math.Sign(corner.Y - 0.5f) == facing.Value.Y);

			if (!isBeside && !IsWall(other.X, other.Y))
				return null;
		}

		return facing;
	}

	// The two squares next to a block of two by two on one side
	private static Vector2I[] GetSide(Vector2I cell, Vector2I side)
	{
		if (side == Vector2I.Left)
			return new[] { cell + new Vector2I(-1, 0), cell + new Vector2I(-1, 1) };

		if (side == Vector2I.Right)
			return new[] { cell + new Vector2I(2, 0), cell + new Vector2I(2, 1) };

		if (side == Vector2I.Up)
			return new[] { cell + new Vector2I(0, -1), cell + new Vector2I(1, -1) };

		return new[] { cell + new Vector2I(0, 2), cell + new Vector2I(1, 2) };
	}

	protected void Shuffle<T>(IList<T> list)
	{
		for (int i = list.Count - 1; i > 0; i--)
		{
			int other = Random.Next(i + 1);
			(list[i], list[other]) = (list[other], list[i]);
		}
	}

	protected T Pick<T>(IReadOnlyList<T> list) => list[Random.Next(list.Count)];

	// =========================
	// WALLS
	// =========================

	// As few rectangles as possible, each one a solid body
	protected virtual void MakeWalls()
	{
		_walls.AddRange(Merge(Tile.Wall));
		_floors.AddRange(Merge(Tile.Floor));
		_floors.AddRange(Merge(Tile.Block));

		foreach (Rect2 wall in _walls)
		{
			var body = new StaticBody2D
			{
				CollisionLayer = Layers.Obstacles,
				CollisionMask = 0,
				Position = wall.GetCenter()
			};

			body.AddChild(new CollisionShape2D
			{
				Name = "CollisionShape2D",
				Shape = new RectangleShape2D { Size = wall.Size }
			});

			AddChild(body);
		}

		_rims = FindRims();
	}

	private List<Rect2> Merge(Tile kind)
	{
		var rects = new List<Rect2>();
		var used = new bool[Columns, Rows];

		for (int y = 0; y < Rows; y++)
		{
			for (int x = 0; x < Columns; x++)
			{
				if (used[x, y] || Tiles[x, y] != kind)
					continue;

				int width = 1;

				while (x + width < Columns && !used[x + width, y] && Tiles[x + width, y] == kind)
					width++;

				int height = 1;

				while (y + height < Rows &&
					Enumerable.Range(x, width).All(column => !used[column, y + height] && Tiles[column, y + height] == kind))
				{
					height++;
				}

				for (int column = x; column < x + width; column++)
				{
					for (int row = y; row < y + height; row++)
						used[column, row] = true;
				}

				rects.Add(new Rect2(GetCorner(x, y), new Vector2(width, height) * Cell));
			}
		}

		return rects;
	}

	// Where a wall meets a corridor, as pairs of points
	private Vector2[] FindRims()
	{
		var lines = new List<Vector2>();

		for (int x = 0; x < Columns; x++)
		{
			for (int y = 0; y < Rows; y++)
			{
				if (Tiles[x, y] != Tile.Wall)
					continue;

				Vector2 corner = GetCorner(x, y);

				if (!IsWall(x - 1, y))
					lines.AddRange(new[] { corner, corner + new Vector2(0f, Cell) });

				if (!IsWall(x + 1, y))
					lines.AddRange(new[] { corner + new Vector2(Cell, 0f), corner + Vector2.One * Cell });

				if (!IsWall(x, y - 1))
					lines.AddRange(new[] { corner, corner + new Vector2(Cell, 0f) });

				if (!IsWall(x, y + 1))
					lines.AddRange(new[] { corner + new Vector2(0f, Cell), corner + Vector2.One * Cell });
			}
		}

		return lines.ToArray();
	}

	// Below everything that shots shine on, see ShotLight
	protected const int FloorZ = -5;

	private Node2D _floor;

	private void ShowFloor()
	{
		_floor = new Node2D { ZIndex = FloorZ };
		_floor.Draw += DrawFloor;
		AddChild(_floor);
	}

	private void DrawFloor()
	{
		foreach (Rect2 floor in _floors)
			_floor.DrawTextureRect(FloorTexture, floor, true, FloorColor);
	}

	public override void _Draw()
	{
		foreach (Rect2 wall in _walls)
		{
			if (WallTexture != null)
				DrawTextureRect(WallTexture, wall, true);
			else
				DrawRect(wall, RimColor.Darkened(0.7f));
		}

		DrawOver();

		if (_rims.Length > 0 && RimColor.A > 0f)
			DrawMultiline(_rims, RimColor, 5f);
	}

	// Anything else that belongs to the walls
	protected virtual void DrawOver()
	{
	}

	// =========================
	// THE PARTY
	// =========================

	// Close together in the start area, the same on every machine
	public Vector2[] GetStartPoints(int ships)
	{
		Vector2 center = GetCenter(StartArea);
		const float apart = 230f;

		Vector2[] shape = Mathf.Clamp(ships, 1, 4) switch
		{
			1 => new[] { Vector2.Zero },
			2 => new[] { new Vector2(0f, -1f), new Vector2(0f, 1f) },
			3 => new[] { new Vector2(-0.8f, -1.2f), new Vector2(-0.8f, 1.2f), new Vector2(0.8f, 0f) },
			_ => new[] { new Vector2(-0.8f, -1f), new Vector2(-0.8f, 1f), new Vector2(0.8f, -1f), new Vector2(0.8f, 1f) }
		};

		return Enumerable.Range(0, Mathf.Max(ships, 1))
			.Select(i => center + shape[i % shape.Length] * apart)
			.ToArray();
	}
}
