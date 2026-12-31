using System.Collections.Generic;
using System.Linq;
using Godot;

// Makes a point in the arena out of the direction of a stick, on a touch screen or a
// controller: a thumb isn't as exact as a mouse, so an enemy close to that line is meant, and
// moving ones are led.
public class StickAim
{
	// How far away it aims without an enemy there
	public const float NearAim = 140f;
	public const float FarAim = 620f;

	private readonly FightView _view;

	// To know how fast enemies are. Clients only get their places.
	private readonly Dictionary<long, (Vector2 Place, Vector2 Speed)> _seen = new();

	public StickAim(FightView view) => _view = view;

	public void Reset() => _seen.Clear();

	// Nobody can push a stick exactly up, so a bit of the other direction doesn't count
	public static Vector2 Straighten(Vector2 way)
	{
		const float slack = 0.22f;
		float length = way.Length();

		if (length <= 0f)
			return way;

		float Without(float part) => Mathf.Sign(part) * Mathf.Max(Mathf.Abs(part) - slack * length, 0f) / (1f - slack);

		return new Vector2(Without(way.X), Without(way.Y));
	}

	public GunMountScript GetActiveMount(Ship ship)
	{
		return _view.ActiveMount < ship.Mounts.Count ? ship.Mounts[_view.ActiveMount] : null;
	}

	// Way is zero until somebody has aimed, and then it is straight ahead. Help is in degrees.
	// Enemies further away than the weapon reaches only count up to "farthest", for orders and
	// marks.
	public Vector2 Find(Ship ship, Vector2 way, float strength, float help, float farthest = 0f)
	{
		if (way == Vector2.Zero)
			way = Vector2.Up.Rotated(ship.GlobalRotation);

		GunMountScript mount = GetActiveMount(ship);
		GameData.WeaponStats stats = mount?.Weapon is { IsAutomatic: false } weapon
			? GameData.GetWeaponStats(weapon, mount.Gun.Upgrades)
			: default;

		// Without a big gun it is still for the small ones and for orders
		float reach = stats.Range <= 0f ? FarAim : Mathf.Clamp(stats.Range, NearAim, FarAim);
		Enemy target = FindTarget(ship, way, Mathf.Max(stats.Range, reach), help);

		if (target == null && farthest > stats.Range)
			target = FindTarget(ship, way, farthest, help);

		return target != null
			? AimAhead(mount?.GlobalPosition ?? ship.GlobalPosition, target, stats.Speed)
			: ship.GlobalPosition + way * Mathf.Lerp(NearAim, reach, strength);
	}

	// The same for an invader, who aims at the ships of the party
	public Vector2 FindForInvader(Enemy own, Vector2 way, float strength, float help)
	{
		if (way == Vector2.Zero)
			way = Vector2.Up.Rotated(own.GlobalRotation);

		float reach = own.PilotReach;

		return FindInLine(own, way, reach, help, Prey) is { } target
			? AimAhead(own.GlobalPosition, target.Body, own.ShotSpeed)
			: own.GlobalPosition + way * Mathf.Lerp(NearAim, Mathf.Max(reach, NearAim), strength);
	}

	// Everything that can be aimed at, with its size: for the party, and for an invader
	private IEnumerable<(Node2D Body, float Size)> Targets => _view.Run.Enemies
		.Where(enemy => enemy.IsAlive && !enemy.IsUnseen && !enemy.IsObstacle && !enemy.IsFriendly)
		.Select(enemy => ((Node2D)enemy, enemy.Size));

	public IEnumerable<(Node2D Body, float Size)> Prey => _view.Run.Ships
		.Where(ship => !ship.IsHidden && !ship.IsQueuedForDeletion())
		.Select(ship => ((Node2D)ship, ship.Radius));

	private Enemy FindTarget(Ship ship, Vector2 way, float range, float degrees)
	{
		return FindInLine(ship, way, range, degrees, Targets)?.Body as Enemy;
	}

	// The one that is closest to the line, if it is close enough to it
	private static (Node2D Body, float Size)? FindInLine(
		Node2D from,
		Vector2 way,
		float range,
		float degrees,
		IEnumerable<(Node2D Body, float Size)> targets)
	{
		float help = Mathf.DegToRad(degrees);

		if (help <= 0f)
			return null;

		(Node2D, float)? best = null;
		float bestAngle = float.MaxValue;

		foreach (var (body, size) in targets)
		{
			Vector2 to = body.GlobalPosition - from.GlobalPosition;
			float distance = to.Length();

			if (distance - size > range * 1.1f || distance < 1f)
				continue;

			// Nothing when the line already goes through it
			float angle = Mathf.Max(Mathf.Abs(way.AngleTo(to)) - Mathf.Atan2(size, distance), 0f);

			// Of two that are both hit, the closer one
			float order = angle + distance * 0.00002f;

			if (angle > help || order >= bestAngle)
				continue;

			best = (body, size);
			bestAngle = order;
		}

		return best;
	}

	// Ships of players have positive IDs and enemies negative ones
	private static long GetId(Node2D body) => body is Ship ship ? ship.OwnerId : ((Enemy)body).Id;

	public Vector2 AimAhead(Vector2 from, Node2D target, float shotSpeed)
	{
		Vector2 place = target.GlobalPosition;

		if (shotSpeed <= 0f || !_seen.TryGetValue(GetId(target), out var known))
			return place;

		// Where it is when the shot gets there. Twice is close enough.
		float seconds = from.DistanceTo(place) / shotSpeed;
		seconds = from.DistanceTo(place + known.Speed * seconds) / shotSpeed;
		return place + known.Speed * Mathf.Min(seconds, 1.5f);
	}

	// Every frame
	public void Watch(float delta)
	{
		if (delta <= 0f)
			return;

		var now = new Dictionary<long, (Vector2, Vector2)>();

		foreach (Node2D body in _view.IsInvader ? _view.Run.Ships : _view.Run.Enemies.AsEnumerable<Node2D>())
		{
			Vector2 place = body.GlobalPosition;
			Vector2 speed = _seen.TryGetValue(GetId(body), out var last)
				? last.Speed.Lerp((place - last.Place) / delta, 1f - Mathf.Exp(-8f * delta))
				: Vector2.Zero;

			// It has jumped
			now[GetId(body)] = (place, speed.Length() > 1500f ? Vector2.Zero : speed);
		}

		_seen.Clear();

		foreach (var pair in now)
			_seen[pair.Key] = pair.Value;
	}
}
