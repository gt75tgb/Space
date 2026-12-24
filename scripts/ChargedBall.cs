using System.Linq;
using Godot;

// The ball of a ChargeGun. Its energy decides how big and strong it is. With enough of it,
// lightning strikes what it flies past, and much more of it where it bursts.
public partial class ChargedBall : Bullet
{
	// From this much on there is lightning
	public const float LightningEnergy = 0.6f;

	// What is left of its damage and its blast without any energy
	public const float LeastDamage = 0.04f;
	private const float LeastBlast = 0.3f;

	// How much its picture is scaled, without any energy and with all of it
	private const float LeastSize = 0.3f;
	private const float FullSize = 1.4f;

	// A StormBurst
	[Export]
	public PackedScene Lightning;

	// On its way: the damage of one strike as a part of that of the ball, how far it goes,
	// how many enemies it finds, and the seconds between two
	[Export]
	public float WayDamage = 0.05f;

	[Export]
	public float WayRange = 170f;

	[Export]
	public int WayTargets = 2;

	[Export]
	public float WayInterval = 0.4f;

	// The same for where it bursts
	[Export]
	public float BurstDamage = 0.15f;

	[Export]
	public float BurstRange = 250f;

	[Export]
	public int BurstTargets = 5;

	// From 0 to 1, comes with the shot
	public float Energy = 1f;

	private float _strikeIn;

	private bool HasLightning => Energy >= LightningEnergy;

	// How big the picture is, also while it is still growing in front of the barrel
	public static float GetSize(float energy) => Mathf.Lerp(LeastSize, FullSize, Mathf.Sqrt(energy));

	public override void _Ready()
	{
		float size = GetSize(Energy);
		var shape = GetNode<CollisionShape2D>("CollisionShape2D");

		// All balls share the one in the scene
		shape.Shape = new CircleShape2D { Radius = ((CircleShape2D)shape.Shape).Radius * size };

		GetNode<Node2D>("Sprite2D").Scale = Vector2.One * size;
		GetNode<Node2D>("Sprite2D/Crackle").Visible = HasLightning;

		Damage *= Mathf.Lerp(LeastDamage, 1f, Energy);
		ExplosionRadius *= Mathf.Lerp(LeastBlast, 1f, Energy);
		_strikeIn = WayInterval;

		base._Ready();
	}

	protected override void Steer(float delta)
	{
		base.Steer(delta);

		if (!HasLightning)
			return;

		_strikeIn -= delta;

		if (_strikeIn > 0f)
			return;

		_strikeIn = WayInterval;

		// Without anybody close there would only be a flash
		if (StormBurst.FindTargets(this, GlobalPosition, WayRange, CollisionMask).Any())
			Strike(WayDamage, WayRange, WayTargets);
	}

	protected override void Explode()
	{
		base.Explode();

		if (!HasLightning)
			return;

		Strike(BurstDamage, BurstRange, BurstTargets);
		FightSounds.Play(FightSound.Zap, GlobalPosition);
	}

	// Always energy, so it is good against the shields that stop plasma
	private void Strike(float part, float range, int targets)
	{
		StormBurst burst = Lightning.Instantiate<StormBurst>();

		burst.Position = Position;
		burst.Damage = Damage * part;
		burst.Range = range;
		burst.Targets = targets;
		burst.Kind = DamageKind.Energy;
		burst.DealsDamage = DealsDamage;
		burst.OwnerId = OwnerId;
		burst.ItemId = ItemId;
		burst.CollisionMask = CollisionMask;
		GetParent().AddChild(burst);
	}
}
