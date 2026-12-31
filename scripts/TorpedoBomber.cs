using Godot;

// Comes closer, shows where it aims, launches one torpedo that ignores shields
// and backs off until it has the next one.
public partial class TorpedoBomber : Enemy
{
	private const double AimTime = 1.2;
	private const float AimRange = 900f;

	// How well it has to point at the ship before it aims, in radians
	private const float AimAngle = 0.25f;

	private const float RetreatSpeed = 1.3f;

	[Export]
	public float AttackDistance = 650f;

	[Export]
	public float RetreatDistance = 1050f;

	private double _aimLeft;
	private bool _hasAimed;

	public override float WarningLength => 800f;
	public override float WarningWidth => 30f;

	protected override bool WantsToLaunch => _hasAimed;
	protected override bool WaitsForTrigger => false;
	protected override float AttackReach => AimRange;

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		Vector2 way = Target.GlobalPosition - GlobalPosition;
		bool isReloading = LaunchIn > 0.0;

		TurnToward(way, delta);

		if (_aimLeft > 0.0)
		{
			_aimLeft -= delta;
			_hasAimed = _aimLeft <= 0.0;
			Fly(Vector2.Zero, delta);
			return;
		}

		// The torpedo is on its way
		if (isReloading)
			_hasAimed = false;

		SpeedFactor = isReloading ? RetreatSpeed : 1f;

		float distance = isReloading ? RetreatDistance : AttackDistance;
		Vector2 place = Target.GlobalPosition - way.Normalized() * distance;

		place = Run.Encounter.KeepInside(place);

		if (isReloading)
			FlyToward(place, delta);
		else
			FlyToFight(place, delta);

		if (isReloading ||
			_hasAimed ||
			way.Length() > AimRange ||
			Mathf.Abs(Vector2.Up.Rotated(Rotation).AngleTo(way)) > AimAngle ||
			!Run.Encounter.CanSee(this, Target) ||
			!Run.Encounter.Director.MayAttack(this))
		{
			return;
		}

		_aimLeft = AimTime;
		Warn(AimTime);
	}
}
