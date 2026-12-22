using System.Collections.Generic;
using System.Linq;
using Godot;

// The shield of a ship, thrown forward. Widens as it flies and hits everything
// in front of it once. Every machine shows its own, the host does the damage.
public partial class ShieldWave : Node2D
{
	private const float StartRadius = 90f;

	public Run Run;
	public float Damage;
	public float Range;
	public long OwnerId;
	public int ItemId;

	// Only true on the host
	public bool DealsDamage;

	// With the options of the two items: in all directions, just as strong at the end, and
	// how long small enemies can't fire after it
	public bool IsRing;
	public bool KeepsForce;
	public double QuietSeconds;

	// To each side, in radians
	protected virtual float HalfAngle => IsRing ? Mathf.Pi : 0.6f;

	protected virtual float Speed => 950f;

	// How much of the damage is left at the end of its range
	protected virtual float EndDamage => 1f;

	// Above 1, so that it glows
	protected virtual Color WaveColor => new(0.6f, 1.3f, 2.4f);

	protected float Radius { get; private set; } = StartRadius;

	// From 0 to 1, how much of the way is behind it
	protected float Flown => Mathf.Clamp(Radius / Range, 0f, 1f);

	private readonly HashSet<Enemy> _hit = new();
	private PackedScene _targetEffect;

	public override void _Ready()
	{
		ZIndex = 1;
		_targetEffect = Effects.Load("res://weapons/effects/shocked.tscn");
	}

	public override void _PhysicsProcess(double delta)
	{
		Radius += Speed * (float)delta;

		// A copy, because the damage can destroy enemies
		foreach (Enemy enemy in Run.Enemies.Where(IsReached).ToArray())
		{
			_hit.Add(enemy);
			ClingingEffect.AddTo(enemy, _targetEffect);

			if (DealsDamage)
			{
				enemy.TakeDamage(
					Damage * Mathf.Lerp(1f, KeepsForce ? 1f : EndDamage, Flown),
					DamageKind.Normal,
					new Attacker(OwnerId, ItemId)
				);

				if (QuietSeconds > 0.0)
					enemy.KeepQuiet(QuietSeconds);
			}
		}

		if (Radius >= Range)
			QueueFree();
	}

	private bool IsReached(Enemy enemy)
	{
		Vector2 way = enemy.GlobalPosition - GlobalPosition;

		if (enemy.IsFriendly || _hit.Contains(enemy) || way.Length() - enemy.Size > Radius)
			return false;

		// Touching the side of something big is enough
		float edge = Mathf.Atan2(enemy.Size, way.Length());
		return Mathf.Abs(Mathf.AngleDifference(GlobalRotation, way.Angle())) < HalfAngle + edge;
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	public override void _Draw()
	{
		// The front, and weaker ones following it
		for (int i = 0; i < 4; i++)
		{
			float alpha = (0.25f + 0.75f * (1f - Flown)) / (1 + i);
			DrawFront(Radius - i * 28f, 12f - i * 2.5f, alpha);
		}
	}

	protected void DrawFront(float radius, float width, float alpha)
	{
		if (radius <= 0f)
			return;

		DrawArc(
			Vector2.Zero,
			radius,
			-HalfAngle,
			HalfAngle,
			40,
			new Color(WaveColor, alpha),
			width
		);
	}
}
