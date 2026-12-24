using System.Collections.Generic;
using System.Linq;
using Godot;

// Lightning. Strikes the first target in front of it right away, and jumps
// from there to others that are close.
public partial class ArcBolt : Node2D, IShot
{
	private const double Duration = 0.25;

	// The sparks glow a bit longer than the lightning
	private const double SparkDuration = 0.5;

	// Seconds between changes of shape
	private const double FlickerInterval = 0.05;

	// How long a straight piece is, and how far its ends stray from the path
	private const float PieceLength = 40f;
	private const float Jaggedness = 12f;

	[Export]
	public float Damage { get; set; } = 12f;

	[Export]
	public float Range = 500f;

	[Export]
	public int Jumps = 2;

	[Export]
	public float JumpRange = 350f;

	// How much of the damage is left after each jump
	[Export]
	public float JumpDamage = 0.7f;

	// How long the shields of what it strikes can't recharge
	[Export]
	public double ShockSeconds = 5.0;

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

	// How much of a bolt is left that goes into the same target again, and how long
	// small enemies can't fire
	public const float SpareBolt = 0.5f;
	public const double ParalysisTime = 1.0;

	// From the barrel to every target, in global coordinates
	private readonly List<Vector2> _path = new();

	private Line2D _halo;
	private Line2D _core;
	private bool _hasStruck;
	private double _age;
	private double _nextFlicker;

	public override void _Ready()
	{
		_halo = GetNode<Line2D>("Halo");
		_core = GetNode<Line2D>("Core");
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!_hasStruck)
		{
			_hasStruck = true;
			Strike();
			ShowSparks();
		}

		_age += delta;

		float strength = Mathf.Max(1f - (float)(_age / Duration), 0f);
		_halo.Modulate = new Color(1f, 1f, 1f, strength);
		_core.Modulate = _halo.Modulate;

		if (_age >= _nextFlicker && _age < Duration)
		{
			_nextFlicker += FlickerInterval;
			Reshape();
		}

		if (_age >= SparkDuration)
			QueueFree();
	}

	private void Strike()
	{
		Vector2 end = GlobalPosition + Vector2.Right.Rotated(GlobalRotation) * Range;

		var hit = GetWorld2D().DirectSpaceState.IntersectRay(
			PhysicsRayQueryParameters2D.Create(GlobalPosition, end, CollisionMask)
		);

		_path.Add(GlobalPosition);

		if (hit.Count == 0)
		{
			_path.Add(end);
			return;
		}

		var struck = new List<Node2D>();
		var target = ShieldBubble.GetBody((Node2D)hit["collider"].AsGodotObject());
		Vector2 point = hit["position"].AsVector2();
		float damage = Damage;

		while (target != null)
		{
			_path.Add(point);
			struck.Add(target);

			// It ends in things like asteroids
			if (target is not IDamageable damageable)
				break;

			ClingingEffect.AddTo(target, TargetEffect);

			// It jumps to the middle of the others, so what counts is where it comes from
			ShieldBubble.ShowHit(target, struck.Count == 1 ? point : _path[^2], damage);

			if (target is IShockable shockable)
				shockable.Shock(ShockSeconds);

			if (DealsDamage)
			{
				damageable.TakeDamage(damage * DamageRules.VersusTarget(IsSmall, target), Kind, new Attacker(OwnerId, ItemId));

				if (Upgrades.HasFlag(Upgrade.Paralysis) && target is Enemy enemy)
					enemy.KeepQuiet(ParalysisTime);
			}

			damage *= JumpDamage;

			target = struck.Count <= Jumps ? FindNext(point, struck) : null;
			point = target?.GlobalPosition ?? point;
		}

		int spare = Jumps + 1 - struck.Count;

		if (DealsDamage && spare > 0 && Upgrades.HasFlag(Upgrade.Discharge) && struck[0] is IDamageable first)
			first.TakeDamage(Damage * SpareBolt * spare * DamageRules.VersusTarget(IsSmall, struck[0]), Kind, new Attacker(OwnerId, ItemId));
	}

	private Node2D FindNext(Vector2 point, List<Node2D> struck)
	{
		return Nearby.Find(this, point, JumpRange, CollisionMask)
			.Where(body => body is IDamageable && !struck.Contains(body))
			.MinBy(body => body.GlobalPosition.DistanceSquaredTo(point));
	}

	// Along the whole path, so that the air around the lightning sparkles
	private void ShowSparks()
	{
		var sparks = GetNode<CpuParticles2D>("Sparks");
		sparks.EmissionPoints = CreateJaggedPath();
		sparks.Emitting = true;
	}

	private void Reshape()
	{
		_halo.Points = CreateJaggedPath();
		_core.Points = _halo.Points;
	}

	private Vector2[] CreateJaggedPath()
	{
		var points = new List<Vector2> { ToLocal(_path[0]) };

		for (int i = 1; i < _path.Count; i++)
		{
			Vector2 from = ToLocal(_path[i - 1]);
			Vector2 to = ToLocal(_path[i]);
			Vector2 side = (to - from).Normalized().Orthogonal();
			int pieces = Mathf.Max((int)(from.DistanceTo(to) / PieceLength), 1);

			for (int piece = 1; piece < pieces; piece++)
			{
				float offset = (float)GD.RandRange(-Jaggedness, Jaggedness);
				points.Add(from.Lerp(to, (float)piece / pieces) + side * offset);
			}

			points.Add(to);
		}

		return points.ToArray();
	}
}
