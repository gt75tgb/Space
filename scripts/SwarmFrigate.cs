using Godot;

// Slow, and keeps its distance. Shows a fan in front of it, and then throws out five
// pairs of tiny missiles to its left and right, which curve forward and fill the fan.
public partial class SwarmFrigate : Enemy
{
	private const double WarnTime = 1.0;

	private const int Pairs = 5;
	private const double PairPause = 0.13;

	// From straight ahead, in radians: which way the first and the last pair are thrown,
	// and where they fly after the curve. The last ones cross the middle, or it would be
	// the safest place.
	private const float FirstThrow = 1.75f;
	private const float LastThrow = 1.1f;
	private const float WidestPath = 0.5f;
	private const float ClosestPath = -0.26f;

	// The tubes, from its middle
	private static readonly Vector2 FirstTube = new(29f, -6f);
	private const float TubeGap = 8f;

	// How far the fan is drawn
	private const float FanLength = 430f;

	private static readonly Color FanColor = new(1f, 0.32f, 0.2f);

	[Export]
	public float StayDistance = 620f;

	// Host only
	private double _launchIn;
	private int _pairsLeft;

	public override bool DrawsOwnWarning => true;

	// It launches by itself, and the timer only says when it is ready
	protected override bool WantsToLaunch => false;

	private bool IsBusy => _pairsLeft > 0;

	protected override void Move(double delta)
	{
		if (IsBusy)
			LaunchPairs(delta);

		if (Target == null)
			return;

		Vector2 away = (GlobalPosition - Target.GlobalPosition).Normalized();

		SpeedFactor = IsBusy ? 0.4f : 1f;
		FlyToFight(Run.Encounter.KeepInside(Target.GlobalPosition + away * StayDistance), delta);

		// The fan stays where it was shown
		if (IsBusy)
			return;

		TurnToward(-away, delta);

		float off = Mathf.Abs(Mathf.AngleDifference(Rotation, (-away).Angle() + Mathf.Pi / 2f));

		if (LaunchIn > 0.0 || IsQuiet || off > 0.3f || TargetDistance > FireRange ||
			!Run.Encounter.CanSee(this, Target) || !Run.Encounter.Director.MayAttack(this))
		{
			return;
		}

		LaunchIn = LaunchInterval;
		_launchIn = WarnTime;
		_pairsLeft = Pairs;
		Warn(WarnTime);
	}

	private void LaunchPairs(double delta)
	{
		_launchIn -= delta;

		if (_launchIn > 0.0)
			return;

		int pair = Pairs - _pairsLeft;
		float part = pair / (Pairs - 1f);
		float thrown = Mathf.Lerp(FirstThrow, LastThrow, part);
		float path = Mathf.Lerp(WidestPath, ClosestPath, part);
		Vector2 tube = FirstTube + Vector2.Down * TubeGap * pair;

		foreach (float side in new[] { -1f, 1f })
		{
			var missile = (FlareMissile)Run.SpawnEnemy(
				Launches, ToGlobal(tube * new Vector2(side, 1f)), Rotation + thrown * side);

			HandOver(missile);
			missile.Heading = Rotation + path * side;
		}

		_pairsLeft--;
		_launchIn = PairPause;
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	// The fan, brighter the sooner they come
	public override void _Draw()
	{
		if (WarningLeft <= 0.0)
			return;

		float strength = 1f - (float)(WarningLeft / WarnTime);
		float start = -Mathf.Pi / 2f - WidestPath;
		float end = -Mathf.Pi / 2f + WidestPath;

		DrawArc(Vector2.Zero, FanLength, start, end, 24, new Color(FanColor, 0.12f + 0.3f * strength), 2f);

		foreach (float angle in new[] { start, end })
		{
			Vector2 way = Vector2.FromAngle(angle);
			DrawLine(way * Size, way * FanLength, new Color(FanColor, 0.12f + 0.3f * strength), 2f);
		}

		// Every tube glows before it opens
		for (int i = 0; i < Pairs; i++)
		{
			Vector2 tube = FirstTube + Vector2.Down * TubeGap * i;

			DrawCircle(tube, 2f + 2f * strength, new Color(3f, 1.2f, 0.6f, strength));
			DrawCircle(tube * new Vector2(-1f, 1f), 2f + 2f * strength, new Color(3f, 1.2f, 0.6f, strength));
		}
	}
}
