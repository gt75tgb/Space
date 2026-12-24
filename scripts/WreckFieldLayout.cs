using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// A field so full of debris that only a few winding paths lead through it, from
// where the party arrives on the left to the far side. Lifepods wait in pockets
// beside the paths. More players get a bigger field, more paths and more pods.
//
// Unlike the Hulk, the paths go in any direction and their edges are ragged. They
// are lines with a width, and the walls are cut out of a field of numbers on a
// finer grid (Step), with noise on it, along the line where it is 0. The noise
// never makes a path narrower than MinWidth. The grid of BuiltLayout is only used
// for the start area.
public partial class WreckFieldLayout : BuiltLayout
{
	[Export]
	public PackedScene PodScene;

	// Pieces of wrecks that are drawn along the edges, so that they look ragged
	[Export]
	public Godot.Collections.Array<Texture2D> Chunks { get; set; } = new();

	private static readonly Vector2I[] Sizes = { new(32, 32), new(36, 42), new(40, 43), new(44, 52) };
	private static readonly int[] PathCounts = { 2, 3, 3, 4 };
	private static readonly int[] PodCounts = { 3, 4, 5, 6 };

	// Two ships side by side, or one that turns around
	private const float MinWidth = 480f;

	// How far the noise moves an edge in or out
	private const float Ragged = 45f;

	// Debris that always stays between two paths
	private const float Apart = 200f;

	// The distance between the numbers of the field
	private const float Step = 40f;

	// Breakable blocks are this big, and need this much wall around them
	private const float BlockHalf = Cell;
	private const float BlockWall = Cell;

	// Half the width of a path, before the noise. Most of it is wide, and a bend now
	// and then is narrow.
	private const float Narrowest = MinWidth / 2f + Ragged;
	private const float Wide = 540f;
	private const float NarrowChance = 0.2f;
	private float Widening => Players <= 2 ? 80f : 110f;
	private float Widest => Wide + Widening;

	// A stretch of open space: a line with a radius at each end. Owner is the path it
	// belongs to. Those that are shared lead out of the start area, where the paths
	// have to be together.
	private readonly record struct Stretch(Vector2 From, Vector2 To, float FromRadius, float ToRadius, int Owner, bool IsShared = false)
	{
		public float Radius => Mathf.Max(FromRadius, ToRadius);

		// Positive inside, in pixels
		public float Inside(Vector2 point)
		{
			Vector2 along = To - From;
			float length = along.LengthSquared();
			float t = length > 0f ? Mathf.Clamp((point - From).Dot(along) / length, 0f, 1f) : 0f;
			return Mathf.Lerp(FromRadius, ToRadius, t) - point.DistanceTo(From + along * t);
		}

		// Between the two lines, not the edges
		public float DistanceTo(Stretch other)
		{
			if (Geometry2D.SegmentIntersectsSegment(From, To, other.From, other.To).VariantType != Variant.Type.Nil)
				return 0f;

			Vector2[] closest = Geometry2D.GetClosestPointsBetweenSegments(From, To, other.From, other.To);
			return closest[0].DistanceTo(closest[1]);
		}
	}

	private readonly List<Stretch> _stretches = new();

	// Places where pods can wait, the ends of side ways. All positions are in pixels
	// from the top left corner of the field, until FromGrid moves them.
	private readonly List<Vector2> _pockets = new();

	// Positive where it is open
	private float[,] _field;
	private int _samplesX;
	private int _samplesY;

	private readonly record struct Chunk(Texture2D Texture, Vector2 Position, float Rotation, float Scale);

	private readonly List<Chunk> _chunks = new();
	private ArrayMesh _wallMesh;

	protected override Vector2I PickSize() => Sizes[Players - 1];

	private float Width => Columns * Cell;
	private float Height => Rows * Cell;
	private Vector2 StartCenter => ((Vector2)StartArea.Position + (Vector2)StartArea.Size / 2f) * Cell;

	// Side ways, ways across and blocks only come this far from the left edge
	private float FarFromStart => StartArea.End.X * Cell + 4f * Cell;

	// How far the middle of a path stays from the top, the bottom and the right
	private float Margin => Cell + Widest + Ragged + 20f;

	private Vector2 FromGrid(Vector2 point) => point - Size / 2f;

	// =========================
	// THE PATHS
	// =========================

	protected override void Carve()
	{
		int middle = Rows / 2;

		StartArea = new Rect2I(1, middle - 3, 6, 7);
		_stretches.Add(new Stretch(StartCenter + new Vector2(0f, -Cell), StartCenter + new Vector2(0f, Cell), 440f, 440f, -1, true));

		int count = PathCounts[Players - 1];
		var paths = new List<List<Vector2>>();

		// Every path has a lane that it stays close to, so that they spread out
		for (int i = 0; i < count; i++)
		{
			float lane = Margin + (Height - 2f * Margin) * (i + 0.5f) / count;
			paths.Add(CarvePath(i, lane));
		}

		// A way from one path to the next, here and there
		for (int i = 0; i + 1 < count; i++)
		{
			if (Random.Next(3) == 0)
				continue;

			Vector2[] options = paths[i].Where(point => point.X > FarFromStart).ToArray();

			for (int attempt = 0; attempt < 4 && options.Length > 0; attempt++)
			{
				Vector2 from = Pick(options);
				Vector2 to = _stretches
					.Where(stretch => stretch.Owner == i + 1 && !stretch.IsShared)
					.Select(stretch => Geometry2D.GetClosestPointToSegment(from, stretch.From, stretch.To))
					.MinBy(point => point.DistanceTo(from));
				var link = new Stretch(from, to, Narrowest, Narrowest, i);

				if (from.DistanceTo(to) < 2400f && IsFree(link, i + 1))
				{
					_stretches.Add(link);
					break;
				}
			}
		}

		for (int i = 0; i < count; i++)
		{
			for (int k = 1; k + 1 < paths[i].Count; k++)
			{
				if (paths[i][k].X < FarFromStart)
					continue;

				if (Random.Next(3) == 0)
					CarveSideWay(paths[i], k, i);
				else
					Rooms.Add(FromGrid(paths[i][k]));
			}
		}

		MakeField();
	}

	// From the start area to the right side. Returns its bends.
	private List<Vector2> CarvePath(int path, float lane)
	{
		Vector2 exit = StartCenter + new Vector2(300f, 0f);
		var at = new Vector2(exit.X + Mathf.Max(480f, Math.Abs(lane - exit.Y) * 0.8f), lane);
		float radius = PickRadius(Narrowest);
		float heading = (Random.NextSingle() - 0.5f) * 0.6f;
		float end = Width - Margin;
		var bends = new List<Vector2> { at };

		_stretches.Add(new Stretch(exit, at, Narrowest, radius, path, true));

		while (at.X < end - 1f)
		{
			Stretch? chosen = null;

			// Any direction that keeps going right, back toward its lane, but never
			// close to another path
			for (int attempt = 0; attempt < 16 && chosen == null; attempt++)
			{
				float turn = (Random.NextSingle() - 0.5f) * (1.2f + attempt * 0.1f);
				float pull = Mathf.Clamp((lane - at.Y) / 800f, -0.7f, 0.7f);
				float wanted = Mathf.Clamp(heading + turn + pull, -1.1f, 1.1f);
				float nextRadius = PickRadius(radius);

				// Far from the wide bends on both sides, or those would cover it
				float length = Mathf.Min(radius, nextRadius) < Wide ? 760f : 340f;
				Vector2 next = at + Vector2.FromAngle(wanted) * (length + Random.NextSingle() * 280f);
				var stretch = new Stretch(at, Limit(next, end), radius, nextRadius, path);

				if (IsFree(stretch))
					chosen = stretch;
			}

			// Hemmed in: a short step in whichever direction is free, the closer to
			// its lane the better. Only narrow when it doesn't fit otherwise.
			foreach (float width in new[] { Wide, (Wide + Narrowest) / 2f, Narrowest })
			{
				if (chosen != null)
					break;

				for (int k = 0; k < 9; k++)
				{
					Vector2 next = Limit(at + Vector2.FromAngle(-1.1f + k * 2.2f / 8f) * 220f, end);
					var stretch = new Stretch(at, next, radius, width, path);

					if (IsFree(stretch) && (chosen == null || Math.Abs(next.Y - lane) < Math.Abs(chosen.Value.To.Y - lane)))
						chosen = stretch;
				}
			}

			// Nowhere: it ends where it meets the closest other path
			if (chosen == null)
			{
				Vector2 meets = _stretches
					.Where(other => other.Owner != path && other.Owner >= 0 && !other.IsShared)
					.Select(other => Geometry2D.GetClosestPointToSegment(at, other.From, other.To))
					.DefaultIfEmpty(new Vector2(end, at.Y))
					.MinBy(point => point.DistanceTo(at));

				_stretches.Add(new Stretch(at, meets, radius, Narrowest, path));
				break;
			}

			Stretch taken = chosen.Value;
			_stretches.Add(taken);
			heading = (taken.To - taken.From).Angle();
			radius = taken.ToRadius;
			at = taken.To;
			bends.Add(at);
		}

		return bends;
	}

	private Vector2 Limit(Vector2 point, float end) =>
		new(Mathf.Min(point.X, end), Mathf.Clamp(point.Y, Margin, Height - Margin));

	// Never two narrow ones in a row, so that those places stay short
	private float PickRadius(float before)
	{
		if (before >= Wide && Random.NextSingle() < NarrowChance)
			return Narrowest;

		return Wide + Random.NextSingle() * Widening;
	}

	// A short way to the side of a bend, which ends in a pocket where a pod can wait
	private void CarveSideWay(List<Vector2> path, int bend, int owner)
	{
		Vector2 from = path[bend];
		Vector2 along = (path[bend + 1] - path[bend - 1]).Normalized();
		float side = Random.Next(2) == 0 ? -1f : 1f;
		Vector2 direction = along.Orthogonal().Rotated((Random.NextSingle() - 0.5f) * 0.9f) * side;
		Vector2 end = from + direction * (Widest + 100f + Random.NextSingle() * 200f);
		float pocketRadius = Narrowest + Random.NextSingle() * 60f;
		float edge = Cell + pocketRadius + Ragged;

		if (end.X < edge || end.X > Width - edge || end.Y < edge || end.Y > Height - edge)
			return;

		var way = new Stretch(from, end, Narrowest, Narrowest, owner);
		var pocket = new Stretch(end, end, pocketRadius, pocketRadius, owner);

		if (!IsFree(way) || !IsFree(pocket))
			return;

		_stretches.Add(way);
		_stretches.Add(pocket);
		_pockets.Add(end);
	}

	// No other path this close, except the one it may lead to
	private bool IsFree(Stretch stretch, int alsoOwn = -2)
	{
		return _stretches.All(other =>
			other.IsShared || other.Owner == stretch.Owner || other.Owner == alsoOwn ||
			stretch.DistanceTo(other) >= stretch.Radius + other.Radius + 2f * Ragged + Apart);
	}

	// =========================
	// THE FIELD
	// =========================

	private void MakeField()
	{
		_samplesX = Mathf.RoundToInt(Width / Step) + 1;
		_samplesY = Mathf.RoundToInt(Height / Step) + 1;
		_field = new float[_samplesX, _samplesY];

		var noise = new FastNoiseLite
		{
			Seed = Random.Next(),
			NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex,
			Frequency = 1f / 280f,
			FractalType = FastNoiseLite.FractalTypeEnum.Fbm,
			FractalOctaves = 3
		};

		for (int x = 0; x < _samplesX; x++)
		{
			for (int y = 0; y < _samplesY; y++)
			{
				var point = new Vector2(x, y) * Step;

				// The outermost squares always stay wall
				if (point.X <= Cell || point.Y <= Cell || point.X >= Width - Cell || point.Y >= Height - Cell)
				{
					_field[x, y] = -Ragged;
					continue;
				}

				float inside = float.MinValue;

				foreach (Stretch stretch in _stretches)
					inside = Mathf.Max(inside, stretch.Inside(point));

				_field[x, y] = inside + Ragged * Mathf.Clamp(noise.GetNoise2D(point.X, point.Y), -1f, 1f);
			}
		}
	}

	private bool IsOpen(int x, int y) => x >= 0 && y >= 0 && x < _samplesX && y < _samplesY && _field[x, y] > 0f;

	// Between the numbers, in a straight line
	private float FieldAt(Vector2 point)
	{
		Vector2 at = (point / Step).Clamp(Vector2.Zero, new Vector2(_samplesX - 1.001f, _samplesY - 1.001f));
		int x = (int)at.X;
		int y = (int)at.Y;
		Vector2 part = at - new Vector2(x, y);
		float top = Mathf.Lerp(_field[x, y], _field[x + 1, y], part.X);
		float bottom = Mathf.Lerp(_field[x, y + 1], _field[x + 1, y + 1], part.X);
		return Mathf.Lerp(top, bottom, part.Y);
	}

	// Open space that can't be reached from the start is filled. The squares of
	// the grid are floor where all of them is open.
	protected override void KeepReachable()
	{
		var reached = new bool[_samplesX, _samplesY];
		var open = new Queue<Vector2I>();
		var start = (Vector2I)(StartCenter / Step).Round();

		reached[start.X, start.Y] = true;
		open.Enqueue(start);

		while (open.Count > 0)
		{
			Vector2I sample = open.Dequeue();

			foreach (Vector2I next in new[] { Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down })
			{
				Vector2I other = sample + next;

				if (!IsOpen(other.X, other.Y) || reached[other.X, other.Y])
					continue;

				reached[other.X, other.Y] = true;
				open.Enqueue(other);
			}
		}

		for (int x = 0; x < _samplesX; x++)
		{
			for (int y = 0; y < _samplesY; y++)
			{
				if (!reached[x, y])
					_field[x, y] = Mathf.Min(_field[x, y], -Ragged);
			}
		}

		int per = Mathf.RoundToInt(Cell / Step);

		for (int x = 0; x < Columns; x++)
		{
			for (int y = 0; y < Rows; y++)
			{
				bool isOpen = true;

				for (int i = 0; i <= per && isOpen; i++)
				{
					for (int j = 0; j <= per && isOpen; j++)
						isOpen = reached[x * per + i, y * per + j];
				}

				Tiles[x, y] = isOpen ? Tile.Floor : Tile.Wall;
			}
		}
	}

	// =========================
	// WHAT IS IN IT
	// =========================

	protected override void Furnish()
	{
		Vector2 start = GetCenter(StartArea);
		var places = _pockets
			.Where(pocket => FieldAt(pocket) > 0f)
			.Select(FromGrid)
			.ToList();

		// Not enough pockets: also on the paths far from the start
		if (places.Count < PodCounts[Players - 1])
		{
			places.AddRange(Rooms.Where(room => room.DistanceTo(start) > 1500f));
		}

		var pods = new List<Vector2>();

		// Each one as far from the start and the others as possible, but not all
		// in the last corner
		while (pods.Count < PodCounts[Players - 1] && places.Count > 0)
		{
			Vector2 pod = places
				.Where(place => place.DistanceTo(start) > 1200f || places.All(other => other.DistanceTo(start) <= 1200f))
				.DefaultIfEmpty(places[0])
				.MaxBy(place => pods.Select(other => other.DistanceTo(place)).Append(place.DistanceTo(start) * 0.6f).Min() +
					Random.NextSingle() * 200f);

			pods.Add(pod);
			places.Remove(pod);
		}

		foreach (Vector2 pod in pods)
		{
			if (PodScene != null)
				AddSpawned(PodScene, pod, Random.NextSingle() * Mathf.Tau);
		}

		// The pockets that are left are good places to wait in
		Rooms.AddRange(places.Where(place => !Rooms.Contains(place)));

		PlaceBlocks(5 + Players * 2);
	}

	// Blocks that can be shot away, in the edges of the paths. Only where the wall
	// behind and beside them is thick, so that a hole never leads anywhere.
	private void PlaceBlocks(int count)
	{
		if (BlockScene == null)
			return;

		var options = new List<(Vector2 Point, Vector2 Out)>();

		foreach (Stretch stretch in _stretches.Where(stretch => !stretch.IsShared && stretch.From != stretch.To))
		{
			Vector2 along = stretch.To - stretch.From;
			int steps = Mathf.Max(1, (int)(along.Length() / 200f));

			for (int k = 0; k <= steps; k++)
			{
				Vector2 point = stretch.From + along * k / steps;

				if (point.X < FarFromStart)
					continue;

				options.Add((point, along.Normalized().Orthogonal()));
				options.Add((point, -along.Normalized().Orthogonal()));
			}
		}

		Shuffle(options);

		var placed = new List<(Vector2 Center, Vector2 Out)>();

		foreach (var (point, outward) in options)
		{
			if (placed.Count >= count)
				break;

			// Out to where the debris starts
			Vector2? face = null;

			for (float distance = 0f; distance < Widest + 3f * Ragged; distance += 20f)
			{
				if (FieldAt(point + outward * distance) <= 0f)
				{
					face = point + outward * distance;
					break;
				}
			}

			if (face == null)
				continue;

			Vector2 center = face.Value + outward * BlockHalf;

			if (placed.Any(other => other.Center.DistanceTo(center) < 4f * Cell) || !IsSolidBehind(face.Value, outward))
				continue;

			placed.Add((center, outward));

			// Drawn pointing up, so up faces the path
			AddSpawned(BlockScene, FromGrid(center), (-outward).Angle() + Mathf.Pi / 2f);
		}

		// Open where the blocks are, so that the wall ends right at their edges
		foreach (var (center, outward) in placed)
		{
			Vector2 across = outward.Orthogonal();
			float reach = BlockHalf * 1.5f + Step * 2f;
			var first = (Vector2I)((center - Vector2.One * reach) / Step).Floor();
			var last = (Vector2I)((center + Vector2.One * reach) / Step).Ceil();

			for (int x = Mathf.Max(first.X, 0); x <= Mathf.Min(last.X, _samplesX - 1); x++)
			{
				for (int y = Mathf.Max(first.Y, 0); y <= Mathf.Min(last.Y, _samplesY - 1); y++)
				{
					Vector2 local = new Vector2(x, y) * Step - center;
					Vector2 inBlock = new Vector2(local.Dot(across), local.Dot(outward)).Abs() - Vector2.One * BlockHalf;
					float outside = inBlock.Max(Vector2.Zero).Length() + Mathf.Min(Mathf.Max(inBlock.X, inBlock.Y), 0f);

					_field[x, y] = Mathf.Max(_field[x, y], -outside);
				}
			}
		}
	}

	// Behind the front half of a block and beside it is only debris
	private bool IsSolidBehind(Vector2 face, Vector2 outward)
	{
		Vector2 across = outward.Orthogonal();

		for (float deep = BlockHalf; deep <= 2f * BlockHalf + BlockWall; deep += Step)
		{
			for (float side = -BlockHalf - BlockWall; side <= BlockHalf + BlockWall; side += Step)
			{
				if (FieldAt(face + outward * deep + across * side) > 0f)
					return false;
			}
		}

		return true;
	}

	// =========================
	// WALLS
	// =========================

	// The pieces of wall that the line through the field cuts are each a body of
	// their own, those that are all wall are merged into rectangles
	protected override void MakeWalls()
	{
		int cellsX = _samplesX - 1;
		int cellsY = _samplesY - 1;
		var isFull = new bool[cellsX, cellsY];
		var triangles = new List<Vector2>();
		var edges = new List<(Vector2 Middle, Vector2 Inward)>();
		Vector2[] corners = { Vector2.Zero, new(1f, 0f), Vector2.One, new(0f, 1f) };

		for (int x = 0; x < cellsX; x++)
		{
			for (int y = 0; y < cellsY; y++)
			{
				var points = new Vector2[4];
				var values = new float[4];
				int solid = 0;

				for (int k = 0; k < 4; k++)
				{
					points[k] = (new Vector2(x, y) + corners[k]) * Step;
					values[k] = _field[x + (int)corners[k].X, y + (int)corners[k].Y];

					if (values[k] <= 0f)
						solid++;
				}

				if (solid == 4)
				{
					isFull[x, y] = true;
					continue;
				}

				if (solid == 0)
					continue;

				// Around the square: the corners that are wall, and where the line
				// crosses a side. The result is always convex.
				var piece = new List<Vector2>();
				var isCut = new List<bool>();

				for (int k = 0; k < 4; k++)
				{
					int next = (k + 1) % 4;
					bool isSolid = values[k] <= 0f;

					if (isSolid)
					{
						piece.Add(points[k]);
						isCut.Add(false);
					}

					if (isSolid != values[next] <= 0f)
					{
						piece.Add(points[k].Lerp(points[next], values[k] / (values[k] - values[next])));
						isCut.Add(true);
					}
				}

				Vector2 middle = piece.Aggregate(Vector2.Zero, (sum, point) => sum + point) / piece.Count;

				for (int k = 0; k < piece.Count; k++)
				{
					int next = (k + 1) % piece.Count;

					if (isCut[k] && isCut[next])
					{
						Vector2 normal = (piece[next] - piece[k]).Orthogonal().Normalized();
						Vector2 halfway = (piece[k] + piece[next]) / 2f;
						edges.Add((halfway, normal.Dot(middle - halfway) < 0f ? -normal : normal));
					}
				}

				for (int k = 1; k + 1 < piece.Count; k++)
					triangles.AddRange(new[] { piece[0], piece[k], piece[k + 1] });

				AddPiece(piece);
			}
		}

		foreach (Rect2 wall in MergeFull(isFull))
		{
			triangles.AddRange(new[] { wall.Position, wall.Position + new Vector2(wall.Size.X, 0f), wall.End });
			triangles.AddRange(new[] { wall.Position, wall.End, wall.Position + new Vector2(0f, wall.Size.Y) });

			var body = new StaticBody2D
			{
				CollisionLayer = Layers.Obstacles,
				CollisionMask = 0,
				Position = FromGrid(wall.GetCenter())
			};

			body.AddChild(new CollisionShape2D
			{
				Name = "CollisionShape2D",
				Shape = new RectangleShape2D { Size = wall.Size }
			});

			AddChild(body);
		}

		MakeMesh(triangles);
		PlaceChunks(edges, isFull);
	}

	// A body whose shape is in its middle, as PathFinder expects
	private void AddPiece(List<Vector2> piece)
	{
		Rect2 bounds = new Rect2(piece[0], Vector2.Zero);

		foreach (Vector2 point in piece)
			bounds = bounds.Expand(point);

		// Slivers where the line only touches a corner
		if (bounds.Size.X < 1f || bounds.Size.Y < 1f)
			return;

		Vector2 center = bounds.GetCenter();
		var shape = new ConvexPolygonShape2D();
		shape.SetPointCloud(piece.Select(point => point - center).ToArray());

		var body = new StaticBody2D
		{
			CollisionLayer = Layers.Obstacles,
			CollisionMask = 0,
			Position = FromGrid(center)
		};

		body.AddChild(new CollisionShape2D { Name = "CollisionShape2D", Shape = shape });
		AddChild(body);
	}

	private List<Rect2> MergeFull(bool[,] isFull)
	{
		int cellsX = isFull.GetLength(0);
		int cellsY = isFull.GetLength(1);
		var used = new bool[cellsX, cellsY];
		var rects = new List<Rect2>();

		for (int y = 0; y < cellsY; y++)
		{
			for (int x = 0; x < cellsX; x++)
			{
				if (used[x, y] || !isFull[x, y])
					continue;

				int width = 1;

				while (x + width < cellsX && !used[x + width, y] && isFull[x + width, y])
					width++;

				int height = 1;

				while (y + height < cellsY &&
					Enumerable.Range(x, width).All(column => !used[column, y + height] && isFull[column, y + height]))
				{
					height++;
				}

				for (int column = x; column < x + width; column++)
				{
					for (int row = y; row < y + height; row++)
						used[column, row] = true;
				}

				rects.Add(new Rect2(new Vector2(x, y) * Step, new Vector2(width, height) * Step));
			}
		}

		return rects;
	}

	// All of the wall in one mesh. The picture repeats over the whole field, so it
	// has no seams between the pieces.
	private void MakeMesh(List<Vector2> triangles)
	{
		if (triangles.Count == 0)
			return;

		Vector2 tile = WallTexture?.GetSize() ?? Vector2.One * Cell;
		var arrays = new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = triangles.Select(FromGrid).ToArray();
		arrays[(int)Mesh.ArrayType.TexUV] = triangles.Select(point => point / tile).ToArray();

		_wallMesh = new ArrayMesh();
		_wallMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
	}

	// =========================
	// LOOKS
	// =========================

	private void PlaceChunks(List<(Vector2 Middle, Vector2 Inward)> edges, bool[,] isFull)
	{
		if (Chunks.Count == 0)
			return;

		const float bucket = 128f;
		var near = new Dictionary<Vector2I, List<Vector2>>();

		bool IsCrowded(Vector2 point, float apart)
		{
			var cell = (Vector2I)(point / bucket).Floor();

			for (int x = -1; x <= 1; x++)
			{
				for (int y = -1; y <= 1; y++)
				{
					if (near.TryGetValue(cell + new Vector2I(x, y), out List<Vector2> others) &&
						others.Any(other => other.DistanceTo(point) < apart))
					{
						return true;
					}
				}
			}

			return false;
		}

		void Add(Vector2 point, float scale)
		{
			var cell = (Vector2I)(point / bucket).Floor();

			if (!near.TryGetValue(cell, out List<Vector2> list))
				near[cell] = list = new List<Vector2>();

			list.Add(point);
			_chunks.Add(new Chunk(Pick(Chunks.ToArray()), FromGrid(point), Random.NextSingle() * Mathf.Tau, scale));
		}

		// Along the edges always, a bit into the wall
		foreach (var (middle, inward) in edges)
		{
			Vector2 point = middle + inward * (60f + Random.NextSingle() * 25f);

			if (!IsCrowded(point, 95f))
				Add(point, 0.85f + Random.NextSingle() * 0.25f);
		}

		// Inside now and then
		for (int x = 0; x < isFull.GetLength(0); x++)
		{
			for (int y = 0; y < isFull.GetLength(1); y++)
			{
				if (!isFull[x, y] || Random.Next(48) != 0)
					continue;

				Vector2 point = (new Vector2(x, y) + Vector2.One * 0.5f) * Step;

				if (!IsCrowded(point, 130f))
					Add(point, 0.8f + Random.NextSingle() * 0.4f);
			}
		}
	}

	public override void _Draw()
	{
		if (_wallMesh != null)
		{
			if (WallTexture != null)
				DrawMesh(_wallMesh, WallTexture);
			else
				DrawMesh(_wallMesh, null, null, RimColor.Darkened(0.7f));
		}

		foreach (Chunk chunk in _chunks)
		{
			DrawSetTransform(chunk.Position, chunk.Rotation, Vector2.One * chunk.Scale);
			DrawTexture(chunk.Texture, -chunk.Texture.GetSize() / 2f);
		}

		DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
	}
}
