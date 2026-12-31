using Godot;

// Artillery. Stays far away and fires three shells at where the ship is going
// to be. Red circles show where they land.
public partial class MonitorShip : Enemy
{
	private const float StayDistance = 1350f;
	private const float FireReach = 1700f;

	private const int Shells = 3;
	private const double ShellPause = 1.2;
	private const double SalvoPause = 9.0;

	// How fast the shells fly, the same as in their scene
	private const float ShellSpeed = 480f;
	private const float Scatter = 70f;

	private double _fireIn = 5.0;
	private int _shellsLeft;
	private float _shotDistance;

	public override float ShotDistance => _shotDistance;
	protected override float AttackReach => FireReach;
	public override float PilotReach => FireReach;
	public override double? StrikeIn => _fireIn;

	// It decides by itself when every shell comes
	protected override bool WantsToFire => false;

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		Vector2 away = (GlobalPosition - Target.GlobalPosition).Normalized();

		FlyToFight(
			Run.Encounter.KeepInside(Target.GlobalPosition + away * StayDistance),
			delta
		);
		TurnToward(-away, delta);
		Fire(delta);
	}

	private void Fire(double delta)
	{
		_fireIn -= delta;

		if (_fireIn > 0.0 || TargetDistance > FireReach || !Run.Encounter.CanSee(this, Target))
			return;

		if (_shellsLeft == 0)
		{
			if (!Run.Encounter.Director.MayAttack(this))
				return;

			_shellsLeft = Shells;
		}

		GunMountScript mount = Mounts[0];
		float flight = TargetDistance / ShellSpeed;
		Vector2 aim = Target.GlobalPosition + TargetVelocity * flight +
			Vector2.FromAngle(GD.Randf() * Mathf.Tau) * GD.Randf() * Scatter;

		// The gun is a part of the ship, so only the shell turns
		mount.GlobalRotation = mount.GlobalPosition.AngleToPoint(aim) + Mathf.Pi / 2f;
		_shotDistance = mount.Gun.MuzzlePosition.DistanceTo(aim);
		Run.FireGun(Id, Mounts, 0);

		_shellsLeft--;
		_fireIn = _shellsLeft > 0 ? ShellPause : SalvoPause * PauseFactor;
	}
}
