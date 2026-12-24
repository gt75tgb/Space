using System.Collections.Generic;
using System.Linq;
using Godot;

// Where the stops of a map are drawn. They are on a grid, and everything is moved a bit at
// random so that it doesn't look like one. Only comes from the seed of the map, so
// everybody sees the same.
public class MapLayout
{
	private static readonly Vector2 FirstNode = new(64f, 116f);
	private static readonly Vector2 Spacing = new(FightInput.IsTouch ? 105f : 93f, 86f);

	// How wide all of it is
	private static readonly float Width = FirstNode.X * 2f + Spacing.X * (RunMap.Rows - 1);

	// How far a stop can be from its place on the grid
	private static readonly Vector2 Noise = new(12f, 25f);

	// The room that a stop and its name need
	private static readonly Vector2 Room = new(Spacing.X - 1f, 66f);

	// How often it looks for stops that are too close, and how much closer to the grid
	// those go every time
	private const int Tries = 24;
	private const float PullBack = 0.6f;

	// Ways are bent by up to this much
	private const float Bend = 13f;
	private const int WayPoints = 14;

	// Dim things behind the map
	private const int RockCount = 16;
	private const int CloudCount = 7;

	public readonly record struct Rock(Vector2 Place, float Size, float Turn, int Corners);

	private readonly Dictionary<int, Vector2> _places = new();
	private readonly Dictionary<int, Vector2> _offsets = new();
	private readonly RunMap _map;

	public List<Rock> Rocks { get; } = new();
	public List<(Vector2 Place, float Size)> Clouds { get; } = new();

	public MapLayout(RunMap map)
	{
		_map = map;

		var random = new RandomNumberGenerator { Seed = (ulong)(uint)map.Seed };

		foreach (int index in map.Nodes.Keys)
		{
			_offsets[index] = new Vector2(random.RandfRange(-1f, 1f), random.RandfRange(-1f, 1f)) * Noise;
			_places[index] = GetPlace(index, _offsets[index]);
		}

		for (int i = 0; i < Tries && PullApart(); i++)
		{
		}

		for (int i = 0; i < RockCount; i++)
		{
			Rocks.Add(new Rock(
				new Vector2(random.RandfRange(20f, Width - 20f), random.RandfRange(70f, 515f)),
				random.RandfRange(5f, 19f),
				random.RandfRange(0f, Mathf.Tau),
				random.RandiRange(5, 8)
			));
		}

		for (int i = 0; i < CloudCount; i++)
			Clouds.Add((new Vector2(random.RandfRange(0f, Width), random.RandfRange(80f, 500f)), random.RandfRange(70f, 190f)));
	}

	public Vector2 GetPlace(int index) => _places[index];

	private static Vector2 GetPlace(int index, Vector2 offset)
	{
		return FirstNode +
			new Vector2(index / RunMap.Columns, index % RunMap.Columns) * Spacing +
			offset;
	}

	// False when nothing had to move. On the grid itself everything has enough room, so
	// this always comes to an end.
	private bool PullApart()
	{
		var tooClose = new HashSet<int>();
		int[] all = _places.Keys.ToArray();

		for (int i = 0; i < all.Length; i++)
		{
			for (int j = i + 1; j < all.Length; j++)
			{
				Vector2 between = (_places[all[i]] - _places[all[j]]).Abs();

				if (between.X >= Room.X || between.Y >= Room.Y)
					continue;

				tooClose.Add(all[i]);
				tooClose.Add(all[j]);
			}
		}

		FindCrossings(tooClose);

		foreach (int index in tooClose)
		{
			_offsets[index] *= PullBack;
			_places[index] = GetPlace(index, _offsets[index]);
		}

		return tooClose.Count > 0;
	}

	private void FindCrossings(HashSet<int> found)
	{
		foreach (var row in _map.Nodes.GroupBy(pair => pair.Value.Row))
		{
			var ways = row
				.SelectMany(pair => pair.Value.Next, (pair, next) => (From: pair.Key, To: next))
				.ToArray();

			for (int i = 0; i < ways.Length; i++)
			{
				for (int j = i + 1; j < ways.Length; j++)
				{
					var (a, b) = (ways[i], ways[j]);

					if (a.From == b.From || a.To == b.To ||
						Geometry2D.SegmentIntersectsSegment(
							_places[a.From],
							_places[a.To],
							_places[b.From],
							_places[b.To]
						).VariantType == Variant.Type.Nil)
					{
						continue;
					}

					foreach (int index in new[] { a.From, a.To, b.From, b.To })
						found.Add(index);
				}
			}
		}
	}

	// A slightly bent line. The same two stops always get the same one.
	public Vector2[] GetWay(int from, int to)
	{
		Vector2 a = _places[from];
		Vector2 b = _places[to];
		float bend = Mathf.Sin(from * 12.9898f + to * 78.233f + _map.Seed % 1000) * Bend;
		Vector2 middle = (a + b) / 2f + (b - a).Normalized().Orthogonal() * bend * 2f;
		var points = new Vector2[WayPoints + 1];

		for (int i = 0; i <= WayPoints; i++)
		{
			float part = i / (float)WayPoints;
			points[i] = a.Lerp(middle, part).Lerp(middle.Lerp(b, part), part);
		}

		return points;
	}
}
