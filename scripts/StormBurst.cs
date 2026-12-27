using System.Collections.Generic;
using System.Linq;
using Godot;

// Lightning into everything that is close, up to a number of targets. Needs no
// aiming.
public partial class StormBurst : Node2D, IShot
{
	private const double Duration = 0.28;
	private const double FlickerInterval = 0.05;
	private const float PieceLength = 38f;
	private const float Jaggedness = 13f;

	// Above 1, so that it glows
	private static readonly Color HaloColor = new(0.35f, 0.9f, 2.2f);
	private static readonly Color CoreColor = new(1.6f, 2.3f, 3f);

	[Export]
	public float Damage { get; set; } = 45f;

	[Export]
	public float Range = 520f;

	[Export]
	public int Targets = 6;

	[Export]
	public double ShockSeconds = 3.0;

	// What everything that gets struck is covered in
	[Export]
	public PackedScene TargetEffect;

	public bool DealsDamage { get; set; }
	public DamageKind Kind { get; set; }
	public long OwnerId { get; set; }
	public int ItemId { get; set; }
	public uint CollisionMask { get; set; } = Layers.HitByPlayers;
	public Upgrade Upgrades { get; set; }

	public bool IsSmall { get; set; }

	// Whom it strikes, the same on every machine. Null when it looks for the closest ones.
	public IReadOnlyList<Enemy> Chosen { get; set; }

	private readonly List<Vector2> _ends = new();
	private readonly List<Vector2[]> _paths = new();
	private bool _hasStruck;
	private double _age;
	private double _flickerIn;

	public override void _Ready()
	{
		ZIndex = 1;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!_hasStruck)
		{
			_hasStruck = true;
			Strike();
		}

		_age += delta;
		_flickerIn -= delta;

		if (_flickerIn <= 0.0)
		{
			_flickerIn = FlickerInterval;
			Reshape();
		}

		QueueRedraw();

		if (_age >= Duration)
			QueueFree();
	}

	// The closest one first. Lightning goes around rocks, and doesn't look for them. Call it
	// during a physics tick.
	public static IEnumerable<Node2D> FindTargets(Node2D from, Vector2 place, float range, uint mask)
	{
		return Nearby.Find(from, place, range, mask)
			.Where(body => body is Enemy { IsObstacle: false, IsProtected: false, IsAlive: true })
			.OrderBy(body => body.GlobalPosition.DistanceSquaredTo(place));
	}

	private void Strike()
	{
		Node2D[] struck = Chosen != null
			? Chosen.Where(enemy => IsInstanceValid(enemy) && !enemy.IsQueuedForDeletion()).ToArray<Node2D>()
			: FindTargets(this, GlobalPosition, Range, CollisionMask).Take(Targets).ToArray();

		int spare = struck.Length > 0 && Upgrades.HasFlag(Upgrade.Discharge) ? Targets - struck.Length : 0;

		foreach (Node2D body in struck)
		{
			_ends.Add(ToLocal(body.GlobalPosition));
			ClingingEffect.AddTo(body, TargetEffect);
			ShieldBubble.ShowHit(body, GlobalPosition, Damage);

			if (body is IShockable shockable)
				shockable.Shock(ShockSeconds);

			if (!DealsDamage || body is not Enemy enemy)
				continue;

			// The closest one gets those that find nobody else
			enemy.TakeDamage(
				Damage * (body == struck[0] ? 1f + spare * ArcBolt.SpareBolt : 1f) * DamageRules.VersusTarget(IsSmall, enemy),
				Kind,
				new Attacker(OwnerId, ItemId)
			);

			if (Upgrades.HasFlag(Upgrade.Paralysis))
				enemy.KeepQuiet(ArcBolt.ParalysisTime);
		}
	}

	private void Reshape()
	{
		_paths.Clear();

		foreach (Vector2 end in _ends)
		{
			int pieces = Mathf.Max((int)(end.Length() / PieceLength), 2);
			Vector2 side = end.Normalized().Orthogonal();
			var points = new Vector2[pieces + 1];

			for (int i = 0; i <= pieces; i++)
			{
				float offset = i == 0 || i == pieces
					? 0f
					: (float)GD.RandRange(-Jaggedness, Jaggedness);
				points[i] = end * i / pieces + side * offset;
			}

			_paths.Add(points);
		}
	}

	public override void _Draw()
	{
		float strength = Mathf.Max(1f - (float)(_age / Duration), 0f);

		DrawCircle(Vector2.Zero, 26f, new Color(HaloColor, 0.35f * strength));

		foreach (Vector2[] path in _paths)
		{
			DrawPolyline(path, new Color(HaloColor, 0.4f * strength), 13f);
			DrawPolyline(path, new Color(CoreColor, strength), 3f);
		}
	}
}
