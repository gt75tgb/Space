using Godot;

// The lithoid flagship, an elite. A barrel through its whole hull fires slugs along a line,
// four cannons on its sides are parts of their own, and it has a hangar with Shards, Spikes
// and small guns. Below half of its hull more slugs follow each other.
public partial class Colossus : ArmedCarrier
{
	private const float CrackedBelow = 0.5f;
	private const float CrackedPace = 1.5f;
	private const int CrackedShots = 5;

	// While it aims
	private const float AimTurning = 0.55f;
	private const float AimSpeed = 0.3f;

	private RailCycle _rail;
	private float _turnSpeed;
	private bool _isCracked;

	public override bool DrawsOwnWarning => true;

	public override double? StrikeIn => _rail?.RestLeft;

	protected override bool MayFire(int mount) => Mounts[mount].SlotType != SlotType.Large;

	public override void _Ready()
	{
		base._Ready();
		_turnSpeed = TurnSpeed;
		_rail = GetNode<RailCycle>("Rail");
		_rail.Setup(this);
	}

	protected override void Move(double delta)
	{
		TurnSpeed = _rail.IsLocked ? 0f : _rail.IsAiming ? _turnSpeed * AimTurning : _turnSpeed;
		SpeedFactor = _rail.IsBusy ? AimSpeed : 1f;
		base.Move(delta);

		if (Target != null && _rail.Tick(delta, CanAim, i => Run.FireGun(Id, Mounts, i)))
			Warn(_rail.AimTime);

		if (_isCracked || Hull >= MaxHull * CrackedBelow)
			return;

		_isCracked = true;
		BuildPace = CrackedPace;
		LaunchInterval /= CrackedPace;
		_rail.Shots = CrackedShots;
		Run.Say("The Colossus cracks! Its barrel fires longer now", true);
	}

	private bool CanAim()
	{
		return !IsQuiet &&
			MayStrike &&
			TargetDistance < FireRange &&
			Mathf.Abs(Vector2.Up.Rotated(Rotation).AngleTo(Target.GlobalPosition - GlobalPosition)) < _rail.StartAngle &&
			Run.Encounter.CanSee(this, Target);
	}

	public override void Stun(double seconds)
	{
		base.Stun(seconds);
		_rail.Break();
	}
}
