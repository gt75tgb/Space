using System.Collections.Generic;
using Godot;

// A rock of a meteor shower. Flies straight through everything and hurts what it
// touches, once each.
public partial class Meteor : Enemy
{
	private const double WarningTime = 3.0;
	private const double LongestTime = 30.0;
	private const float FlySpeed = 430f;
	private const float ShipDamage = 15f;
	private const float EnemyDamage = 34f;

	private static readonly Color DustColor = new(1.6f, 1.1f, 0.6f);

	private readonly HashSet<Node2D> _touched = new();
	private double _waitLeft = WarningTime;
	private bool _warns;
	private bool _wasInside;

	public override bool IsObstacle => true;
	public override bool Leaks => false;
	public override bool HasArrow => false;

	public override float WarningLength => 5600f;
	public override float WarningWidth => Size * 2.6f;

	public override void _Ready()
	{
		base._Ready();

		// Nothing stops it, and it can't be shot down
		CollisionLayer = 0;
		CollisionMask = 0;
	}

	// Host only. The first one of a lane shows it.
	public void Begin(bool warns) => _warns = warns;

	public override void _Process(double delta)
	{
		GetNode<Sprite2D>("Sprite2D").Rotation += 1.3f * (float)delta;
	}

	protected override void Move(double delta)
	{
		if (_warns)
		{
			_warns = false;
			Warn(WarningTime);
		}

		_waitLeft -= delta;

		if (_waitLeft > 0.0)
			return;

		Dash(Vector2.Up.Rotated(Rotation) * FlySpeed);

		foreach (Node2D body in Nearby.Find(this, GlobalPosition, Size, Layers.Players | Layers.Enemies))
		{
			if (body == this || body is not IDamageable target || !_touched.Add(body))
				continue;

			target.TakeDamage(body is Ship ? ShipDamage : EnemyDamage, DamageKind.Kinetic);
			Run.Flash(body.GlobalPosition.Lerp(GlobalPosition, 0.5f), 70f, DustColor, BlastKind.Bump);
		}

		bool isInside = Run.Encounter.IsInside(GlobalPosition);

		_wasInside |= isInside;

		if ((_wasInside && !isInside) || Age > LongestTime)
			Run.RemoveEnemy(this);
	}
}
