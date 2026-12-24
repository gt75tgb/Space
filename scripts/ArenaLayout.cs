using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Scatters obstacles over an arena. Every machine does this with the same
// seed, so they end up in the same places without being sent.
public partial class ArenaLayout : Node2D
{
	// How much room is left between two obstacles, so that ships fit through
	private const float Gap = 210f;

	// Nothing is placed this close to where a ship or enemies start
	private const float ShipRoom = 330f;
	private const float EnemyRoom = 300f;

	private const int MaxAttempts = 60;

	// The counts of the groups are for the normal arena. Bigger ones get more, so
	// that they aren't emptier.
	private const float NormalArea = 4300f * 3100f;

	private readonly record struct Place(PackedScene Scene, Vector2 Position, float Rotation);

	[Export]
	public Godot.Collections.Array<ObstacleGroup> Groups { get; set; } = new();

	// Shown during the fight
	[Export]
	public string Hint { get; set; } = "";

	// Rocks that break and gas that explodes. The host spawns these like
	// enemies, because everyone has to agree on their hull.
	private readonly List<Place> _spawned = new();

	private readonly List<NebulaCloud> _clouds = new();

	// Called before the layout enters the tree. Both sides also leaves room on the other
	// side of the arena, where the waves of an arena can appear instead.
	public void Setup(
		Run run,
		int seed,
		IEnumerable<WaveData> waves,
		Vector2 arenaSize,
		IEnumerable<Vector2> startPoints,
		bool bothSides = false)
	{
		var random = new Random(seed);
		var taken = new List<(Vector2 Position, float Room)>();

		foreach (Vector2 point in startPoints)
			taken.Add((point, ShipRoom));

		foreach (WaveData wave in waves)
		{
			float room = EnemyRoom + wave.Spacing * (wave.Count - 1) / 2f;

			taken.Add((wave.Position, room));

			if (bothSides)
				taken.Add((-wave.Position, room));
		}

		foreach (ObstacleGroup group in Groups)
		{
			int count = Mathf.RoundToInt(group.Count * arenaSize.X * arenaSize.Y / NormalArea);

			for (int i = 0; i < count; i++)
				PlaceOne(run, group, random, taken, arenaSize);
		}
	}

	private void PlaceOne(
		Run run,
		ObstacleGroup group,
		Random random,
		List<(Vector2 Position, float Room)> taken,
		Vector2 arenaSize)
	{
		for (int attempt = 0; attempt < MaxAttempts; attempt++)
		{
			var position = new Vector2(
				(random.NextSingle() - 0.5f) * (arenaSize.X - group.Size * 2f),
				(random.NextSingle() - 0.5f) * (arenaSize.Y - group.Size * 2f)
			);
			float rotation = group.IsStraight
				? random.Next(4) * Mathf.Pi / 2f
				: random.NextSingle() * Mathf.Tau;

			if (taken.Any(other => other.Position.DistanceTo(position) < other.Room + group.Size))
				continue;

			taken.Add((position, group.Size + Gap));
			Add(run, new Place(group.Scene, position, rotation), random.NextSingle());
			return;
		}
	}

	private void Add(Run run, Place place, float phase)
	{
		Node2D obstacle = place.Scene.Instantiate<Node2D>();

		if (obstacle is Enemy)
		{
			obstacle.Free();
			_spawned.Add(place);
			return;
		}

		obstacle.Position = place.Position;
		obstacle.Rotation = place.Rotation;

		if (obstacle is DriftingRock rock)
			rock.Setup(run, phase);

		if (obstacle is NebulaCloud cloud)
			_clouds.Add(cloud);

		AddChild(obstacle);
	}

	// For the host to spawn once the fight runs
	protected void AddSpawned(PackedScene scene, Vector2 position, float rotation)
	{
		_spawned.Add(new Place(scene, position, rotation));
	}

	// Whether that was put there by this layout
	public bool Spawns(string scenePath) => _spawned.Any(place => place.Scene.ResourcePath == scenePath);

	// Host only, once the fight runs
	public virtual void SpawnObstacles(Run run)
	{
		foreach (Place place in _spawned)
			run.SpawnEnemy(place.Scene, place.Position, place.Rotation);
	}

	public virtual bool IsInCloud(Vector2 point)
	{
		return _clouds.Any(cloud => cloud.Position.DistanceTo(point) < cloud.Radius);
	}
}
