using Godot;

// Flies over everything and bursts where the owner pointed. The ring shows
// where that is.
public partial class MortarShell : Node2D, IShot
{
	private const float MinDistance = 120f;

	private static readonly Color WarningColor = new(2.2f, 0.45f, 0.3f);

	// How much bigger it looks at the highest point
	private const float HeightScale = 0.9f;

	[Export]
	public float Damage { get; set; } = 35f;

	[Export]
	public float Speed = 420f;

	[Export]
	public float MaxDistance = 800f;

	[Export]
	public float ExplosionRadius = 120f;

	// A red circle where it lands, for shells of enemies
	[Export]
	public bool ShowsWarning = false;

	// Values above 1 glow
	[Export]
	public Color ExplosionColor = new(0.5f, 2.2f, 0.9f);

	public bool DealsDamage { get; set; }

	public DamageKind Kind { get; set; }

	public long OwnerId { get; set; }

	public int ItemId { get; set; }

	public uint CollisionMask { get; set; } = Layers.HitByPlayers;

	public Upgrade Upgrades { get; set; }

	public bool IsSmall { get; set; }

	// How far it flies. Set before it enters the tree.
	public float Distance { get; set; }

	private Node2D _sprite;
	private float _flown;

	public override void _Ready()
	{
		_sprite = GetNode<Node2D>("Sprite2D");
		Distance = Mathf.Clamp(Distance, MinDistance, MaxDistance);
	}

	public override void _PhysicsProcess(double delta)
	{
		float step = Mathf.Min(Speed * (float)delta, Distance - _flown);

		_flown += step;
		Position += Vector2.Right.Rotated(Rotation) * step;

		if (_flown >= Distance)
		{
			Burst();
			return;
		}

		float height = Mathf.Sin(Mathf.Pi * _flown / Distance);
		_sprite.Scale = Vector2.One * (1f + HeightScale * height);
		QueueRedraw();
	}

	protected void Burst()
	{
		Explosion explosion = Explosion.Create(Position, ExplosionRadius, ExplosionColor);
		explosion.Damage = Damage;
		explosion.Kind = Kind;
		explosion.OwnerId = OwnerId;
		explosion.ItemId = ItemId;
		explosion.CollisionMask = CollisionMask;
		explosion.DealsDamage = DealsDamage;
		explosion.Upgrades = Upgrades;
		explosion.IsSmall = IsSmall;

		GetParent().AddChild(explosion);

		if (Upgrades.HasFlag(Upgrade.Cloud))
			GetParent().AddChild(new BlastCloud(Position, ExplosionRadius, Damage, Kind, new Attacker(OwnerId, ItemId), DealsDamage, ExplosionColor));
		QueueFree();
	}

	public override void _Draw()
	{
		if (ShowsWarning)
		{
			var place = new Vector2(Distance - _flown, 0f);
			float closer = _flown / Distance;

			DrawCircle(place, ExplosionRadius, new Color(WarningColor, 0.04f + 0.05f * closer));
			DrawArc(place, ExplosionRadius, 0f, Mathf.Tau, 48, WarningColor, 3f);
			DrawArc(place, ExplosionRadius * (1f - closer), 0f, Mathf.Tau, 48, WarningColor, 2f);
			return;
		}

		DrawArc(
			new Vector2(Distance - _flown, 0f),
			ExplosionRadius * 0.5f,
			0f,
			Mathf.Tau,
			32,
			new Color(ExplosionColor, 0.35f),
			2f
		);
	}
}
