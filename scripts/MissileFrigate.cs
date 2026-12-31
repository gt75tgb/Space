using Godot;

// Stays far away. Fires its missiles from the open, then moves somewhere else
// and reloads behind a rock if it can. Runs from ships that come close, but is
// slower than any of them.
public partial class MissileFrigate : Enemy
{
	protected override bool HuntsCraft => true;

	private const float FleeDistance = 550f;

	// Seconds before it fires when it starts to look for a free line
	private const double AimTime = 3.0;

	// How many places it compares before it hides
	private const int Choices = 8;

	[Export]
	public float StayDistance = 800f;

	// Its missiles fly further than that
	protected override float AttackReach => StayDistance * 1.4f;

	// Where it hides, null while it doesn't
	private Vector2? _goal;

	// Missiles don't find their way around rocks
	protected override bool WantsToLaunch => Pilot != null || !HasCover(GlobalPosition);

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		Vector2 away = (GlobalPosition - Target.GlobalPosition).Normalized();
		TurnToward(-away, delta);

		if (TargetDistance < FleeDistance)
		{
			_goal = null;
			FlyToward(Run.Encounter.KeepInside(GlobalPosition + away * 500f), delta);
			return;
		}

		// Out of its cover, to where it can fire
		if (LaunchIn <= AimTime)
		{
			_goal = null;
			FlyToFight(Run.Encounter.KeepInside(Target.GlobalPosition + away * StayDistance), delta);
			return;
		}

		_goal ??= PickCover();
		FlyToward(_goal.Value, delta);
	}

	// Compares some places around the ship it fights
	private Vector2 PickCover()
	{
		float start = Target.GlobalPosition.AngleToPoint(GlobalPosition);
		Vector2 best = GlobalPosition;
		float bestScore = float.MinValue;

		for (int i = 0; i < Choices; i++)
		{
			float angle = start + (float)GD.RandRange(-1.1, 1.1);
			float distance = StayDistance * (float)GD.RandRange(0.85, 1.15);
			Vector2 place = Run.Encounter.KeepInside(
				Target.GlobalPosition + Vector2.FromAngle(angle) * distance
			);

			// Cover matters most, after that not being too far away
			float score = (HasCover(place) ? 1000f : 0f) -
				GlobalPosition.DistanceTo(place);

			if (score <= bestScore)
				continue;

			best = place;
			bestScore = score;
		}

		return best;
	}

	// Whether something solid is between that place and the ship
	private bool HasCover(Vector2 place)
	{
		var ray = PhysicsRayQueryParameters2D.Create(
			place,
			Target.GlobalPosition,
			Layers.Obstacles
		);

		return GetWorld2D().DirectSpaceState.IntersectRay(ray).Count > 0;
	}
}
