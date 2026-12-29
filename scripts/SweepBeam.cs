using Godot;

// The beam of the Caretakers: a thin line shows where it starts, and then it swings to the
// other side, always at the same speed. It is a shot like any other, so that an echo can
// repeat it. The real one goes with its ship and ends with it, an echo stays where it is.
public partial class SweepBeam : Node2D, IShot, IFromShip
{
	private const float HitInterval = 0.1f;
	private const float StartWidth = 1.5f;

	private static readonly Color BeamColor = new(2.6f, 0.5f, 0.32f);
	private static readonly Color CoreColor = new(2.8f, 1.9f, 1.4f);

	// For each second
	[Export]
	public float Damage { get; set; } = 16f;

	[Export]
	public float Length = 620f;

	[Export]
	public float Width = 9f;

	[Export]
	public float WarnTime = 0.8f;

	[Export]
	public float SweepTime = 3f;

	[Export(PropertyHint.None, "suffix:°")]
	public float SweepDegrees = 70f;

	public bool DealsDamage { get; set; }
	public DamageKind Kind { get; set; }
	public long OwnerId { get; set; }
	public int ItemId { get; set; }
	public uint CollisionMask { get; set; } = Layers.HitByEnemies;
	public Upgrade Upgrades { get; set; }
	public bool IsSmall { get; set; }

	// 1 or -1, the way that it swings. Set before it enters the tree.
	public float Side { get; set; } = 1f;

	public Node2D From { get; set; }

	private bool _hasShip;
	private Vector2 _offset;
	private float _middle;
	private float _age;
	private float _hitIn = HitInterval;
	private float _reached;

	public float Duration => WarnTime + SweepTime;

	private bool IsOn => _age >= WarnTime;

	public override void _Ready()
	{
		_middle = Rotation;
		_reached = Length;
		_hasShip = From != null;

		if (_hasShip)
			_offset = GlobalPosition - From.GlobalPosition;

		Turn();
	}

	private void Turn()
	{
		float part = Mathf.Clamp((_age - WarnTime) / SweepTime, 0f, 1f);
		Rotation = _middle + Mathf.DegToRad(SweepDegrees) * (part - 0.5f) * Side;
	}

	public override void _PhysicsProcess(double delta)
	{
		_age += (float)delta;

		// Whatever stops its ship also stops the beam
		if (_age >= Duration ||
			(_hasShip && (!IsInstanceValid(From) || From is Enemy { IsAlive: false } or Enemy { IsShocked: true })))
		{
			QueueFree();
			return;
		}

		if (_hasShip)
			GlobalPosition = From.GlobalPosition + _offset;

		Turn();
		QueueRedraw();

		if (!IsOn)
			return;

		_hitIn -= (float)delta;

		bool hits = _hitIn <= 0f;

		if (hits)
			_hitIn += HitInterval;

		Cast(hits ? Damage * HitInterval : 0f);
	}

	private void Cast(float damage)
	{
		var ray = PhysicsRayQueryParameters2D.Create(
			GlobalPosition,
			GlobalPosition + Vector2.Right.Rotated(GlobalRotation) * Length,
			CollisionMask
		);
		var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);

		_reached = Length;

		if (hit.Count == 0)
			return;

		Vector2 place = hit["position"].AsVector2();
		Node2D body = ShieldBubble.GetBody(hit["collider"].As<Node2D>());

		_reached = GlobalPosition.DistanceTo(place);

		if (damage <= 0f)
			return;

		ShieldBubble.ShowHit(body, place, damage);

		if (DealsDamage && body is IDamageable target)
			target.TakeDamage(damage, Kind, new Attacker(OwnerId, ItemId));
	}

	public override void _Draw()
	{
		if (!IsOn)
		{
			float part = _age / WarnTime;
			DrawLine(Vector2.Zero, new Vector2(Length, 0f), new Color(BeamColor, 0.2f + 0.5f * part), StartWidth);
			return;
		}

		var end = new Vector2(_reached, 0f);

		DrawLine(Vector2.Zero, end, new Color(BeamColor, 0.35f), Width * 1.9f, true);
		DrawLine(Vector2.Zero, end, BeamColor, Width, true);
		DrawLine(Vector2.Zero, end, CoreColor, Width * 0.35f, true);
		DrawCircle(Vector2.Zero, Width * 0.8f, BeamColor);

		if (_reached < Length)
			DrawCircle(end, Width, BeamColor);
	}
}
