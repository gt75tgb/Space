using Godot;

// Can't be seen, except for a faint wake. Shows itself when it fires torpedoes,
// and for a moment whenever it is hit.
public partial class SilentOne : Enemy
{
	private const double Pause = 6.5;
	private const double AimTime = 1.7;

	// Seconds that it can still be seen after the torpedoes, and after a hit
	private const double ShownAfter = 1.6;
	private const double ShownByHit = 1.3;

	private const float Distance = 720f;
	private const float LookAhead = 0.4f;
	private const float EscapeSpeed = 1.7f;

	private double _pauseLeft = 6.0;
	private double _aimLeft;
	private float _side = 1f;

	// On every machine
	private double _shownLeft = 2.5;
	private float _lastLife = float.MaxValue;

	public override bool TakesTurns => false;
	public override float WarningLength => 820f;
	public override float WarningWidth => 70f;

	protected override bool WantsToFire => false;
	public override double? StrikeIn => _pauseLeft;
	protected override float AttackReach => WarningLength;

	public override bool IsCloaked => _shownLeft <= 0.0 && WarningLeft <= 0.0;

	public override void _Process(double delta)
	{
		_shownLeft -= delta;

		float life = Hull + Armor;

		if (life < _lastLife - 0.01f && _lastLife < float.MaxValue)
			_shownLeft = Mathf.Max(_shownLeft, ShownByHit);

		if (WarningLeft > 0.0)
			_shownLeft = ShownAfter;

		_lastLife = life;
		Visible = !IsCloaked || Run.IsInvaderHere;
	}

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		if (_aimLeft > 0.0)
		{
			_aimLeft -= delta;
			Fly(Vector2.Zero, delta);

			if (_aimLeft > AimTime * 0.4)
				TurnToward(Target.GlobalPosition - GlobalPosition, delta);

			if (_aimLeft <= 0.0)
				Launch();

			return;
		}

		_pauseLeft -= delta;

		// Away from where everybody has just seen it
		SpeedFactor = _pauseLeft > Pause * 0.55 ? EscapeSpeed : 1f;

		Vector2 center = Target.GlobalPosition;
		float angle = center.AngleToPoint(GlobalPosition) + LookAhead * _side;

		FlyToFight(Run.Encounter.KeepInside(center + Vector2.FromAngle(angle) * Distance), delta);
		TurnToward(_pauseLeft < 1.5 ? center - GlobalPosition : Velocity, delta);

		// Torpedoes don't fly through rocks
		if (_pauseLeft > 0.0 || !MayStrike || !Run.Encounter.HasClearView(this, Target.GlobalPosition))
			return;

		_aimLeft = AimTime;
		Warn(AimTime);
	}

	private void Launch()
	{
		int count = 3 + (Run.PlayerCount - 1) / 2;
		Vector2 side = Vector2.Right.Rotated(Rotation) * 60f;

		for (int i = 0; i < count; i++)
			HandOver(Run.SpawnEnemy(Launches, Position + side * (i - (count - 1) / 2f), Rotation));

		_pauseLeft = Pause;
		_side = GD.Randf() < 0.5f ? 1f : -1f;
	}
}
