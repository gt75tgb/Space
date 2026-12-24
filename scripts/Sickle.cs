using Godot;

// The most common insectoid ship. Burns its target from a distance, and comes closer with
// its small guns while the laser rests. The other way around after every beam.
public partial class Sickle : OrbitingEnemy
{
	// While its laser rests
	[Export]
	public float CloseDistance = 300f;

	private bool _wasBurning;

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		if (_wasBurning && !Lasers.IsBurningNow)
			Side = -Side;

		_wasBurning = Lasers.IsBurningNow;
		Circle(Lasers.IsBusy ? OrbitDistance : CloseDistance, delta);
	}
}
