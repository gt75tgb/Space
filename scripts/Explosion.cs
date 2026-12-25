using Godot;

// Hurts everything around it once and shows a burst of particles. Made by
// bullets that have an explosion radius.
public partial class Explosion : Node2D
{
	// The particles in the scene are made for an explosion of this size
	private const float SceneRadius = 100f;

	// Until the last smoke is gone
	private const double Duration = 1.3;

	// It lights up everything around it, further than it reaches, and fades in
	// this many seconds. Big ones shine longer.
	private const float LightReach = 4f;
	private const float HaloReach = 1.9f;
	private const float LightTime = 0.35f;
	private const float LightTimePerRadius = 0.0012f;
	private const float LightEnergy = 7f;
	private const float HaloStrength = 0.45f;

	// Small ones come from weapons that fire all the time
	private const float SmallestLight = 55f;

	// What everything that gets hit is covered in
	[Export]
	public PackedScene TargetEffect;

	public float Radius;
	public float Damage;
	public DamageKind Kind;
	public long OwnerId;
	public int ItemId;
	public uint CollisionMask;
	public Color Color;

	// Only true on the host
	public bool DealsDamage;

	// What it sounds like
	public BlastKind Blast;

	// Louder or quieter than normal, in decibels
	public float Volume;

	// Only hurts what it reaches inside of a shield
	public bool IgnoresShields;

	// What the levels of the weapon have given it
	public Upgrade Upgrades;

	// From a small weapon, see DamageRules.VersusTarget
	public bool IsSmall;

	// How much of a blast counts as its middle
	private const float MiddlePart = 1f / 3f;

	// Twice as much for what is in the middle of a blast there. The edge of something
	// big counts.
	public static float GetMiddleFactor(Upgrade upgrades, Vector2 place, float radius, Node2D body)
	{
		if (!upgrades.HasFlag(Upgrade.DirectHit))
			return 1f;

		float size = body is Enemy enemy ? Mathf.Min(enemy.BodySize.X, enemy.BodySize.Y) / 2f : 0f;
		return body.GlobalPosition.DistanceTo(place) - size < radius * MiddlePart ? 2f : 1f;
	}

	private bool _hasHit;
	private double _age;
	private PointLight2D _light;
	private Sprite2D _halo;
	private Color _lightColor;

	// Doesn't hurt anything unless the rest is set as well, before it enters
	// the tree.
	public static Explosion Create(Vector2 position, float radius, Color color)
	{
		var explosion = Effects.Load("res://weapons/effects/explosion.tscn")
			.Instantiate<Explosion>();

		explosion.Position = position;
		explosion.Radius = radius;
		explosion.Color = color;
		return explosion;
	}

	public override void _Ready()
	{
		Scale = Vector2.One * Radius / SceneRadius;
		GetNode<Node2D>("Glow").Modulate = Color;
		LightUp();

		if (Blast == BlastKind.Explosion)
			CameraShake.AddBlast(GlobalPosition, Radius);

		FightSounds.PlayBlast(Blast, Radius, GlobalPosition, Volume);
	}

	private void LightUp()
	{
		_light = GetNode<PointLight2D>("Light");
		_halo = GetNode<Sprite2D>("Halo");

		if (Radius < SmallestLight)
		{
			_light.Enabled = false;
			_halo.Visible = false;
			return;
		}

		// Explosions have colors above 1, so that they glow. A light only needs
		// the hue.
		float brightest = Mathf.Max(Color.R, Mathf.Max(Color.G, Color.B));
		_lightColor = new Color(Color.R / brightest, Color.G / brightest, Color.B / brightest);

		// The whole scene is scaled already
		float size = SceneRadius * 2f / _light.Texture.GetWidth();

		_light.Color = _lightColor;
		_light.TextureScale = size * LightReach;
		_halo.Scale = Vector2.One * size * HaloReach;
		ShowLight(1f);
	}

	private void ShowLight(float strength)
	{
		_light.Energy = LightEnergy * strength * VisualStyle.LightFactor;
		_halo.Modulate = new Color(_lightColor, HaloStrength * strength);
	}

	public override void _Process(double delta)
	{
		if (!_light.Enabled)
			return;

		float left = 1f - (float)_age / (LightTime + Radius * LightTimePerRadius);

		if (left <= 0f)
		{
			_light.Enabled = false;
			_halo.Visible = false;
			return;
		}

		// Bright at first, and then a long end
		ShowLight(left * left);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!_hasHit)
		{
			_hasHit = true;
			HitEverything();
		}

		_age += delta;

		if (_age >= Duration)
			QueueFree();
	}

	private void HitEverything()
	{
		// Made by the host, which is the only one that knows whom it hurts
		if (CollisionMask == 0)
		{
			if (Blast == BlastKind.Explosion)
				ExpectHits();

			return;
		}

		uint mask = IgnoresShields ? CollisionMask & ~Layers.Shields : CollisionMask;

		foreach (Node2D body in Nearby.Find(this, GlobalPosition, Radius, mask))
		{
			if (body is not IDamageable target || (body is Ship ship && IsCovered(ship)))
				continue;

			ClingingEffect.AddTo(body, TargetEffect).Modulate = Color;

			if (!IgnoresShields)
				ShieldBubble.ShowHit(body, GlobalPosition, Damage);

			if (!DealsDamage)
				continue;

			float factor =
				WeaponUpgrades.GetFactor(Upgrades, body) *
				GetMiddleFactor(Upgrades, GlobalPosition, Radius, body) *
				DamageRules.VersusTarget(IsSmall, body);

			target.TakeDamage(Damage * factor, Kind, new Attacker(OwnerId, ItemId), IgnoresShields);
		}
	}

	private void ExpectHits()
	{
		foreach (Node2D body in Nearby.Find(this, GlobalPosition, Radius, Layers.Shields))
			ShieldBubble.ExpectHit(body, GlobalPosition);
	}

	// Behind its directed shield. The bubble reaches further than the hull, but
	// what it doesn't stop only counts when the explosion is that close.
	private bool IsCovered(Ship ship)
	{
		return !IgnoresShields &&
			ship.Projector?.Covers(GlobalPosition) == true &&
			!Nearby.Find(this, GlobalPosition, Radius, Layers.Players).Contains(ship);
	}
}
