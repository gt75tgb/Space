using System.Collections.Generic;
using System.Linq;
using Godot;

// Host only, one for every enemy that attacks: makes sure that it can fire from where it
// flies to. Behind a wall or out of range it looks for a place with a free line to its
// target. With one it spreads out from the others, but never so far that it loses it.
public class FiringSpot
{
	// Seconds between two decisions
	private const double ThinkTime = 0.45;

	// Places are a bit closer than its range, or one step of the target would end it
	private const float ReachPart = 0.9f;

	// The line has to be this wide, as a part of its size. Otherwise it would only look
	// around a corner with its middle, and its guns would hit the wall.
	private const float ViewPart = 0.5f;
	private const float WidestView = 24f;

	// How much room it wants to others, besides both bodies
	private const float SpreadRoom = 220f;

	// Only those this close to the target are in its way
	private const float CrowdDistance = 1500f;

	// When it looks for a place: how many directions around the target, which parts of
	// its normal distance, and how many ways it measures at the most
	private const int Directions = 14;
	private static readonly float[] Distances = { 1f, 0.7f };
	private const int MostWays = 5;

	// What makes a place worse, in pixels of a longer way: somebody else who is there
	// already, and every pixel that is closer than it likes
	private const float CrowdCost = 350f;
	private const float CloserCost = 0.4f;

	// How much room it leaves to the edge of its target, the same as ships push it away
	private const float TargetRoom = 45f;

	// It is there when it is this close
	private const float SpotReached = 30f;

	// What it compares while it flies as it likes: how far around the target from there, in
	// radians, and which part of the distance. Closer often passes in front of a rock.
	private static readonly (float Turn, float Part)[] Options =
		new[] { 0f, 0.3f, -0.3f, 0.6f, -0.6f, 0.9f, -0.9f }
			.SelectMany(turn => new[] { (turn, 1f), (turn, 0.8f), (turn, 0.6f) })
			.ToArray();

	// What makes them worse, when somebody in exactly the same place counts as 1. The last
	// one is for changing its mind.
	private const float TurnCost = 0.2f;
	private const float PartCost = 0.8f;
	private const float ChangeCost = 0.12f;

	// On its way to a target that is too far away it only goes this far around it. Everything
	// else would be a detour.
	private const float ApproachTurn = 0.3f;

	private readonly Enemy _ship;
	private readonly Run _run;

	private Node2D _target;
	private double _thinkIn;
	private double _usedAt = double.MinValue;

	// A fixed place that it flies to, null while it flies as it likes
	private Vector2? _spot;

	// The closest that it can get to the middle of its target
	private float _closest;

	// What is changed about the way it likes to fly
	private float _turn;
	private float _part = 1f;

	public FiringSpot(Enemy ship, Run run)
	{
		_ship = ship;
		_run = run;
	}

	private PathFinder Paths => _run.Encounter.Paths;

	// Where it flies to, so that others pick another place
	private Vector2 _goal;
	private Vector2 Planned => _run.Time - _usedAt < ThinkTime ? _goal : _ship.GlobalPosition;

	// Goal is where it would like to be, and reach how far it can hit something from
	public Vector2 Improve(Vector2 goal, Node2D target, float reach, double delta)
	{
		Vector2 center = target.GlobalPosition;

		_usedAt = _run.Time;
		_thinkIn -= delta;

		if (_target != target)
		{
			_target = target;
			_spot = null;
			_thinkIn = 0.0;
			_closest = GameData.GetBodySize(target) + _ship.Size + TargetRoom;
		}

		goal = LimitDistance(goal, center, reach);

		if (_thinkIn <= 0.0)
		{
			// Not all of them in the same tick
			_thinkIn = ThinkTime * GD.RandRange(0.8, 1.2);
			Think(goal, center, reach);
		}

		_goal = _spot ?? GetPlace(goal, center, _turn, _part);
		return _goal;
	}

	// In range, but not on top of a big ship. Otherwise as it is.
	private Vector2 LimitDistance(Vector2 goal, Vector2 center, float reach)
	{
		float distance = goal.DistanceTo(center);
		float wanted = Mathf.Max(Mathf.Min(distance, reach * ReachPart), _closest);

		return distance < 1f || Mathf.IsEqualApprox(distance, wanted)
			? goal
			: _run.Encounter.KeepInside(center + (goal - center) / distance * wanted);
	}

	private void Think(Vector2 goal, Vector2 center, float reach)
	{
		Vector2 from = _ship.GlobalPosition;
		bool hasShot = from.DistanceTo(center) < reach && _run.Encounter.HasClearView(from, center);

		if (!hasShot)
		{
			// Just too far away, with nothing in between
			if (_spot == null && TryOptions(goal, center, false))
				return;

			// Stays with its decision for as long as that place is good
			if (_spot is not Vector2 spot || spot.DistanceTo(center) > reach || !IsGood(spot, center))
				_spot = FindSpot(goal, center, reach);

			return;
		}

		// A bit further around the corner, until all of it can see the target
		if (_spot is Vector2 next &&
			next.DistanceTo(from) > SpotReached &&
			!HasWideView(from, center) &&
			IsGood(next, center))
		{
			return;
		}

		_spot = null;
		FlyWithShot(goal, center);
	}

	// =========================
	// WITH A FREE LINE
	// =========================

	private void FlyWithShot(Vector2 goal, Vector2 center)
	{
		// The other way around its circle, which it does right after this. Better than
		// waiting in front of a rock.
		if (!KeepsShot(goal, center) &&
			!KeepsShot(GetPlace(goal, center, 0f, 0.8f), center) &&
			_ship.TurnAround())
		{
			_thinkIn = 0.0;
			_spot = _ship.GlobalPosition;
			return;
		}

		// Everywhere else it would lose its target, so it stays
		if (!TryOptions(goal, center, true))
			_spot = _ship.GlobalPosition;
	}

	// The place with the most room that it can fire from. False without any.
	private bool TryOptions(Vector2 goal, Vector2 center, bool hasShot)
	{
		Enemy[] others = _ship.SpreadsOut ? GetOthers(center).ToArray() : System.Array.Empty<Enemy>();

		foreach (var (turn, part) in Options.OrderBy(option => GetCost(goal, center, option, others)))
		{
			Vector2 place = GetPlace(goal, center, turn, part);

			if (hasShot
				? !KeepsShot(place, center)
				: Mathf.Abs(turn) > ApproachTurn || !IsOpenWay(place, center))
			{
				continue;
			}

			_turn = turn;
			_part = part;
			return true;
		}

		return false;
	}

	private float GetCost(Vector2 goal, Vector2 center, (float Turn, float Part) option, Enemy[] others)
	{
		return GetCrowd(GetPlace(goal, center, option.Turn, option.Part), others) +
			Mathf.Abs(option.Turn) * TurnCost +
			(1f - option.Part) * PartCost +
			(option == (_turn, _part) ? 0f : ChangeCost);
	}

	private Vector2 GetPlace(Vector2 goal, Vector2 center, float turn, float part)
	{
		return turn == 0f && part == 1f
			? goal
			: _run.Encounter.KeepInside(center + (goal - center).Rotated(turn) * part);
	}

	// Also on the way there
	private bool KeepsShot(Vector2 place, Vector2 center)
	{
		return IsOpenWay(place, center) &&
			_run.Encounter.HasClearView((_ship.GlobalPosition + place) / 2f, center);
	}

	private bool IsOpenWay(Vector2 place, Vector2 center)
	{
		return IsGood(place, center) && PathFinder.IsClear(_ship, place);
	}

	// Those that attack the same target. Parts of a ship don't fly.
	private IEnumerable<Enemy> GetOthers(Vector2 center)
	{
		return _run.Enemies.Where(other =>
			other != _ship &&
			other.Counts &&
			other.IsAlive &&
			other.Speed > 0f &&
			other.IsFriendly == _ship.IsFriendly &&
			other.CurrentTarget == _target &&
			other.GlobalPosition.DistanceTo(center) < CrowdDistance);
	}

	// =========================
	// WITHOUT ONE
	// =========================

	private Vector2 FindSpot(Vector2 goal, Vector2 center, float reach)
	{
		Vector2 from = _ship.GlobalPosition;
		Enemy[] others = GetOthers(center).ToArray();
		float distance = goal.DistanceTo(center);
		float start = center.AngleToPoint(from);
		var places = new List<(Vector2 Place, float Cost)>();

		foreach (float part in Distances)
		{
			for (int i = 0; i < Directions; i++)
			{
				Vector2 place = _run.Encounter.KeepInside(
					center + Vector2.FromAngle(start + i * Mathf.Tau / Directions) * distance * part);

				if (IsGood(place, center))
					places.Add((place, GetCrowd(place, others) * CrowdCost + distance * (1f - part) * CloserCost));
			}
		}

		// The first place with a free line on the way to the target can always be reached
		var (best, bestScore) = FindOnWay(center, reach, others);

		// A way is never shorter than the straight line, so the rest can't be better once
		// that alone is too long
		foreach (var (place, cost) in places
			.OrderBy(option => option.Place.DistanceTo(from) + option.Cost)
			.Take(MostWays))
		{
			if (place.DistanceTo(from) + cost >= bestScore)
				break;

			if (Paths.GetLength(_ship, place) is not float length || length + cost >= bestScore)
				continue;

			best = place;
			bestScore = length + cost;
		}

		return best;
	}

	// The target itself when there is no such place, so that it at least gets closer
	private (Vector2 Place, float Score) FindOnWay(Vector2 center, float reach, Enemy[] others)
	{
		Vector2[] way = Paths.FindWay(_ship, center, true);
		float length = 0f;

		for (int i = 1; i < way.Length; i++)
		{
			length += way[i].DistanceTo(way[i - 1]);

			if (way[i].DistanceTo(center) < reach * ReachPart && HasWideView(way[i], center))
				return (way[i], length + GetCrowd(way[i], others) * CrowdCost);
		}

		return (center, float.MaxValue);
	}

	// How many others are on their way there, from 0 to 1 for each of them
	private float GetCrowd(Vector2 place, Enemy[] others)
	{
		float crowd = 0f;

		foreach (Enemy other in others)
		{
			float room = _ship.Size + other.Size + SpreadRoom;
			Vector2 planned = other.Firing?.Planned ?? other.GlobalPosition;

			crowd += Mathf.Max(1f - place.DistanceTo(planned) / room, 0f);
		}

		return crowd;
	}

	// =========================
	// PLACES
	// =========================

	// Room for the ship, not on top of the target, and a free line
	private bool IsGood(Vector2 place, Vector2 center)
	{
		// A bit less, so that the closest place itself counts
		if (place.DistanceTo(center) < _closest - 1f)
			return false;

		// Where it is too narrow for its size already, it can't be picky
		if (!Paths.IsFree(_ship, place) && Paths.IsFree(_ship, _ship.GlobalPosition))
			return false;

		return HasWideView(place, center);
	}

	private bool HasWideView(Vector2 from, Vector2 center)
	{
		Vector2 side = (center - from).Normalized().Orthogonal() * Mathf.Min(_ship.Size * ViewPart, WidestView);

		// The middle too, because something thin fits between both sides
		return _run.Encounter.HasClearView(from, center) &&
			_run.Encounter.HasClearView(from + side, center) &&
			_run.Encounter.HasClearView(from - side, center);
	}
}
