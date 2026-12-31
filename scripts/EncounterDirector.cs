using System.Collections.Generic;
using System.Linq;
using Godot;

// Lets the enemies of a fight work together: who attacks whom, how many attack
// at the same time, and who hides behind whom. Only used on the host.
public class EncounterDirector
{
	// How many attack at once, for one to four players
	private static readonly int[] TurnsAtOnce = { 4, 8, 11, 14 };

	// How much more that is at the end of a run, see Sectors.GetAggression
	private const float MoreTurnsLater = 0.4f;

	// And on top of that after the first boss, see Sectors.GetLateness
	private const float MoreTurnsLate = 0.3f;

	// Seconds that a turn takes, and until the same enemy can have another
	public const double TurnTime = 2.6;
	private const double TurnPause = 1.0;
	private const double LateTurnPause = 0.35;

	// A decoy works on enemies this close
	private const float DecoyRange = 1000f;

	// A target counts as this much further away for every point of threat that
	// already attacks it. That spreads enemies over the whole party.
	private const float DistancePerThreat = 220f;

	// Changing the target needs a good reason
	private const float LoyaltyDistance = 400f;

	// How far behind a tank others stay
	private const float ShelterDistance = 190f;

	private readonly Run _run;

	// Seconds left of every turn and of every pause after one
	private readonly Dictionary<Enemy, double> _turns = new();
	private readonly Dictionary<Enemy, double> _pauses = new();

	public EncounterDirector(Run run)
	{
		_run = run;
	}

	// After every turn
	public double Pause => Mathf.Lerp(TurnPause, LateTurnPause, Sectors.GetAggression(_run.Hardness));

	// How long an invader keeps a turn after they let go of the trigger
	private const double InvaderTurn = 0.4;

	public void Tick(double delta)
	{
		foreach (Enemy enemy in CountDown(_turns, delta))
			_pauses[enemy] = Pause;

		CountDown(_pauses, delta);
	}

	// Returns the ones that are over and takes them out.
	private static List<Enemy> CountDown(Dictionary<Enemy, double> times, double delta)
	{
		var over = new List<Enemy>();

		foreach (Enemy enemy in times.Keys.ToArray())
		{
			times[enemy] -= delta;

			if (GodotObject.IsInstanceValid(enemy) && enemy.IsAlive && times[enemy] > 0.0)
				continue;

			times.Remove(enemy);

			if (GodotObject.IsInstanceValid(enemy))
				over.Add(enemy);
		}

		return over;
	}

	// Asks for a turn. Enemies that are big enough for a fight of their own
	// don't have to.
	public bool MayAttack(Enemy enemy)
	{
		// An invader decides by themselves. They still count as one of those that attack, so the
		// others wait more.
		if (enemy.Pilot is { } pilot)
		{
			if (pilot.HoldsTrigger && enemy.TakesTurns)
				_turns[enemy] = InvaderTurn;

			return pilot.HoldsTrigger;
		}

		// Images would take the turns of real ones
		if (enemy.IsImage || !enemy.TakesTurns || _turns.ContainsKey(enemy))
			return true;

		int limit = TurnsAtOnce[Mathf.Clamp(_run.Ships.Count, 1, TurnsAtOnce.Length) - 1];

		limit = Mathf.RoundToInt(limit * (1f +
			MoreTurnsLater * Sectors.GetAggression(_run.Hardness) +
			MoreTurnsLate * Sectors.GetLateness(_run.Hardness)));

		if (_pauses.ContainsKey(enemy) || _turns.Count >= limit)
			return false;

		_turns[enemy] = TurnTime;
		return true;
	}

	// Null when there is nothing to attack.
	public Node2D PickTarget(Enemy enemy)
	{
		Decoy decoy = _run.Decoys
			.Where(other =>
				!other.IsQueuedForDeletion() &&
				other.GlobalPosition.DistanceTo(enemy.GlobalPosition) < DecoyRange)
			.MinBy(other => other.GlobalPosition.DistanceSquaredTo(enemy.GlobalPosition));

		if (decoy != null)
			return decoy;

		return _run.Ships
			.Concat<Node2D>(_run.Enemies.Where(other => other.IsTarget && other.IsAlive))
			.Where(target => !target.IsQueuedForDeletion() && _run.Encounter.MayTarget(enemy, target))
			.MinBy(target => GetReluctance(enemy, target));
	}

	private float GetReluctance(Enemy enemy, Node2D target)
	{
		int threat = _run.Enemies
			.Where(other => other != enemy && other.Counts && other.CurrentTarget == target)
			.Sum(other => other.Cost);

		float distance =
			enemy.GlobalPosition.DistanceTo(target.GlobalPosition) +
			threat * DistancePerThreat;

		return enemy.CurrentTarget == target ? distance - LoyaltyDistance : distance;
	}

	// A place behind the closest tank, seen from the target. Null without one.
	public Vector2? GetShelter(Enemy enemy, Node2D target)
	{
		Enemy tank = _run.Enemies
			.Where(other => other.Role == EnemyRole.Tank && other.Counts && other.IsAlive)
			.MinBy(other => other.GlobalPosition.DistanceSquaredTo(enemy.GlobalPosition));

		if (tank == null || tank == enemy)
			return null;

		Vector2 away = (tank.GlobalPosition - target.GlobalPosition).Normalized();
		return tank.GlobalPosition + away * (tank.Size + enemy.Size + ShelterDistance);
	}
}
