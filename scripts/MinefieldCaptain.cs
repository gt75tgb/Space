using Godot;

// Circles along the edge of the safe area and closes it in with mines. Gets
// angry when half of its hull is gone.
public partial class MinefieldCaptain : Enemy
{
	private const float AngryBelow = 0.5f;
	private const float AngrySpeed = 1.5f;
	private const double AngryLaunches = 0.6;

	// Where it flies, as a part of the safe area's radius
	private const float EdgePart = 0.8f;

	// It stays this close to the middle even while the area is still big
	private const float MaxRadius = 850f;

	// How far ahead on the circle it flies, in radians
	private const float LookAhead = 0.45f;

	// With this many players it drops two mines at once, and a deputy comes
	// when it gets angry
	private const int PlayersForTwoMines = 3;
	private const int PlayersForDeputy = 4;

	// Null on the deputy itself
	[Export]
	public PackedScene Deputy;

	private bool _isAngry;
	private float _side = 1f;

	public override void _Ready()
	{
		base._Ready();

		if (IsLeader && Run.PlayerCount >= PlayersForTwoMines)
			LaunchCount = 2;
	}

	protected override void Move(double delta)
	{
		float radius = Mathf.Min(Run.Encounter.Progress * EdgePart, MaxRadius);
		float angle = GlobalPosition.Angle() + LookAhead * _side;

		FlyToward(Vector2.FromAngle(angle) * radius, delta);
		TurnToward(Velocity, delta);
	}

	protected override void OnHit()
	{
		if (_isAngry || Hull > MaxHull * AngryBelow)
			return;

		_isAngry = true;
		SpeedFactor = AngrySpeed;
		LaunchInterval *= AngryLaunches;

		// Comes back the way its mines already are
		_side = -_side;
		Warn(1.0);

		// On the other side of the safe area
		if (Deputy != null && Run.PlayerCount >= PlayersForDeputy)
			Run.SpawnNextTick(Deputy, -Position, Rotation + Mathf.Pi);
	}
}
