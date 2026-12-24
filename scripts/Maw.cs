using Godot;

// The insectoid flagship, an elite. A laser as long as the arena between its prows, four
// lasers on its arms that are parts of their own, a hangar with Barbs, missiles, and small
// guns. Below half of its hull it launches everything faster and hardly rests.
public partial class Maw : ArmedCarrier
{
	private const float AngryBelow = 0.5f;
	private const float AngryPace = 1.7f;

	// It turns with its big laser, so that has to be slow enough to escape
	private const float BurnTurning = 0.3f;

	// How far away from straight ahead it already starts
	private const float StartAngle = 0.2f;

	private float _turnSpeed;
	private bool _isAngry;

	public override void _Ready()
	{
		base._Ready();
		_turnSpeed = TurnSpeed;
	}

	protected override void Move(double delta)
	{
		TurnSpeed = Lasers.IsBusy ? _turnSpeed * BurnTurning : _turnSpeed;
		base.Move(delta);

		if (_isAngry || Hull >= MaxHull * AngryBelow)
			return;

		_isAngry = true;
		BuildPace = AngryPace;
		LaunchInterval /= AngryPace;
		Lasers.RestTime /= AngryPace;
		Run.Say("The Maw opens! It hardly rests any more", true);
	}

	protected override bool CanStartLasers()
	{
		return Target != null &&
			Mathf.Abs(Vector2.Up.Rotated(Rotation).AngleTo(Target.GlobalPosition - GlobalPosition)) < StartAngle &&
			base.CanStartLasers();
	}
}
