using Godot;

// Insectoid artillery. Its whole hull is one laser, which reaches very far and can only be
// aimed by turning the ship. It stands still for that and turns slower and slower, so
// flying to its side works, and so does a rock.
public partial class Spindle : Enemy
{
	// How far away from straight ahead it already starts
	private const float StartAngle = 0.12f;

	// How fast it turns while it warns and while it burns, as a part of its normal speed
	private const float WarnTurning = 0.5f;
	private const float BurnTurning = 0.16f;

	[Export]
	public float StayDistance = 900f;

	private float _turnSpeed;

	public override void _Ready()
	{
		base._Ready();
		_turnSpeed = TurnSpeed;
	}

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		Vector2 way = Target.GlobalPosition - GlobalPosition;

		TurnSpeed = _turnSpeed *
			(Lasers.IsBurningNow ? BurnTurning : Lasers.IsWarning ? WarnTurning : 1f);
		TurnToward(way, delta);

		if (Lasers.IsBusy)
			Fly(Vector2.Zero, delta);
		else
			FlyToFight(Run.Encounter.KeepInside(Target.GlobalPosition - way.Normalized() * StayDistance), delta);
	}

	protected override bool CanStartLasers()
	{
		return Target != null &&
			Mathf.Abs(Vector2.Up.Rotated(Rotation).AngleTo(Target.GlobalPosition - GlobalPosition)) < StartAngle &&
			Run.Encounter.HasClearView(this, Target.GlobalPosition) &&
			base.CanStartLasers();
	}
}
