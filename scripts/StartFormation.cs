using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Where the ships of the party start: another formation and another place in
// every fight. Every machine works it out from the same seed, because the
// obstacles have to leave room for it.
public static class StartFormation
{
	// Between two ships that are next to each other
	private const float Spacing = 700f;

	// How far ships stay from the edge of the arena
	private const float EdgeRoom = 250f;

	private const int Attempts = 150;

	// For the first ship, the second and so on, in parts of the spacing
	private static readonly Vector2[][] Shapes =
	{
		// Line
		new Vector2[] { new(0f, 0f), new(1f, 0f), new(2f, 0f), new(3f, 0f) },

		// Wedge
		new Vector2[] { new(0f, 0f), new(0.86f, 0.52f), new(-0.86f, 0.52f), new(0f, 1.04f) },

		// Square
		new Vector2[] { new(0f, 0f), new(1f, 0f), new(0f, 1f), new(1f, 1f) },

		// Stairs
		new Vector2[] { new(0f, 0f), new(0.86f, 0.52f), new(1.72f, 1.04f), new(2.58f, 1.56f) },

		// Zigzag
		new Vector2[] { new(0f, 0f), new(0.86f, 0.52f), new(1.72f, 0f), new(2.58f, 0.52f) }
	};

	// Place is around where they start, and spread how far it can be from
	// there. Taken is what they have to stay away from, and how far.
	public static Vector2[] Create(
		int seed,
		int ships,
		Vector2 place,
		Vector2 spread,
		Vector2 arenaSize,
		IReadOnlyCollection<(Vector2 Position, float Room)> taken)
	{
		var random = new Random(seed);
		Vector2[] best = null;
		float bestRoom = float.MinValue;

		for (int i = 0; i < Attempts; i++)
		{
			var offset = new Vector2(
				(random.NextSingle() * 2f - 1f) * spread.X,
				(random.NextSingle() * 2f - 1f) * spread.Y
			);
			var mirror = new Vector2(
				random.Next(2) == 0 ? 1f : -1f,
				random.Next(2) == 0 ? 1f : -1f
			);

			Vector2[] points = Shapes[random.Next(Shapes.Length)]
				.Take(Mathf.Max(ships, 1))
				.Select(point => point * mirror * Spacing)
				.ToArray();
			Vector2 middle =
				points.Aggregate(Vector2.Zero, (sum, point) => sum + point) / points.Length;

			points = points.Select(point => place + offset + point - middle).ToArray();

			float room = points.Min(point => GetRoom(point, arenaSize, taken));

			if (room <= bestRoom)
				continue;

			best = points;
			bestRoom = room;

			// Everything is far enough away
			if (room >= 0f)
				break;
		}

		return best;
	}

	// How much more room there is than needed, below 0 when it is too close
	private static float GetRoom(
		Vector2 point,
		Vector2 arenaSize,
		IReadOnlyCollection<(Vector2 Position, float Room)> taken)
	{
		Vector2 toEdge = arenaSize / 2f - point.Abs() - Vector2.One * EdgeRoom;

		return taken
			.Select(other => other.Position.DistanceTo(point) - other.Room)
			.Append(Mathf.Min(toEdge.X, toEdge.Y))
			.Min();
	}
}
