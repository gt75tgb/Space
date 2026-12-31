using Godot;

// The most common lithoid ship. Comes for its target in runs: fast and close with its
// cannon, and then it stays away for a while and only uses its small guns.
public partial class Flint : OrbitingEnemy
{
	private const double RunTime = 5.0;
	private const double AwayTime = 4.0;
	private const float RunSpeed = 1.35f;

	[Export]
	public float CloseDistance = 270f;

	// Not all of them come at the same moment
	// An invader begins one by firing
	private bool IsOnRun => Pilot != null ? Pilot.MayShoot : Mathf.PosMod(Age + Mathf.PosMod(Id, 3) * 2.5, RunTime + AwayTime) < RunTime;

	protected override (double Fire, double Pause) FireRhythm => (RunTime, AwayTime);

	protected override bool MayFire(int mount)
	{
		return Mounts[mount].SlotType == SlotType.Small || IsOnRun;
	}

	protected override void Move(double delta)
	{
		SpeedFactor = IsOnRun ? RunSpeed : 1f;

		if (Target != null)
			Circle(IsOnRun ? CloseDistance : OrbitDistance, delta);
	}
}
