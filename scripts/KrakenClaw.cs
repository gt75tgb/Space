using Godot;

// The end of an arm of the Kraken, and the only part of it that can be hit. The number of
// the arm is its Chain. While it holds a ship, Holding is added to that, so that everybody
// knows it.
public partial class KrakenClaw : Enemy
{
	private enum Mode
	{
		Rest,
		Raise,
		Aim,
		Strike,
		Lie,
		Pull
	}

	private const int Holding = 100;

	// How fast it moves around, when it hits, and with a ship
	private const float RestSpeed = 260f;
	private const float StrikeSpeed = 1100f;
	private const float PullSpeed = 250f;

	// It pulls back, and then the lane shows where it is going to hit
	private const double RaiseTime = 0.9;
	private const float RaiseSpeed = 110f;
	private const double AimTime = 3.0;
	private const double LieTime = 3.0;
	private const float RaiseTurn = 3.5f;

	private const float Length = 780f;
	private const float Width = 92f;
	private const float Closest = 160f;

	private const float HitDamage = 22f;

	// Every bite at the mouth, how often, and for how long. Few big ones, because a shield
	// stops small ones completely.
	private const float BiteDamage = 14f;
	private const double BitePause = 1.25;
	private const double EatTime = 6.0;

	// It never pulls for longer than this
	private const double MostPull = 7.0;

	// This much damage makes it let go
	private const float LetsGoAfter = 60f;

	// How long a ship is, in the part of its radius that counts
	private const float ShipPart = 0.55f;

	// A ship that moves further than this in one tick has jumped away
	private const float JumpedAway = 90f;

	public static readonly Color HitColor = new(2.2f, 0.8f, 0.5f);

	private Mode _mode;
	private double _left;
	private float _strikeLeft;
	private Vector2 _way;
	private Ship _aimsAt;
	private bool _aimsAhead;
	private double _eatsFor;
	private double _biteIn;
	private float _lifeAtCatch;
	private Vector2 _lastPlace;

	public int Arm => Chain % Holding;
	public bool IsHolding => Chain >= Holding;

	// Host only. The ship that it holds.
	public Ship Victim { get; private set; }

	public override bool TakesTurns => false;
	protected override bool AvoidsShips => false;
	protected override bool AvoidsObstacles => false;
	public override float WarningLength => Length;
	public override float WarningWidth => Width;

	private Vector2 Ahead => Vector2.Up.Rotated(GlobalRotation);

	// All of them together, until it is open
	public override bool Protects(Enemy other) => base.Protects(other) && other is Kraken { IsOpen: false };

	public override void _Ready()
	{
		base._Ready();

		// Shots hit it, and ships fly under it. Otherwise every hit would also be a collision.
		CollisionLayer = Layers.EnemyShields;
	}

	private Kraken _body;
	private Kraken Body => IsInstanceValid(_body) ? _body : _body = FindBody();

	private Kraken FindBody()
	{
		foreach (Enemy enemy in Run.Enemies)
		{
			if (enemy is Kraken kraken)
				return kraken;
		}

		return null;
	}

	// =========================
	// HOST
	// =========================

	// Ahead is where the ship is going to be when it doesn't change its course
	public bool CanReach(Ship ship, bool ahead)
	{
		float distance = GlobalPosition.DistanceTo(GetGoal(ship, ahead));
		return _mode == Mode.Rest && distance > Closest && distance < Length - 60f;
	}

	public void Strike(Ship ship, bool ahead)
	{
		_mode = Mode.Raise;
		_left = RaiseTime;
		_aimsAt = ship;
		_aimsAhead = ahead;
	}

	private static Vector2 GetGoal(Ship ship, bool ahead)
	{
		return ship.GlobalPosition + (ahead ? ship.LinearVelocity * (float)AimTime : Vector2.Zero);
	}

	protected override void Move(double delta)
	{
		if (Body is not { } body)
			return;

		_left -= delta;

		switch (_mode)
		{
			case Mode.Raise:
				Raise(delta);
				break;

			case Mode.Aim:
				Velocity = Vector2.Zero;

				if (_left <= 0.0)
				{
					_mode = Mode.Strike;
					_strikeLeft = Length;
					_way = Ahead;
				}

				break;

			case Mode.Strike:
				Hit((float)delta);
				break;

			case Mode.Lie:
				Velocity = Vector2.Zero;

				if (_left <= 0.0)
					_mode = Mode.Rest;

				break;

			case Mode.Pull:
				Pull(body, delta);
				break;

			default:
				GoTo(body.GetRest(Arm), RestSpeed, delta);
				Turn(GlobalPosition - body.ToGlobal(Kraken.Joints[Arm]), 1.6f, delta);
				break;
		}
	}

	private void GoTo(Vector2 goal, float speed, double delta)
	{
		Vector2 way = goal - GlobalPosition;

		Velocity = Velocity.Lerp((way * 2f).LimitLength(speed), 1f - Mathf.Exp(-6f * (float)delta));
		GlobalPosition += Velocity * SlowFactor * (float)delta;
	}

	private void Turn(Vector2 direction, float speed, double delta)
	{
		Rotation = Mathf.RotateToward(Rotation, direction.Angle() + Mathf.Pi / 2f, speed * (float)delta);
	}

	private void Raise(double delta)
	{
		// Somebody who is held can't get out of the way
		if (!IsInstanceValid(_aimsAt) || _aimsAt.IsQueuedForDeletion() || Body.Holds(_aimsAt))
		{
			_mode = Mode.Rest;
			return;
		}

		Vector2 way = GetGoal(_aimsAt, _aimsAhead) - GlobalPosition;

		Turn(way, RaiseTurn, delta);
		GoTo(GlobalPosition - way.Normalized() * 80f, RaiseSpeed, delta);

		// The lane never moves once it is there
		if (_left > 0.0 || Mathf.Abs(Ahead.AngleTo(way)) > 0.03f)
			return;

		_mode = Mode.Aim;
		_left = AimTime;
		Warn(AimTime);
	}

	private void Hit(float delta)
	{
		float step = Mathf.Min(StrikeSpeed * delta, _strikeLeft);

		GlobalPosition += _way * step;
		Velocity = _way * StrikeSpeed;
		_strikeLeft -= step;

		foreach (Ship ship in Run.Ships)
		{
			if (Body.Holds(ship) ||
				ship.GlobalPosition.DistanceTo(GlobalPosition) > ship.Radius * ShipPart + Width / 2f)
			{
				continue;
			}

			ShieldBubble.ShowHit(ship, GlobalPosition, HitDamage);
			ship.TakeDamage(HitDamage, DamageKind.Kinetic);
			Run.Flash(GlobalPosition, 90f, HitColor, BlastKind.Bump);

			if (Body.MayCatch)
				Catch(ship);
			else
				LetGo();

			return;
		}

		if (_strikeLeft > 0f)
			return;

		// Nobody was there, and now it lies still
		_mode = Mode.Lie;
		_left = LieTime;
		Run.Flash(GlobalPosition, 70f, HitColor, BlastKind.Bump);
	}

	private void Catch(Ship ship)
	{
		_mode = Mode.Pull;
		_left = MostPull;
		_eatsFor = 0.0;
		_biteIn = 0.0;
		_lifeAtCatch = Hull + Armor;
		_lastPlace = ship.GlobalPosition;
		Victim = ship;
		Body.RememberCatch();
		Run.SendChain(this, Arm + Holding);
		Run.Say("The Kraken has caught a ship. Shoot the claw!", true);
	}

	private void LetGo()
	{
		_mode = Mode.Rest;
		Victim = null;

		if (IsHolding)
			Run.SendChain(this, Arm);
	}

	public override void LoseShip(Ship ship)
	{
		if (Victim == ship)
			LetGo();
	}

	private void Pull(Kraken body, double delta)
	{
		if (!IsInstanceValid(Victim) ||
			Victim.IsQueuedForDeletion() ||
			Victim.GlobalPosition.DistanceTo(_lastPlace) > JumpedAway ||
			_lifeAtCatch - Hull - Armor >= LetsGoAfter ||
			_eatsFor >= EatTime ||
			(_left <= 0.0 && _eatsFor <= 0.0))
		{
			LetGo();
			return;
		}

		Vector2 goal = body.Mouth + body.Ahead * (Victim.Radius * 0.8f + 60f);
		Vector2 way = goal - Victim.GlobalPosition;

		Victim.BeDragged((way * 2.5f).LimitLength(PullSpeed));
		_lastPlace = Victim.GlobalPosition;

		// On the side of the ship that points at the mouth
		Vector2 toMouth = (body.Mouth - Victim.GlobalPosition).Normalized();

		GlobalPosition = Victim.GlobalPosition + toMouth * (Victim.Radius * ShipPart + 25f);
		Velocity = Vector2.Zero;
		Rotation = (-toMouth).Angle() + Mathf.Pi / 2f;

		if (way.Length() > 70f)
			return;

		_eatsFor += delta;
		_biteIn -= delta;

		if (_biteIn > 0.0)
			return;

		_biteIn = BitePause;
		ShieldBubble.ShowHit(Victim, body.Mouth, BiteDamage);
		Victim.TakeDamage(BiteDamage, DamageKind.Kinetic);
		Run.Flash(body.Mouth + body.Ahead * 30f, 60f, HitColor, BlastKind.Bump);
	}

	public override void Stun(double seconds)
	{
		LetGo();
		base.Stun(seconds);
	}
}
