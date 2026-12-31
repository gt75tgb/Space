using Godot;

// Crosses the way of the closest ship again and again, leaving mines where it
// is about to fly.
public partial class Minelayer : Enemy
{
	// Seconds that it looks ahead, and the least distance it keeps
	private const float LookAhead = 6f;
	private const float MinAhead = 330f;

	// How far it goes to each side of the ship's way
	[Export]
	public float CrossDistance = 420f;

	private float _side = 1f;

	// Right in front of the ship is where mines work. Closer ones would only
	// hit something that is already past them.
	protected override bool WantsToLaunch => Pilot != null || TargetDistance > 250f;

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		// A ship that stands still is expected to come toward the minelayer
		Vector2 way = TargetVelocity.Length() > 15f
			? TargetVelocity.Normalized()
			: (GlobalPosition - Target.GlobalPosition).Normalized();

		float ahead = Mathf.Max(TargetVelocity.Length() * LookAhead, MinAhead);
		Vector2 goal = Run.Encounter.KeepInside(
			Target.GlobalPosition + way * ahead + way.Orthogonal() * _side * CrossDistance
		);

		if (GlobalPosition.DistanceTo(goal) < 90f)
			_side = -_side;

		FlyToward(goal, delta);
		TurnToward(Velocity, delta);
	}
}
