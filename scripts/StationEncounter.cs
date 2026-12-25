using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// A station is under fire from Trebuchets, and it is over when all of them are destroyed
// or the station is. Every squad guards one Trebuchet: it stays there until ships come
// close or shoot at it. Only the Trebuchets and a few Bandits attack the station. The
// reward depends on what is left of it. Progress is its hull in percent, and ProgressMax
// how many Trebuchets are left.
public partial class StationEncounter : CombatEncounter
{
	private const float SafeShare = 0.5f;
	private const float LostShare = 0.25f;

	// Ships this close to a Trebuchet or to one of its guards wake all of them up
	private const float SiegeSight = 1100f;
	private const float GuardSight = 800f;

	// Seconds until they go back after they have seen the last ship
	private const double AlarmTime = 8.0;

	// Where they fly around their Trebuchet, and how fast in radians per second
	private const float ClosestPost = 210f;
	private const float PostStep = 55f;
	private const int Rings = 3;
	private const float PostSpeed = 0.1f;

	// Where a squad starts, from its Trebuchet toward the station
	private const float SquadDistance = 230f;

	// Nothing that explodes is placed this close to the station
	private const float StationRoom = 430f;

	private static readonly (float Share, string Text)[] Calls =
	{
		(75f, "Station: we are taking heavy fire!"),
		(50f, "Station: half of our hull is gone!"),
		(25f, "Station: we can't take much more!")
	};

	private class Guard
	{
		// Null when it has nothing left to guard
		public Trebuchet Siege;
		public int Number;
		public float Life;
	}

	private class Alarm
	{
		public double TimeLeft;
		public float Life;
	}

	private readonly Dictionary<Enemy, Guard> _guards = new();
	private readonly Dictionary<Trebuchet, Alarm> _alarms = new();

	private Station _station;
	private bool _isLost;
	private bool _hasStarted;
	private bool _hasLostSiege;
	private int _nextCall;

	// Whose guards are placed right now
	private Trebuchet _placingFor;

	public override float RewardShare =>
		_isLost ? LostShare : SafeShare + (1f - SafeShare) * Progress / 100f;

	public override bool IsSmallReward => _isLost;

	public override string ResultText => _isLost ? "The station was destroyed" : "The station is safe!";

	public override bool IsWon => _isLost || (_hasStarted && ProgressMax <= 0f);

	public override bool LeftoversEscape => true;

	public override void _Ready()
	{
		base._Ready();
		Progress = 100f;
	}

	private IEnumerable<Trebuchet> Sieges =>
		Run.Enemies.OfType<Trebuchet>().Where(siege => siege.IsAlive);

	// =========================
	// WHO COMES WHERE
	// =========================

	// Next to the Trebuchet with the weakest guards
	public override (Vector2 Position, float Rotation)? PickSquadPlace(PlannedWave wave)
	{
		_placingFor = PickSiege();

		if (_placingFor == null)
			return null;

		Vector2 way = _placingFor.Position.DirectionTo(Vector2.Zero);
		return (_placingFor.Position + way * SquadDistance, way.Angle() + Mathf.Pi / 2f);
	}

	private Trebuchet PickSiege()
	{
		return Sieges.MinBy(siege => _guards
			.Where(pair => pair.Value.Siege == siege)
			.Sum(pair => pair.Key.Cost));
	}

	protected override bool MayPlaceThing(Vector2 place) => place.Length() > StationRoom;

	// The next Trebuchet also comes as soon as one of the others is gone
	protected override bool IsTimeFor(PlannedWave wave)
	{
		return base.IsTimeFor(wave) || (_hasLostSiege && wave.IsFixed);
	}

	protected override void OnEnemyArrived(Enemy enemy)
	{
		switch (enemy)
		{
			case Station station:
				_station = station;
				return;

			case Trebuchet siege:
				Welcome(siege);
				return;

			// Those that belong to the fight itself have come for the station
			case Bandit when _placingFor == null:
				return;
		}

		AddGuard(enemy, _placingFor ?? PickSiege());
	}

	private void AddGuard(Enemy enemy, Trebuchet siege)
	{
		_guards[enemy] = new Guard { Siege = siege, Number = _guards.Count, Life = GetLife(enemy) };
	}

	// One that comes later gets the guards that have lost theirs
	private void Welcome(Trebuchet siege)
	{
		_alarms[siege] = new Alarm { Life = GetLife(siege) };

		if (!_hasStarted)
			return;

		// One for each that is lost, and the others wait for their time
		_hasLostSiege = false;

		foreach (Guard guard in _guards.Values.Where(guard => guard.Siege == null))
			guard.Siege = siege;

		Run.Say($"Another Trebuchet, {Radio.GetDirection(Vector2.Zero, siege.Position)} of the station", true);
	}

	public override void OnEnemyDestroyed(Enemy enemy)
	{
		_guards.Remove(enemy);

		if (enemy is Station)
		{
			_isLost = true;
			Progress = 0f;
		}

		if (enemy is not Trebuchet siege)
			return;

		_hasLostSiege = true;
		_alarms.Remove(siege);

		foreach (Guard guard in _guards.Values.Where(guard => guard.Siege == siege))
			guard.Siege = null;
	}

	// =========================
	// THE GUARDS
	// =========================

	// Guards leave the station alone, and don't see ships that are far away
	public override bool MayTarget(Enemy enemy, Node2D target)
	{
		if (!_guards.TryGetValue(enemy, out Guard guard))
			return true;

		return target is not Station && (guard.Siege == null || IsAlarmed(guard.Siege));
	}

	private bool IsAlarmed(Trebuchet siege) => _alarms.TryGetValue(siege, out Alarm alarm) && alarm.TimeLeft > 0.0;

	private static float GetLife(Enemy enemy) => enemy.Hull + enemy.Armor;

	private bool IsShipClose(Vector2 place, float distance)
	{
		return Run.Ships.Any(ship => !ship.IsHidden && ship.Position.DistanceTo(place) < distance);
	}

	private void TickGuards(double delta)
	{
		foreach (var (siege, alarm) in _alarms)
		{
			float life = GetLife(siege);

			alarm.TimeLeft -= delta;

			if (life < alarm.Life || IsShipClose(siege.Position, SiegeSight))
				alarm.TimeLeft = AlarmTime;

			alarm.Life = life;
		}

		foreach (var (enemy, guard) in _guards)
		{
			float life = GetLife(enemy);

			if (guard.Siege != null && (life < guard.Life || IsShipClose(enemy.Position, GuardSight)))
				_alarms[guard.Siege].TimeLeft = AlarmTime;

			guard.Life = life;
		}

		foreach (var (enemy, guard) in _guards)
			enemy.Refuge = guard.Siege == null || IsAlarmed(guard.Siege) ? null : GetPost(guard);
	}

	// They fly slowly around it, in three rings and far from each other
	private Vector2 GetPost(Guard guard)
	{
		float angle = guard.Number * 2.4f + (float)Run.Time * PostSpeed;
		float distance = ClosestPost + guard.Number % Rings * PostStep;

		return KeepInside(guard.Siege.Position + Vector2.FromAngle(angle) * distance);
	}

	// =========================
	// THE STATION
	// =========================

	public override void Tick(double delta)
	{
		_placingFor = null;
		_hasStarted = true;
		base.Tick(delta);

		// Some escape, and those never count as destroyed
		foreach (Enemy gone in _guards.Keys.Where(enemy => !IsInstanceValid(enemy)).ToArray())
			_guards.Remove(gone);

		TickGuards(delta);
		ProgressMax = CountTargets();

		if (_isLost || !IsInstanceValid(_station))
			return;

		Progress = 100f * _station.Hull / _station.MaxHull;

		if (_nextCall < Calls.Length && Progress <= Calls[_nextCall].Share)
		{
			Run.Say(Calls[_nextCall].Text, true);
			_nextCall++;
		}
	}

	public override string GetStatus()
	{
		// Nothing has been counted before the fight starts
		string left = ProgressMax > 0f ? Words.T($", {ProgressMax:0} left") : "";
		return Words.T($"{base.GetStatus()} (station {Mathf.CeilToInt(Progress)}%{left})");
	}
}
