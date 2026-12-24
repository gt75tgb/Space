using Godot;

// The missile of the lithoids. It has no explosion: only the ship that it hits gets damage,
// but a lot, and is pushed. Slow at first and bad at turning, so flying aside works.
public partial class Spike : Missile
{
	private static readonly Color DustColor = new(1.5f, 1.3f, 0.9f);

	private const float DustSize = 46f;

	// How much speed the ship gets, and how long nothing holds it back
	private const float Push = 70f;
	private const double PushTime = 0.5;

	// Where it has hit is only known by the host, see ShieldBubble.ExpectHit
	private const float WaveReach = 60f;

	protected override void Finish()
	{
		if (GetSlideCollisionCount() > 0)
		{
			KinematicCollision2D hit = GetSlideCollision(0);

			Run.Flash(hit.GetPosition(), DustSize, DustColor, BlastKind.Bump);

			if (ShieldBubble.GetBody(hit.GetCollider() as Node2D) is { } body)
				Strike(body);
		}

		Run.RemoveEnemy(this);
	}

	private void Strike(Node2D body)
	{
		if (body is IDamageable target)
			target.TakeDamage(Damage, DamageKind.Kinetic, default, IgnoresShields);

		if (body is not Ship ship || ship.IsQueuedForDeletion())
			return;

		ship.LoseGrip(PushTime);
		ship.ApplyCentralImpulse(Vector2.Up.Rotated(Rotation) * Push * ship.Mass);
	}

	public override void _ExitTree()
	{
		if (Run?.Encounter != null)
		{
			foreach (Ship ship in Run.Ships)
			{
				if (ship.GlobalPosition.DistanceTo(GlobalPosition) < ship.Radius + WaveReach)
					ShieldBubble.ExpectHit(ship, GlobalPosition);
			}
		}

		base._ExitTree();
	}
}
