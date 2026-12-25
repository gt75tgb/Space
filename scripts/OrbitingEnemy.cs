using Godot;

// Keeps its distance from the closest ship and circles around it.
public partial class OrbitingEnemy : Enemy
{
	// How far ahead on the circle it flies, in radians
	private const float LookAhead = 0.5f;

	// They don't all fly on the same circle: three of them, this far apart as a
	// part of the distance
	private const float LaneGap = 0.13f;
	private const int Lanes = 3;

	// Seconds until it can turn around again at the edge of the arena
	private const double EdgePause = 4.0;

	private double _edgeIn;

	[Export]
	public float OrbitDistance = 400f;

	// 1 or -1, the way around the circle. Half of them start each way.
	protected float Side { get; set; } = 1f;

	public override void _Ready()
	{
		base._Ready();
		Side = Id % 2 == 0 ? 1f : -1f;
	}

	protected override void Move(double delta)
	{
		if (Target != null)
			Circle(OrbitDistance, delta);
	}

	// Without fires it only flies there, and doesn't care whether it sees its target
	protected void Circle(float distance, double delta, bool fires = true)
	{
		// The lane depends on the ID, and the middle one is the normal distance
		distance *= CloserFactor * (1f + (Mathf.PosMod(Id, Lanes) - Lanes / 2) * LaneGap);

		Vector2 center = Target.GlobalPosition;
		float angle = center.AngleToPoint(GlobalPosition);
		Vector2 goal = center + Vector2.FromAngle(angle + LookAhead * Side) * distance;

		_edgeIn -= delta;

		// The circle goes on outside of the arena, so it turns around instead of
		// waiting at the edge with all the others
		if (_edgeIn <= 0.0 &&
			!Run.Encounter.IsInside(goal) &&
			Run.Encounter.IsInside(center + Vector2.FromAngle(angle - LookAhead * Side) * distance))
		{
			_edgeIn = EdgePause;
			Side = -Side;
		}

		goal = Run.Encounter.KeepInside(goal);

		if (fires)
			FlyToFight(goal, delta);
		else
			FlyToward(goal, delta);

		TurnToward(GetFacing(center - GlobalPosition), delta);
	}

	public override bool TurnAround()
	{
		if (_edgeIn > 0.0)
			return false;

		_edgeIn = EdgePause;
		Side = -Side;
		return true;
	}

	// Where its front points while it circles, normally right at the target
	protected virtual Vector2 GetFacing(Vector2 toTarget) => toTarget;
}
