using System.Collections.Generic;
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

	// The enemy that is closest to the line, if it is close enough to it
	private Enemy FindTarget(Ship ship, Vector2 way, float range, float degrees)
	{
		float help = Mathf.DegToRad(degrees);

		if (help <= 0f)
			return null;

		Enemy best = null;
		float bestAngle = float.MaxValue;

		foreach (Enemy enemy in _view.Run.Enemies)
		{
			if (!enemy.IsAlive || enemy.IsUnseen || enemy.IsObstacle || enemy.IsFriendly)
				continue;

			Vector2 to = enemy.GlobalPosition - ship.GlobalPosition;
			float distance = to.Length();

			if (distance - enemy.Size > range * 1.1f || distance < 1f)
				continue;

			// Nothing when the line already goes through it
			float angle = Mathf.Max(Mathf.Abs(way.AngleTo(to)) - Mathf.Atan2(enemy.Size, distance), 0f);

			// Of two that are both hit, the closer one
			float order = angle + distance * 0.00002f;

			if (angle > help || order >= bestAngle)
				continue;

			best = enemy;
			bestAngle = order;
		}

		return best;
	}

	public Vector2 AimAhead(Vector2 from, Enemy target, float shotSpeed)
	{
		Vector2 place = target.GlobalPosition;

		if (shotSpeed <= 0f || !_seen.TryGetValue(target.Id, out var known))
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

		foreach (Enemy enemy in _view.Run.Enemies)
		{
			Vector2 place = enemy.GlobalPosition;
			Vector2 speed = _seen.TryGetValue(enemy.Id, out var last)
				? last.Speed.Lerp((place - last.Place) / delta, 1f - Mathf.Exp(-8f * delta))
				: Vector2.Zero;

			// It has jumped
			now[enemy.Id] = (place, speed.Length() > 1500f ? Vector2.Zero : speed);
		}

		_seen.Clear();

		foreach (var pair in now)
			_seen[pair.Key] = pair.Value;
	}
}
