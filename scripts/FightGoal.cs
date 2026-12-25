using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// The bonus goal of a fight. The host watches it, and tells the others as soon as
// it can't be reached any more.
public class FightGoal
{
	private const double FastSeconds = 100.0;
	private const float LowHull = 0.5f;
	private const float HealthyPercent = 80f;

	private readonly Run _run;
	private readonly CombatEncounter _encounter;

	// Player ID -> part of the hull at the start
	private Dictionary<long, float> _hulls;
	private double _time;

	public BonusGoal Kind { get; }
	public bool IsLost { get; private set; }

	public FightGoal(Run run, CombatEncounter encounter, BonusGoal kind)
	{
		_run = run;
		_encounter = encounter;
		Kind = kind;
	}

	public static string Describe(BonusGoal kind)
	{
		return kind switch
		{
			BonusGoal.NobodyHurt => "Nobody loses any hull",
			BonusGoal.NobodyLow => "Nobody falls below half of their hull",
			BonusGoal.Fast => Words.T($"Win within {FastSeconds:0} seconds"),
			BonusGoal.AllFreighters => "No freighter escapes",
			BonusGoal.AllCrates => "Get every crate",
			BonusGoal.HealthyShip => Words.T($"What you protect keeps {HealthyPercent:0}% of its hull"),
			_ => ""
		};
	}

	public static int GetCredits(BonusGoal kind)
	{
		return kind switch
		{
			BonusGoal.None => 0,
			BonusGoal.NobodyLow => 50,
			BonusGoal.Fast or BonusGoal.HealthyShip => 75,
			_ => 100
		};
	}

	// Host only, every tick
	public void Tick(double delta)
	{
		if (Kind == BonusGoal.None || IsLost)
			return;

		_time += delta;
		_hulls ??= _run.Ships.ToDictionary(
			ship => ship.OwnerId,
			ship => _run.GetHullShare(ship.OwnerId)
		);

		// Who was hurt before doesn't have to get better
		bool isLost = Kind switch
		{
			BonusGoal.NobodyHurt => _hulls.Any(pair =>
				_run.GetHullShare(pair.Key) < pair.Value - 0.001f),
			BonusGoal.NobodyLow => _hulls.Any(pair =>
				_run.GetHullShare(pair.Key) < Math.Min(LowHull, pair.Value - 0.05f)),
			BonusGoal.Fast => _time > FastSeconds,
			_ => false
		};

		if (!isLost)
			return;

		IsLost = true;
		_run.SendTwist(TwistView.GoalLost, Vector2.Zero, 0f, 0f);
	}

	// Host only, when the fight is won. Some can only be known then.
	public void Finish()
	{
		IsLost |= Kind switch
		{
			BonusGoal.AllFreighters or BonusGoal.AllCrates =>
				_encounter.Progress < _encounter.ProgressMax,
			BonusGoal.HealthyShip => _encounter.Progress < HealthyPercent,
			_ => false
		};
	}

	// On every machine, see Run.ShowTwist
	public void ShowLost() => IsLost = true;
}
