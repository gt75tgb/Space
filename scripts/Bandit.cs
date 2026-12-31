using Godot;

// A raider with a small copy of the Laser. Circles around its target and burns it for a
// few seconds. The beam starts weak, so the end of it is the worst.
public partial class Bandit : OrbitingEnemy
{
	private const double WarnTime = 0.6;
	private const double BurnTime = 4.0;
	private const double RestTime = 5.0;

	// It flies further around something big, or it would be in its way all the time
	private const float SizePart = 0.4f;

	private static readonly Color LineColor = new(1.7f, 0.2f, 0.15f, 0.5f);

	// Host only
	private double _warnLeft;
	private double _burnLeft;
	private double _restLeft;

	public override bool DrawsOwnWarning => true;

	// It has asked for its turn before the warning, and burns longer than one lasts
	public override bool TakesTurns => _warnLeft <= 0.0 && _burnLeft <= 0.0 && base.TakesTurns;

	protected override bool WantsToFire => _burnLeft > 0.0;
	public override double? StrikeIn => _warnLeft > 0.0 || _burnLeft > 0.0 ? RestTime : _restLeft;

	public override void _Ready()
	{
		base._Ready();

		foreach (GunMountScript mount in Mounts)
			mount.Gun.Kind = DamageKind.Energy;

		// Not all of them at the same time
		_restLeft = 1.0 + Mathf.PosMod(Id, 4);
	}

	public override void _Process(double delta) => QueueRedraw();

	protected override void Move(double delta)
	{
		if (Target != null)
			Circle(OrbitDistance + (Target is Enemy enemy ? enemy.Size * SizePart : 0f), delta);

		if (_warnLeft > 0.0)
		{
			_warnLeft -= delta;

			if (_warnLeft <= 0.0)
				_burnLeft = BurnTime;
		}
		else if (_burnLeft > 0.0)
		{
			_burnLeft -= delta;

			if (_burnLeft <= 0.0)
				_restLeft = RestTime * PauseFactor;
		}
		else
		{
			_restLeft -= delta;

			if (_restLeft <= 0.0 && CanBurn())
			{
				_warnLeft = WarnTime;
				Warn(WarnTime);
			}
		}
	}

	private bool CanBurn()
	{
		return Target != null &&
			!IsQuiet &&
			TargetDistance < FireRange &&
			Run.Encounter.CanSee(this, Target) &&
			Run.Encounter.Director.MayAttack(this);
	}

	// Nothing tells its beam to stop while it is stunned
	public override void Stun(double seconds)
	{
		base.Stun(seconds);

		foreach (GunMountScript mount in Mounts)
			mount.Gun.TryFire(false, 0.0);

		_warnLeft = 0.0;
		_burnLeft = 0.0;
		_restLeft = RestTime;
	}

	// A thin line where the beam is going to be
	public override void _Draw()
	{
		if (WarningLeft <= 0.0 || !IsAlive)
			return;

		foreach (GunMountScript mount in Mounts)
		{
			Vector2 from = mount.Gun.MuzzlePosition;
			Vector2 to = from + Vector2.Right.Rotated(mount.Gun.FireRotation) * FireRange;

			DrawLine(ToLocal(from), ToLocal(to), LineColor, 1.5f, true);
		}
	}
}
