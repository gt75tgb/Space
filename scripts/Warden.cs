using System.Linq;
using Godot;

// Slow and patient as long as its shield tenders live. After that it charges:
// it stops, shows where it is going to fly, and rams everything there. A rock
// in the way stuns it.
public partial class Warden : OrbitingEnemy
{
	private const double ChargePause = 13.0;
	private const double WarningTime = 3.6;
	private const double ChargeTime = 2.36;

	// It doesn't turn any more in the last part of the warning, so that a slow
	// ship can still get out of the way
	private const double LockTime = 2.0;

	private const double CrashStun = 3.0;
	private const double AfterHit = 0.15;

	private const float ChargeSpeed = 196f;
	private const float ChargeRange = 800f;

	// With this many players it charges twice, and its tenders come back once
	private const int PlayersForTwoCharges = 3;
	private const int PlayersForReturn = 4;
	private const float ReturnBelow = 0.5f;
	private const int ReturningTenders = 2;

	[Export]
	public PackedScene Tender;

	private bool _hasSecondCharge;
	private bool _tendersReturned;

	private double _chargeIn = 3.0;
	private double _warningLeft;
	private double _chargeLeft;

	// All of its attention is on the charge
	protected override bool WantsToFire => _warningLeft <= 0.0 && _chargeLeft <= 0.0;
	public override double? StrikeIn => _chargeIn;
	protected override bool WantsToLaunch => WantsToFire;

	protected override void Move(double delta)
	{
		if (_chargeLeft > 0.0)
		{
			Charge(delta);

			if (_chargeLeft <= 0.0)
				TryChargeAgain();

			return;
		}

		if (Target == null)
			return;

		if (_warningLeft > 0.0)
		{
			_warningLeft -= delta;
			Fly(Vector2.Zero, delta);

			if (_warningLeft > LockTime)
				TurnToward(Target.GlobalPosition - GlobalPosition, delta);

			if (_warningLeft <= 0.0)
				_chargeLeft = ChargeTime;

			return;
		}

		Circle(OrbitDistance, delta);

		if (Run.Enemies.Any(enemy => enemy is ShieldTender))
			return;

		_chargeIn -= delta;

		if (_chargeIn > 0.0 || !MayStrike || TargetDistance > ChargeRange || !IsFacingTarget())
			return;

		_chargeIn = ChargePause;
		_hasSecondCharge = Run.PlayerCount >= PlayersForTwoCharges;
		_warningLeft = WarningTime;
		Warn(WarningTime);
	}

	// At somebody else, if there is anybody else
	private void TryChargeAgain()
	{
		if (!_hasSecondCharge || IsStunned)
			return;

		_hasSecondCharge = false;
		Target = Run.Ships
			.Where(ship => ship != Target && !ship.IsQueuedForDeletion())
			.MinBy(ship => ship.GlobalPosition.DistanceSquaredTo(GlobalPosition)) ?? Target;

		_warningLeft = WarningTime;
		Warn(WarningTime);
	}

	protected override void OnHit()
	{
		if (_tendersReturned ||
			Tender == null ||
			Run.PlayerCount < PlayersForReturn ||
			Hull > MaxHull * ReturnBelow)
		{
			return;
		}

		_tendersReturned = true;

		for (int i = 0; i < ReturningTenders; i++)
		{
			Vector2 side = Vector2.Right.Rotated(Rotation) * (i == 0 ? 260f : -260f);
			Run.SpawnNextTick(Tender, Position + side, Rotation);
		}
	}

	private bool IsFacingTarget()
	{
		Vector2 way = Target.GlobalPosition - GlobalPosition;
		return Mathf.Abs(Vector2.Up.Rotated(Rotation).AngleTo(way)) < 0.3f;
	}

	private void Charge(double delta)
	{
		_chargeLeft -= delta;
		Dash(Vector2.Up.Rotated(Rotation) * ChargeSpeed);

		if (GetSlideCollisionCount() > 0)
		{
			_chargeLeft = 0.0;
			Stun(CrashStun);
			return;
		}

		// One hit is enough, it doesn't push a ship in front of it
		Shape2D shape = GetNode<CollisionShape2D>("CollisionShape2D").Shape;

		if (Nearby.Find(this, shape, GlobalTransform, Layers.Players).Count > 0)
			_chargeLeft = Mathf.Min(_chargeLeft, AfterHit);
	}
}
