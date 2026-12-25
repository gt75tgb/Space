using Godot;

// Like a Bulwark with a real gun: a thick plate in front, and nothing at its sides. It
// comes close and fires bursts of three shells. While it does, and for a moment after,
// it can hardly turn, which is the chance to get around it.
public partial class AssaultGunship : Bulwark
{
	private const float BusyTurn = 0.2f;

	// Drifts to one side while it keeps its distance, in radians
	private const float LookAhead = 0.3f;

	// How long after a burst it stays slow
	private const double Recovery = 1.3;

	private float _normalTurn;

	private BurstGun Gun => (BurstGun)Mounts[0].Gun;

	public override void _Ready()
	{
		base._Ready();
		_normalTurn = TurnSpeed;
	}

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		TurnSpeed = Gun.IsInBurst(Recovery) ? _normalTurn * BusyTurn : _normalTurn;

		Vector2 center = Target.GlobalPosition;
		float side = Id % 2 == 0 ? LookAhead : -LookAhead;
		float angle = center.AngleToPoint(GlobalPosition) + side;

		FlyToFight(Run.Encounter.KeepInside(center + Vector2.FromAngle(angle) * HoldDistance), delta);
		TurnToward(center - GlobalPosition, delta);
	}
}
