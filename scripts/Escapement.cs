using Godot;

// A wheel with four long guns, like the hands of a clock. It shows four lanes, fires along
// them, and then the whole wheel turns by one step, always the same way. The echo is the
// cross from before. Its guns can't follow anybody.
public partial class Escapement : Enemy
{
	private const double Pause = 3.4;
	private const double AimTime = 1.6;
	private const float Step = Mathf.Pi / 6f;

	// Where it stops, so that some of the lanes matter
	private const float StayDistance = 420f;

	private const float LaneLength = 1000f;

	private static readonly Color LaneColor = new(2.3f, 0.45f, 0.3f);
	private static readonly Color FloorColor = new(0.8f, 0.12f, 0.08f);

	private double _nextIn = Pause;
	private bool _isAiming;
	private float? _wanted;

	public override bool DrawsOwnWarning => true;

	// It only fires all of them together
	protected override bool WantsToFire => false;
	public override double? StrikeIn => _isAiming ? Pause : _nextIn;

	protected override void Move(double delta)
	{
		_wanted ??= Rotation;
		_nextIn -= delta;

		if (_isAiming)
		{
			Fly(Vector2.Zero, delta);

			if (_nextIn <= 0.0)
				Fire();

			return;
		}

		TurnToward(Vector2.Up.Rotated(_wanted.Value), delta);

		if (Target == null)
			return;

		Vector2 away = Target.GlobalPosition.DirectionTo(GlobalPosition);
		FlyToward(Run.Encounter.KeepInside(Target.GlobalPosition + away * StayDistance), delta);

		if (_nextIn > 0.0 || IsQuiet || TargetDistance > FireRange ||
			Mathf.Abs(Mathf.AngleDifference(Rotation, _wanted.Value)) > 0.01f ||
			!Run.Encounter.Director.MayAttack(this))
		{
			return;
		}

		_isAiming = true;
		_nextIn = AimTime;
		Warn(AimTime);
	}

	private void Fire()
	{
		_isAiming = false;
		_nextIn = Pause * PauseFactor;
		_wanted += Step;

		for (int i = 0; i < Mounts.Count; i++)
			Run.FireGun(Id, Mounts, i);
	}

	// What it wanted to fire is lost, but the wheel turns on
	public override void Stun(double seconds)
	{
		if (_isAiming)
		{
			_isAiming = false;
			_nextIn = Pause;
			_wanted += Step;
			Warn(0.0);
		}

		base.Stun(seconds);
	}

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		if (WarningLeft <= 0.0)
			return;

		float part = 1f - (float)(WarningLeft / AimTime);

		foreach (GunMountScript mount in Mounts)
		{
			Vector2 from = ToLocal(mount.Gun.MuzzlePosition);
			Vector2 ahead = Vector2.Up.Rotated(mount.GlobalRotation - GlobalRotation);

			DrawLine(from, from + ahead * LaneLength, new Color(FloorColor, 0.12f), 26f);
			DrawLine(from, from + ahead * LaneLength, new Color(LaneColor, 0.2f + 0.6f * part), 1.5f + 2.5f * part);
		}
	}
}
