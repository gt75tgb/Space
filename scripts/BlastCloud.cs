using Godot;

// What some blasts leave behind for a few seconds. Hurts enemies in it a little, and
// destroys their missiles and craft. Every machine draws its own.
public partial class BlastCloud : Node2D
{
	private const double Duration = 4.0;
	private const double HurtInterval = 0.5;

	// How much of the blast it is as big as, and how much of its damage it does with
	// every step
	private const float SizePart = 0.8f;
	private const float DamagePart = 0.08f;
	private const int Puffs = 11;

	private readonly float _radius;
	private readonly float _damage;
	private readonly DamageKind _kind;
	private readonly Attacker _attacker;
	private readonly bool _dealsDamage;
	private readonly Color _color;

	private double _age;
	private double _hurtIn;

	public BlastCloud(
		Vector2 place,
		float blastRadius,
		float blastDamage,
		DamageKind kind,
		Attacker attacker,
		bool dealsDamage,
		Color color)
	{
		Position = place;
		ZIndex = -1;
		_radius = blastRadius * SizePart;
		_damage = blastDamage * DamagePart;
		_kind = kind;
		_attacker = attacker;
		_dealsDamage = dealsDamage;
		_color = color;
	}

	// Godot creates one of these without arguments when it loads the script
	public BlastCloud()
	{
	}

	public override void _PhysicsProcess(double delta)
	{
		_age += delta;
		QueueRedraw();

		if (_age >= Duration)
		{
			QueueFree();
			return;
		}

		_hurtIn -= delta;

		if (!_dealsDamage || _hurtIn > 0.0)
			return;

		_hurtIn = HurtInterval;

		foreach (Node2D body in Nearby.Find(this, GlobalPosition, _radius, Layers.HitByPlayers & ~Layers.Gas))
		{
			if (body is not Enemy { IsFriendly: false, IsObstacle: false } enemy)
				continue;

			bool isWeak = enemy is Missile or WingCraft;

			enemy.TakeDamage(isWeak ? enemy.MaxHull * 2f : _damage, _kind, _attacker, isWeak);
		}
	}

	public override void _Draw()
	{
		float fade = Mathf.Min((float)(Duration - _age) / 1.2f, 1f) * Mathf.Min((float)_age / 0.25f, 1f);

		for (int i = 0; i < Puffs; i++)
		{
			// Always the same places, slowly turning
			float angle = i * 2.4f + (float)_age * (i % 2 == 0 ? 0.25f : -0.2f);
			float away = _radius * 0.62f * Mathf.Sqrt((i + 0.5f) / Puffs);
			float size = _radius * (0.34f + 0.1f * Mathf.Sin(i * 1.7f + (float)_age));

			DrawCircle(Vector2.FromAngle(angle) * away, size, new Color(_color, 0.07f * fade));
		}

		DrawArc(Vector2.Zero, _radius, 0f, Mathf.Tau, 48, new Color(_color, 0.22f * fade), 2f);
	}
}
