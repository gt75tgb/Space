using Godot;

// Stays away and only fires its small weapons, until it comes close for a raid
// and uses everything it has. After that it needs a rest.
public partial class Corsair : ReaverShip
{
	private const double RaidPause = 9.0;
	private const double RaidTime = 6.0;

	private const float RaidDistance = 330f;
	private const float RaidSpeed = 1.5f;

	// Its small weapons only fire during the first part of every round
	private const double FireRound = 3.0;
	private const double FireTime = 1.6;

	private double _raidIn = GD.RandRange(RaidPause * 0.4, RaidPause);
	private double _raidLeft;

	public override double? StrikeIn => _raidIn;

	private bool IsRaiding => _raidLeft > 0.0;

	protected override bool MayFire(int mount)
	{
		bool isAllowed = IsRaiding ||
			(IsMount(mount, SlotType.Small) && (Pilot != null || Mathf.PosMod(Age + Id * 0.9, FireRound) < FireTime));

		return isAllowed && base.MayFire(mount);
	}

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		_raidIn -= delta;
		_raidLeft -= delta;

		if (_raidIn <= 0.0 && MayStrike)
		{
			_raidLeft = RaidTime;
			_raidIn = RaidTime + RaidPause * PauseFactor;
			Side = -Side;
		}

		SpeedFactor = IsRaiding ? RaidSpeed : 1f;
		Circle(IsRaiding ? RaidDistance : OrbitDistance, delta);
	}
}
