using Godot;

// A sniper. Shows a thin line for a moment and then fires one strong shot
// along it. Hides behind a tank while it reloads.
public partial class Lancer : Enemy
{
	protected override bool HuntsCraft => true;

	private const double AimTime = 2.5;

	// The line stops following the ship this long before the shot, so that
	// moving away at the right moment works
	private const double LockTime = 1.0;

	private const double ReloadTime = 5.5;
	private const float AimRange = 1300f;

	// Seconds before it can fire when it starts to look for a free line
	private const double ComeOutTime = 2.5;

	[Export]
	public float StayDistance = 820f;

	private double _aimLeft;
	private double _reloadLeft = 2.5;

	public override float WarningLength => 1500f;
	public override float WarningWidth => 10f;

	// It only fires the shot it has aimed
	protected override bool WantsToFire => false;
	public override double? StrikeIn => _aimLeft > 0.0 ? ReloadTime : _reloadLeft;

	public override void _Ready()
	{
		base._Ready();

		foreach (GunMountScript mount in Mounts)
			mount.Gun.Kind = DamageKind.Energy;
	}

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		Vector2 way = Target.GlobalPosition - GlobalPosition;

		if (_aimLeft > 0.0)
		{
			Aim(way, delta);
			return;
		}

		_reloadLeft -= delta;
		TurnToward(way, delta);

		Vector2 place = Run.Encounter.Director.GetShelter(this, Target) ??
			Target.GlobalPosition - way.Normalized() * StayDistance;

		place = Run.Encounter.KeepInside(place);

		if (_reloadLeft > ComeOutTime)
			FlyToward(place, delta);
		else
			FlyToFight(place, delta);

		if (_reloadLeft <= 0.0 && CanAim(way) && Run.Encounter.Director.MayAttack(this))
		{
			_aimLeft = AimTime;
			Warn(AimTime);
		}
	}

	private void Aim(Vector2 way, double delta)
	{
		_aimLeft -= delta;
		Fly(Vector2.Zero, delta);

		if (_aimLeft > LockTime)
			TurnToward(way, delta);

		if (_aimLeft > 0.0)
			return;

		_reloadLeft = ReloadTime * PauseFactor;

		for (int i = 0; i < Mounts.Count; i++)
			Run.FireGun(Id, Mounts, i);
	}

	// Close enough, turned toward it and nothing solid in between
	private bool CanAim(Vector2 way)
	{
		if (way.Length() > AimRange ||
			Mathf.Abs(Vector2.Up.Rotated(Rotation).AngleTo(way)) > 0.3f ||
			!Run.Encounter.CanSee(this, Target))
		{
			return false;
		}

		// An invader may waste it on a rock
		if (Pilot != null)
			return true;

		var ray = PhysicsRayQueryParameters2D.Create(
			GlobalPosition,
			Target.GlobalPosition,
			Layers.Obstacles
		);

		return GetWorld2D().DirectSpaceState.IntersectRay(ray).Count == 0;
	}
}
