using System.Collections.Generic;
using System.Linq;
using Godot;

// A huge ship that pulls in everything in front of it. Rocks become armor, but
// something that explodes makes it choke, and then it can be hurt a lot more.
public partial class Harvester : Enemy
{
	private const double BeamTime = 4.5;
	private const double BeamPause = 4.0;
	private const double ChokeTime = 5.0;

	private const float BeamReach = 1000f;

	// Half of the width of the beam, in radians
	private const float BeamAngle = 0.24f;

	// Pixels per second, and for ships pixels per second squared
	private const float RockSpeed = 210f;
	private const float ShipPull = 42f;

	// How close to its mouth something is eaten
	private const float BiteRoom = 45f;
	private const float ShipBite = 22f;
	private const double BitePause = 2.5;

	private const float ArmorPerRock = 45f;
	private const float ChokeDamage = 80f;
	private const float ChokedFactor = 2f;

	private const float KeepDistance = 620f;

	// It brings its own food, and more of it later
	private const int FirstTanks = 3;
	private const double TankPause = 24.0;

	private static readonly Color BeamColor = new(0.5f, 1.7f, 1.1f);
	private static readonly Color ChokeColor = new(2.4f, 1.1f, 0.4f);

	private double _beamIn = 5.0;
	private double _biteIn;
	private double _tankIn = TankPause;
	private double _chokeLeft;

	public override bool TakesTurns => false;
	public override bool DrawsOwnWarning => true;
	public override double? StrikeIn => _beamIn;
	public override float WarningLength => BeamReach;

	private Vector2 Ahead => Vector2.Up.Rotated(Rotation);
	private Vector2 Mouth => GlobalPosition + Ahead * Size;

	protected override bool WantsToFire => WarningLeft <= 0.0 && _chokeLeft <= 0.0;

	protected override void Arrive()
	{
		for (int i = 0; i < FirstTanks; i++)
			Run.Encounter.PlaceThing("fuel_tank");
	}

	protected override void Move(double delta)
	{
		_biteIn -= delta;
		_tankIn -= delta;

		if (_tankIn <= 0.0)
		{
			_tankIn = TankPause;
			Run.Encounter.PlaceThing(GD.Randf() < 0.5f ? "fuel_tank" : "loose_rock");
		}

		if (_chokeLeft > 0.0)
		{
			_chokeLeft -= delta;
			Fly(Vector2.Zero, delta);
			return;
		}

		if (Target == null)
			return;

		Vector2 wanted = (Pilot == null ? PickFood() : null)?.GlobalPosition ?? Target.GlobalPosition;

		TurnToward(wanted - GlobalPosition, delta);

		if (WarningLeft > 0.0)
		{
			Fly(Vector2.Zero, delta);
			Pull((float)delta);
			return;
		}

		Vector2 away = (GlobalPosition - Target.GlobalPosition).Normalized();

		FlyToFight(Run.Encounter.KeepInside(Target.GlobalPosition + away * KeepDistance), delta);
		_beamIn -= delta;

		if (_beamIn > 0.0 || !MayStrike || GlobalPosition.DistanceTo(wanted) > BeamReach || !IsInBeam(wanted))
			return;

		_beamIn = BeamPause;
		Warn(BeamTime);
	}

	// Rocks come first, but only those that are close
	private Enemy PickFood()
	{
		return Run.Enemies
			.Where(enemy => IsFood(enemy) && enemy.GlobalPosition.DistanceTo(GlobalPosition) < BeamReach * 0.8f)
			.MinBy(enemy => enemy.GlobalPosition.DistanceSquaredTo(GlobalPosition));
	}

	private static bool IsFood(Enemy enemy) => enemy.IsAlive && enemy is BreakableRock or FuelTank;

	private bool IsInBeam(Vector2 point)
	{
		Vector2 way = point - GlobalPosition;

		return way.Length() < BeamReach + Size &&
			Mathf.Abs(Ahead.AngleTo(way)) < BeamAngle;
	}

	private void Pull(float delta)
	{
		foreach (Ship ship in Run.Ships.Where(ship => IsInBeam(ship.Position)))
		{
			ship.LoseGrip(0.1);
			ship.LinearVelocity += (Mouth - ship.Position).Normalized() * ShipPull * delta;

			if (_biteIn > 0.0 || ship.Position.DistanceTo(Mouth) > ship.Radius + BiteRoom)
				continue;

			_biteIn = BitePause;
			ship.TakeDamage(ShipBite, DamageKind.Kinetic, AsAttacker);
			ship.LoseGrip(1.0);
			ship.LinearVelocity = Ahead * 60f;
			Run.Flash(Mouth, 110f, ChokeColor, BlastKind.Bump);
		}

		// A copy, because some of them are eaten
		foreach (Enemy enemy in Run.Enemies.Where(CanBePulled).ToArray())
		{
			enemy.Position = enemy.Position.MoveToward(Mouth, RockSpeed * delta);

			if (enemy.Position.DistanceTo(Mouth) < enemy.Size + BiteRoom)
				Eat(enemy);
		}
	}

	private bool CanBePulled(Enemy enemy)
	{
		return (IsFood(enemy) || enemy is Mine or OwnMine or Missile) && IsInBeam(enemy.Position);
	}

	private void Eat(Enemy enemy)
	{
		if (!Run.RemoveEnemy(enemy))
			return;

		if (enemy is BreakableRock)
		{
			Mend(ArmorPerRock);
			Run.Flash(Mouth, 90f, BeamColor, BlastKind.Bump);
			return;
		}

		// A missile is only a small bite
		if (enemy is Missile)
			return;

		_chokeLeft = ChokeTime;
		_beamIn = BeamPause;
		Warn(0.0);
		Run.Say("It is choking! Hit it now", false);
		Run.Flash(Mouth, 260f, ChokeColor);
		TakeDamage(ChokeDamage, DamageKind.Normal, enemy is OwnMine mine ? new Attacker(mine.OwnerId, mine.ItemId) : default, true);
	}

	protected override void Hurt(float damage, DamageKind kind, bool ignoresShields)
	{
		base.Hurt(_chokeLeft > 0.0 ? damage * ChokedFactor : damage, kind, ignoresShields);
	}

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		if (WarningLeft <= 0.0)
			return;

		Vector2 left = Vector2.Up.Rotated(-BeamAngle);
		Vector2 right = Vector2.Up.Rotated(BeamAngle);
		Vector2 start = Vector2.Up * Size * 0.8f;

		DrawColoredPolygon(
			new[] { start, left * BeamReach, right * BeamReach },
			new Color(BeamColor, 0.08f)
		);

		// Rings that move toward it
		float move = Mathf.PosMod((float)WarningLeft * 0.9f, 1f);

		for (int i = 0; i < 6; i++)
		{
			float distance = BeamReach * Mathf.PosMod((i + move) / 6f, 1f);

			if (distance < Size)
				continue;

			DrawArc(
				Vector2.Zero,
				distance,
				-Mathf.Pi / 2f - BeamAngle,
				-Mathf.Pi / 2f + BeamAngle,
				16,
				new Color(BeamColor, 0.5f * (1f - distance / BeamReach) + 0.08f),
				3f
			);
		}
	}
}
