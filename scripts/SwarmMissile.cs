using Godot;

// One of many tiny missiles that swarm around a point. That point flies
// straight ahead at a constant speed, and nothing can see, touch or stop it.
// Every machine flies its own missiles. They are in the same places everywhere,
// because their way only depends on the shot.
public partial class SwarmMissile : Bullet
{
	// Every missile flies two circles at the same time, a big one and a small
	// fast one. That never looks like a circle. How big they are:
	private const float MinCircle = 35f;
	private const float MaxCircle = 80f;
	private const float MinLoop = 14f;
	private const float MaxLoop = 36f;

	// And how fast they turn, in radians per second
	private const float MinCircleTurn = 2.5f;
	private const float MaxCircleTurn = 4.5f;
	private const float MinLoopTurn = 5f;
	private const float MaxLoopTurn = 9f;

	// Seconds until the swarm has its full size
	private const float SpreadTime = 0.7f;

	// The last ones explode this much later than the first ones
	private const float LifetimeSpread = 0.4f;

	private Vector2 _start;
	private Vector2 _pointVelocity;
	private float _age;

	private float _circle;
	private float _circleTurn;
	private float _circlePhase;
	private float _loop;
	private float _loopTurn;
	private float _loopPhase;

	// With Fast start, and how it flies once it has seen somebody
	private const float QuickSwarm = 1.5f;
	private const float HuntSpeed = 300f;
	private const float HuntTurn = 5f;

	private bool _isHunting;

	// Which one of the shot it is. Called before it enters the tree.
	public int Index { get; set; }

	public override void _Ready()
	{
		base._Ready();

		_start = GlobalPosition;
		_pointVelocity = Vector2.Right.Rotated(GlobalRotation) * Speed *
			(Upgrades.HasFlag(Upgrade.FastStart) ? QuickSwarm : 1f);

		// The shot is sent to everyone, so this is the same everywhere
		var random = new RandomNumberGenerator
		{
			Seed = (ulong)(Mathf.PosMod(GlobalRotation, Mathf.Tau) * 1000f) * 7919ul +
				(ulong)Mathf.Abs(_start.X + _start.Y * 31f) * 131ul +
				(ulong)Index
		};

		_circle = random.RandfRange(MinCircle, MaxCircle);
		_circleTurn = random.RandfRange(MinCircleTurn, MaxCircleTurn) * RandomSide(random);
		_circlePhase = random.RandfRange(0f, Mathf.Tau);
		_loop = random.RandfRange(MinLoop, MaxLoop);
		_loopTurn = random.RandfRange(MinLoopTurn, MaxLoopTurn) * RandomSide(random);
		_loopPhase = random.RandfRange(0f, Mathf.Tau);
		Lifetime += random.RandfRange(0f, LifetimeSpread);
	}

	private static float RandomSide(RandomNumberGenerator random)
	{
		return random.Randf() < 0.5f ? -1f : 1f;
	}

	// Points at its next place and flies exactly as far as that is away
	protected override void Steer(float delta)
	{
		_age += delta;

		// Leaves the swarm for good
		if (_age > SpreadTime && IsInstanceValid(Prey))
			_isHunting = true;

		if (_isHunting)
		{
			Speed = HuntSpeed;

			if (IsInstanceValid(Prey))
				TurnToPrey(HuntTurn, delta);

			return;
		}

		Vector2 way = GetPlace(_age) - GlobalPosition;

		GlobalRotation = way.Angle();
		Speed = way.Length() / delta;
	}

	private Vector2 GetPlace(float age)
	{
		Vector2 around =
			Vector2.FromAngle(_circlePhase + _circleTurn * age) * _circle +
			Vector2.FromAngle(_loopPhase + _loopTurn * age) * _loop;

		return _start +
			_pointVelocity * age +
			around * Mathf.SmoothStep(0f, SpreadTime, age);
	}
}
