using Godot;

// A slow ball that burns everything near it and flies through all of it. Bursts
// at the end.
public partial class SunOrb : Bullet
{
	// Seconds between burns
	private const float BurnInterval = 0.25f;

	// How much stronger the burst at the end is than one burn
	private const float BurstFactor = 4f;

	private const float SpinSpeed = 1.5f;

	// Above 1, so that it glows
	private static readonly Color AuraColor = new(2f, 0.9f, 0.4f);

	[Export]
	public float BurnRadius = 150f;

	public float BurnPerSecond => Damage / BurnInterval;

	private Node2D _sprite;
	private float _burnIn;

	protected override float BlastDamage => Damage * BurstFactor;

	public override void _Ready()
	{
		base._Ready();
		_sprite = GetNode<Node2D>("Sprite2D");
	}

	// Being close is enough, so touching something does nothing more
	protected override void OnBodyEntered(Node2D body)
	{
	}

	protected override void Steer(float delta)
	{
		_sprite.Rotation += SpinSpeed * delta;
		_burnIn -= delta;

		if (_burnIn > 0f)
			return;

		_burnIn = BurnInterval;

		foreach (Node2D body in Nearby.Find(this, GlobalPosition, BurnRadius, CollisionMask))
		{
			ShieldBubble.ShowHit(body, GlobalPosition, Damage);

			if (DealsDamage && body is IDamageable target)
			{
				target.TakeDamage(
					Damage * Explosion.GetMiddleFactor(Upgrades, GlobalPosition, BurnRadius, body),
					Kind,
					new Attacker(OwnerId, ItemId)
				);
			}
		}
	}

	public override void _Draw()
	{
		DrawCircle(Vector2.Zero, BurnRadius, new Color(AuraColor, 0.06f));
		DrawArc(Vector2.Zero, BurnRadius, 0f, Mathf.Tau, 64, new Color(AuraColor, 0.25f), 3f);
	}
}
