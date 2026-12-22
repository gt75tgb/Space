using Godot;

// The glowing bubble around everything that has a shield. While the shield is
// up it is solid for what the other side fires, so shots stop at its edge.
// Whatever hits it counts as a hit on the ship or enemy inside, see GetBody.
public partial class ShieldBubble : AnimatableBody2D
{
	// Seconds that a hit can be seen
	private const float FlashTime = 0.35f;

	// The bubble is drawn as a circle of this size and then stretched
	private const float DrawnRadius = 100f;

	// Big enough that no corner of the body sticks out
	private const float SizePart = 0.775f;
	private const float ExtraRadius = 15f;

	// Corners of the hitbox
	private const int Corners = 24;

	// Above 1, so that it glows
	private static readonly Color BubbleColor = new(0.5f, 1.2f, 2.2f);

	private readonly Node2D _body;
	private readonly ShieldCharge _shield;
	private readonly Vector2 _radius;
	private readonly uint _layer;

	// So big that ships can be inside
	public bool IsDome { get; init; }

	private float _lastCharge;
	private float _flash;
	private readonly ShieldWaves _waves;

	// Where something exploded that may have hit it, and for how many seconds that
	// counts. The host only says later whether the shield has lost anything.
	private const double ExpectTime = 0.4;
	private Vector2 _expected;
	private double _expectedFor;

	// Layer is the one for the shields of its side
	public ShieldBubble(Node2D body, ShieldCharge shield, Vector2 bodySize, uint layer)
	{
		_body = body;
		_shield = shield;
		_radius = bodySize * SizePart + Vector2.One * ExtraRadius;
		_layer = layer;
		_lastCharge = shield.Current;
		ZIndex = 1;

		SyncToPhysics = false;
		CollisionLayer = layer;
		CollisionMask = 0;
		AddChild(new CollisionShape2D
		{
			Shape = new ConvexPolygonShape2D { Points = CreateCorners() }
		});

		_waves = new ShieldWaves(_radius, BubbleColor);
		AddChild(_waves);
	}

	// Godot creates one of these without arguments when it loads the script
	public ShieldBubble()
	{
	}

	// The ship or enemy inside when this is a bubble, otherwise the same thing
	public static Node2D GetBody(Node2D hit)
	{
		return hit is ShieldBubble bubble ? bubble._body : hit;
	}

	private static ShieldBubble Find(Node2D body)
	{
		return body switch
		{
			ShieldBubble bubble => bubble,
			Ship ship => ship.Bubble,
			Enemy { IsProtected: false } enemy => enemy.Bubble,
			_ => null
		};
	}

	// A wave over the shield of what was hit, if it has one that is up. From is where
	// the hit comes from. Call it on every machine, and before the damage is done,
	// because that can break the shield.
	public static void ShowHit(Node2D body, Vector2 from, float damage)
	{
		if (body is ShieldBarrier barrier)
			barrier.Projector.ShowHit(from, damage);
		else if (Find(body) is { _shield.IsUp: true } bubble)
			bubble._waves.Add(bubble.GetPlace(from), damage / bubble._shield.Max);
	}

	// The same when only the host knows whether it was hit. The wave comes when the
	// shield gets weaker.
	public static void ExpectHit(Node2D body, Vector2 from)
	{
		if (Find(body) is not { } bubble)
			return;

		bubble._expected = from;
		bubble._expectedFor = ExpectTime;
	}

	// The closest place on the edge, where 1 is the edge
	private Vector2 GetPlace(Vector2 from)
	{
		Vector2 place = (ToLocal(from) / _radius).Normalized();
		return place == Vector2.Zero ? Vector2.Up : place;
	}

	// The same as a real place
	public Vector2 GetEdge(Vector2 from) => ToGlobal(GetPlace(from) * _radius);

	// Which way the shield points there
	public Vector2 GetNormal(Vector2 from)
	{
		return (GetPlace(from) / _radius).Normalized().Rotated(GlobalRotation);
	}

	public bool IsAround(Vector2 point) => (ToLocal(point) / _radius).Length() < 1f;

	private Vector2[] CreateCorners()
	{
		var corners = new Vector2[Corners];

		for (int i = 0; i < Corners; i++)
			corners[i] = Vector2.FromAngle(i * Mathf.Tau / Corners) * _radius;

		return corners;
	}

	// Every machine works this out from the charge, so nothing is sent for it
	public override void _PhysicsProcess(double delta)
	{
		if (_shield == null)
			return;

		uint layer = _shield.IsUp ? _layer : 0;

		if (CollisionLayer != layer)
			CollisionLayer = layer;
	}

	public override void _Process(double delta)
	{
		if (_shield == null)
			return;

		if (_shield.Current < _lastCharge - 0.01f)
		{
			_flash = 1f;

			if (_expectedFor > 0.0)
				_waves.Add(GetPlace(_expected), (_lastCharge - _shield.Current) / _shield.Max);

			_expectedFor = 0.0;
			FightSounds.Play(FightSound.HitShield, GlobalPosition);
		}

		_expectedFor -= delta;
		_lastCharge = _shield.Current;
		_flash = Mathf.Max(_flash - (float)delta / FlashTime, 0f);
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_shield == null || (!_shield.IsUp && _flash <= 0f))
			return;

		float charge = _shield.Current / _shield.Max;

		DrawSetTransform(Vector2.Zero, 0f, _radius / DrawnRadius);
		DrawCircle(Vector2.Zero, DrawnRadius, new Color(BubbleColor, 0.002f + 0.03f * _flash));
		DrawArc(
			Vector2.Zero,
			DrawnRadius,
			0f,
			Mathf.Tau,
			64,
			new Color(BubbleColor, 0.008f + 0.022f * charge + 0.25f * _flash),
			3f
		);
	}
}
