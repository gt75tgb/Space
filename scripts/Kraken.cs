using System.Collections.Generic;
using System.Linq;
using Godot;

// The other boss of the second sector. Its arms (see KrakenClaw) hit along a lane, and
// pull one ship at a time to its mouth. Its body can only be hurt when half of the arms
// are gone, or while it eats. Without any arms it goes for the party itself.
public partial class Kraken : Enemy
{
	// From its middle, pointing up: where each arm begins, and where its claw waits. The
	// number of an arm is the Chain of its claw, so four arms are the front and the sides.
	public static readonly Vector2[] Joints =
	{
		new(61f, -151f), new(-61f, -151f), new(115f, -69f), new(-115f, -69f), new(99f, -117f), new(-99f, -117f)
	};

	private static readonly Vector2[] Rests =
	{
		new(170f, -520f), new(-170f, -520f), new(500f, -150f), new(-500f, -150f), new(400f, -390f), new(-400f, -390f)
	};

	private static readonly Vector2 MouthPlace = new(0f, -165f);

	// How many arms there are for one to four players, the same as in the database
	private static readonly int[] ArmCounts = { 4, 5, 6, 6 };

	// How far it stays away, and from where on it hurries to get closer
	private const float KeepDistance = 560f;
	private const float FarDistance = 950f;
	private const float Hurry = 2f;

	// Seconds between two hits. More players and an open body make it faster.
	private const double FirstHit = 5.0;
	private const double HitPause = 5.0;
	private const double OpenHitPause = 3.2;
	private const double PerExtraPlayer = 0.35;
	private const double RetryPause = 0.5;

	// A ship is only caught when nobody was for this long
	private const double CatchPause = 12.0;

	private const double InkPause = 30.0;
	private const float InkRadius = 520f;
	private const float InkTime = 14f;

	// What it does without any arms
	private const double LungePause = 3.5;
	private const double LungeWarning = 2.2;
	private const float LungeLength = 760f;
	private const float LungeSpeed = 620f;
	private const float LungeDamage = 26f;
	private const float LungeWidth = 210f;

	private double _hitIn = FirstHit;
	private double _catchIn;
	private double _inkIn;
	private double _lungeIn = LungePause;
	private float _lungeLeft;
	private Vector2 _lungeWay;
	private bool _hasHit;
	private bool _isOpenForGood;
	private int _nextShip;

	private bool _wasOpen;

	public override float WarningLength => LungeLength;
	public override float WarningWidth => LungeWidth;

	public IEnumerable<KrakenClaw> Claws => Run.Enemies.OfType<KrakenClaw>().Where(claw => claw.IsAlive);

	// Half of its arms are gone, and they don't come back
	public bool HasLostHalf => Claws.Count() * 2 <= ArmCounts[Mathf.Clamp(Run.PlayerCount, 1, ArmCounts.Length) - 1];

	// Whether it can be hurt. Every machine works it out by itself.
	public bool IsOpen => HasLostHalf || Claws.Any(claw => claw.IsHolding && claw.GlobalPosition.DistanceTo(Mouth) < MouthReach);

	public Vector2 Mouth => ToGlobal(MouthPlace);
	public Vector2 Ahead => Vector2.Up.Rotated(GlobalRotation);

	// How close a claw with a ship has to be, so that it counts as eating
	private const float MouthReach = 250f;

	public Vector2 GetRest(int arm) => ToGlobal(Rests[arm] + new Vector2(
		Mathf.Sin((float)Age * 0.7f + arm * 1.9f),
		Mathf.Cos((float)Age * 0.9f + arm * 2.3f)) * 45f);

	public override void _Ready()
	{
		base._Ready();
		GetNode<KrakenArms>("Arms").Setup(this, Run);
	}

	public override void _Process(double delta)
	{
		if (_wasOpen || Run.IsPaused || !HasLostHalf)
			return;

		_wasOpen = true;
		FightSounds.PlayWarning(FightSound.BossPhase);
		MusicPlayer.MakeTense();
	}

	// =========================
	// HOST
	// =========================

	// Whether a claw that has hit a ship may keep it
	public bool MayCatch => _catchIn <= 0.0 && !Claws.Any(claw => claw.IsHolding);

	public bool Holds(Ship ship) => Claws.Any(claw => claw.Victim == ship);

	public void RememberCatch() => _catchIn = CatchPause;

	protected override void Move(double delta)
	{
		_catchIn -= delta;

		if (_lungeLeft > 0f)
		{
			Lunge((float)delta);
			return;
		}

		if (Target == null)
			return;

		TickInk(delta);

		KrakenClaw[] claws = Claws.ToArray();

		if (claws.FirstOrDefault(claw => claw.IsHolding) is { Victim: { } victim })
		{
			// Turns its mouth to what it gets
			Fly(Vector2.Zero, delta);
			TurnToward(victim.GlobalPosition - GlobalPosition, delta);
			return;
		}

		if (claws.Length == 0 && WarningLeft > 0.0)
		{
			Fly(Vector2.Zero, delta);
			_lungeIn -= delta;

			if (_lungeIn <= 0.0)
				StartLunge();

			return;
		}

		Vector2 away = (GlobalPosition - Target.GlobalPosition).Normalized();

		SpeedFactor = TargetDistance > FarDistance ? Hurry : 1f;
		FlyToward(Run.Encounter.KeepInside(Target.GlobalPosition + away * KeepDistance), delta);
		TurnToward(Target.GlobalPosition - GlobalPosition, delta);

		if (claws.Length > 0)
			TickHits(claws, delta);
		else
			TickLunge(delta);
	}

	private void TickHits(KrakenClaw[] claws, double delta)
	{
		_hitIn -= delta;

		if (_hitIn > 0.0)
			return;

		_hitIn = RetryPause;

		Ship[] ships = Run.Ships
			.Where(ship => !ship.IsHidden && Run.Encounter.CanSee(this, ship))
			.OrderBy(ship => ship.OwnerId)
			.ToArray();

		// Everybody in turns, as long as an arm gets there
		for (int i = 0; i < ships.Length; i++)
		{
			Ship ship = ships[(_nextShip + i) % ships.Length];

			// Two at once, one to where it is and one to where it is going. So neither
			// waiting nor flying on helps.
			bool hasHit = TryHit(claws, ship, true);
			hasHit |= TryHit(claws, ship, false);

			if (!hasHit)
				continue;

			_nextShip = (_nextShip + i + 1) % ships.Length;
			_hitIn = (HasLostHalf ? OpenHitPause : HitPause) / (1.0 + PerExtraPlayer * (Run.PlayerCount - 1));
			return;
		}
	}

	private static bool TryHit(KrakenClaw[] claws, Ship ship, bool ahead)
	{
		KrakenClaw claw = claws
			.Where(claw => claw.CanReach(ship, ahead))
			.MinBy(claw => claw.GlobalPosition.DistanceSquaredTo(ship.GlobalPosition));

		claw?.Strike(ship, ahead);
		return claw != null;
	}

	// A cloud that hides everybody who is in there
	private void TickInk(double delta)
	{
		_inkIn -= delta;

		if (_inkIn > 0.0 || !HasLostHalf)
			return;

		if (!_isOpenForGood)
		{
			_isOpenForGood = true;
			Run.Say("The Kraken is hurt, and hides in its ink!", true);
		}

		_inkIn = InkPause;
		Run.SendTwist(TwistView.Ink, GlobalPosition, InkRadius, InkTime);
	}

	private void TickLunge(double delta)
	{
		_lungeIn -= delta;

		if (_lungeIn > 0.0 || TargetDistance > LungeLength)
			return;

		_lungeIn = LungeWarning;
		Warn(LungeWarning);
	}

	private void StartLunge()
	{
		_lungeIn = LungePause;
		_lungeLeft = LungeLength;
		_lungeWay = Ahead;
		_hasHit = false;
	}

	private void Lunge(float delta)
	{
		Vector2 goal = GlobalPosition + _lungeWay * LungeSpeed * delta;

		_lungeLeft -= LungeSpeed * delta;

		// It doesn't go through the edge, or through a ship
		if (Run.Encounter.KeepInside(goal) != goal)
			_lungeLeft = 0f;
		else
			GlobalPosition = goal;

		if (_hasHit)
			return;

		foreach (Ship ship in Run.Ships)
		{
			if (ship.GlobalPosition.DistanceTo(Mouth) > ship.Radius * 0.6f + LungeWidth / 2f)
				continue;

			_hasHit = true;
			_lungeLeft = 0f;
			ShieldBubble.ShowHit(ship, Mouth, LungeDamage);
			ship.TakeDamage(LungeDamage, DamageKind.Kinetic);
			ship.BeDragged(_lungeWay * 120f);
			Run.Flash(Mouth, 130f, KrakenClaw.HitColor, BlastKind.Bump);
			return;
		}
	}
}
