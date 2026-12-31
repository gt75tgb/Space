using System.Collections.Generic;
using System.Linq;
using Godot;

// Fast and never still. Drones spread out around a ship, and then one after
// the other dives past it while it fires.
public partial class Drone : Enemy
{
	private const float DiveSpeed = 1.5f;

	// Seconds between two dives of the same drone, and how long one can take
	private const double MinDivePause = 3.5;
	private const double MaxDivePause = 7.0;
	private const double MaxDiveTime = 6.0;

	// How far from the middle of the ship it flies past
	private const float PassDistance = 280f;

	// How far ahead on the circle it flies, in radians
	private const float LookAhead = 0.6f;

	// How many dive at once: one, and one more for every few drones
	private const int DronesPerExtraDive = 4;

	// Radians per second: away from other drones, and always a bit around
	private const float SpreadSpeed = 1.1f;
	private const float DriftSpeed = 0.15f;

	// While it circles it only fires during the first part of every round
	private const double FireRound = 2.6;
	private const double FireTime = 1.0;

	[Export]
	public float CircleDistance = 400f;

	// Its place around the ship
	private float? _angle;
	private double _diveIn = GD.RandRange(1.5, MaxDivePause);
	private double _diveTime;
	private bool _hasPassed;

	// Which way the dive goes, and to which side of the ship. Null without one.
	private Vector2? _diveWay;
	private Vector2 _diveSide;

	private bool IsDiving => _diveWay != null;

	public override bool IsCrushed => true;

	// A swarm around a ship must not make flying impossible, but a dive is an attack
	public override bool GivesWay => !IsDiving;

	// Drones do that by themselves
	public override bool SpreadsOut => false;

	protected override bool WantsToFire =>
		Pilot != null || IsDiving || Mathf.PosMod(Age + Id * 0.7, FireRound) < FireTime;

	protected override (double Fire, double Pause) FireRhythm => (FireTime, FireRound - FireTime);

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		if (IsDiving)
			Dive(delta);
		else
			Circle(delta);
	}

	private void Circle(double delta)
	{
		Vector2 center = Target.GlobalPosition;
		_angle ??= center.AngleToPoint(GlobalPosition);

		List<Drone> others = Run.Enemies
			.OfType<Drone>()
			.Where(drone => drone != this && drone.Target == Target && !drone.IsDiving)
			.ToList();

		_angle += (GetSpread(others) * SpreadSpeed + DriftSpeed) * (float)delta;

		// Some closer, some further, and all of them swaying in and out
		float distance = CircleDistance +
			Mathf.PosMod(Id, 3) * 70f - 70f +
			50f * Mathf.Sin((float)Age * 1.7f + Id);

		// Around the ship, not through it
		float angle = center.AngleToPoint(GlobalPosition);
		angle += Mathf.Clamp(Mathf.AngleDifference(angle, _angle.Value), -LookAhead, LookAhead);

		FlyToFight(
			Run.Encounter.KeepInside(center + Vector2.FromAngle(angle) * distance),
			delta
		);
		TurnToward(center - GlobalPosition, delta);

		_diveIn -= delta;

		// An invader dives by flying there
		if (Pilot == null && _diveIn <= 0.0 && TargetDistance < CircleDistance * 1.8f && Run.Encounter.CanSee(this, Target))
			TryDive(others.Count + 1);
	}

	// From -1 to 1: which way there is more room between the others
	private float GetSpread(List<Drone> others)
	{
		float wanted = Mathf.Tau / (others.Count + 1);
		float push = 0f;

		foreach (Drone other in others)
		{
			if (other._angle == null)
				continue;

			float gap = Mathf.AngleDifference(other._angle.Value, _angle.Value);

			// Two in exactly the same place go different ways
			float way = gap != 0f ? Mathf.Sign(gap) : Mathf.Sign(Id - other.Id);

			if (Mathf.Abs(gap) < wanted)
				push += way * (1f - Mathf.Abs(gap) / wanted);
		}

		return Mathf.Clamp(push, -1f, 1f);
	}

	private void TryDive(int circling)
	{
		int diving = Run.Enemies.OfType<Drone>()
			.Count(drone => drone.IsDiving && drone.Target == Target);

		// Waits for its turn
		if (diving > circling / DronesPerExtraDive || !Run.Encounter.Director.MayAttack(this))
			return;

		Vector2 way = (Target.GlobalPosition - GlobalPosition).Normalized();

		_diveTime = 0.0;
		_hasPassed = false;
		_diveWay = way;
		_diveSide = way.Orthogonal() * (GD.Randf() < 0.5f ? 1f : -1f);
	}

	// First to a point beside the ship, and then on to the other side
	private void Dive(double delta)
	{
		_diveTime += delta;
		SpeedFactor = DiveSpeed;

		Vector2 goal = Target.GlobalPosition + _diveSide * PassDistance;

		if (_hasPassed)
			goal += _diveWay.Value * CircleDistance;

		Vector2 way = Run.Encounter.KeepInside(goal) - GlobalPosition;
		Fly(way.Normalized() * Speed * DiveSpeed, delta);
		TurnToward(way, delta);

		bool isThere = way.Length() < 80f;

		if (isThere && !_hasPassed)
		{
			_hasPassed = true;
			return;
		}

		if (!isThere && _diveTime < MaxDiveTime)
			return;

		// Takes a new place from where it is now
		SpeedFactor = 1f;
		_diveWay = null;
		_angle = null;
		_diveIn = GD.RandRange(MinDivePause, MaxDivePause) * PauseFactor;
	}
}
