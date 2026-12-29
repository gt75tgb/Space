using System.Linq;
using Godot;

// Host only. Aims a small weapon of a ship, which fires by itself: at missiles
// first, and then at the smallest enemy in its range. A shield
// charger only turns to the teammate that it helps.
public class AutoGunner
{
	// Seconds between looking for a better target
	private const double LookInterval = 0.2;

	// Between two targets of the same size another one has to be this much
	// closer, so that it doesn't change all the time
	private const float Loyalty = 120f;

	// With this many small weapons of the same ship on one target, the others
	// look for something else first
	private const int EnoughForMissile = 2;
	private const int EnoughForEnemy = 3;

	// How exactly it has to point at something, in radians. Less exactly for
	// what is big or close, as a part of how wide it looks from here.
	private const float MinError = 0.08f;
	private const float SizePart = 0.7f;

	// Missiles closer than this always come first
	private const float MissileDanger = 380f;

	private readonly Ship _ship;
	private readonly GunMountScript _mount;
	private readonly GameData.WeaponStats _stats;
	private readonly float _range;

	private float ShotSpeed => _stats.Speed * _mount.Gun.Pace;

	private double _lookIn;
	private Node2D _target;

	// The point where a shot would hit, null when there is nothing to do
	public Vector2? Aim { get; private set; }

	public AutoGunner(Ship ship, GunMountScript mount)
	{
		_ship = ship;
		_mount = mount;
		// Its reach is in the gun, because it can change
		_stats = GameData.GetWeaponStats(mount.Weapon);
		_range = mount.Weapon.AutoRange;
	}

	// Called every tick
	public void Tick(double delta)
	{
		_lookIn -= delta;

		if (_lookIn <= 0.0 || (_target != null && !IsThere(_target)))
		{
			_lookIn = LookInterval;
			_target = FindTarget();
		}

		Aim = _target == null ? null : AimAhead(_target);
	}

	// Whether the gun points close enough at its target to hit it
	public bool IsOnTarget
	{
		get
		{
			if (Aim is not Vector2 aim || !IsThere(_target))
				return false;

			Vector2 from = _mount.GlobalPosition;

			if (SendsBack(_target))
				return false;

			// It flies away faster than the shot gets there
			if (from.DistanceTo(aim) - GetSize(_target) > _stats.Range * _mount.Gun.ReachFactor)
				return false;

			float width = Mathf.Atan2(GetSize(_target), from.DistanceTo(aim));
			float wanted = from.AngleToPoint(aim) + Mathf.Pi / 2f;

			return Mathf.Abs(Mathf.AngleDifference(_mount.GlobalRotation, wanted)) <
				Mathf.Max(MinError, width * SizePart);
		}
	}

	private bool SendsBack(Node2D target)
	{
		Vector2 from = _mount.GlobalPosition;
		float seconds = ShotSpeed > 0f ? from.DistanceTo(target.GlobalPosition) / ShotSpeed : 0f;

		return target is Enemy enemy && enemy.SendsBack(from, seconds);
	}

	private static bool IsThere(Node2D target)
	{
		return GodotObject.IsInstanceValid(target) && !target.IsQueuedForDeletion();
	}

	private static float GetSize(Node2D target)
	{
		return target is Enemy enemy ? enemy.Size : GameData.GetBodySize(target);
	}

	private Node2D FindTarget()
	{
		if (_mount.Gun is ShieldCharger charger)
			return charger.Closest;

		// Every shot would show enemies where the ship is
		if (_ship.Run.Encounter?.IsInCloud(_ship.GlobalPosition) == true)
			return null;

		// What the player wants, unless something is about to hit the ship
		if (_ship.FocusTarget is { } focus &&
			CanHit(focus) &&
			HasFreeLine(focus) &&
			!HasMissileClose())
		{
			return focus;
		}

		// The free line is checked last, because that takes the longest
		return _ship.Run.Enemies
			.Where(CanHit)
			.OrderBy(SendsBack)
			.ThenBy(IsTakenCareOf)
			.ThenBy(GetRank)
			.ThenBy(GetReluctance)
			.FirstOrDefault(HasFreeLine);
	}

	private bool HasMissileClose()
	{
		return !_mount.Weapon.PrefersBig && _ship.Run.Enemies.Any(enemy =>
			enemy is Missile &&
			CanHit(enemy) &&
			enemy.GlobalPosition.DistanceTo(_ship.GlobalPosition) < MissileDanger &&
			!IsTakenCareOf(enemy));
	}

	// What this weapon shoots at, null when there is nothing
	public Node2D Target => IsThere(_target) ? _target : null;

	private bool IsTakenCareOf(Enemy enemy)
	{
		int others = _ship.Gunners.Count(gunner => gunner != this && gunner.Target == enemy);
		return others >= (enemy is Missile ? EnoughForMissile : EnoughForEnemy);
	}

	// Lower ones come first: missiles and then small enemies, or only big ones
	private float GetRank(Enemy enemy)
	{
		if (_mount.Weapon.PrefersBig)
			return -Mathf.Round(enemy.Size);

		return enemy is Missile ? 0f : Mathf.Round(enemy.Size);
	}

	private bool CanHit(Enemy enemy)
	{
		return enemy.IsAlive &&
			!enemy.IsUnseen &&
			!enemy.LeftAlone &&
			!(_mount.Weapon.PrefersBig && enemy is (Missile or Mine)) &&
			!enemy.IsFriendly &&
			!enemy.IsObstacle &&
			_mount.GlobalPosition.DistanceTo(enemy.GlobalPosition) - enemy.Size < _range * _mount.Gun.ReachFactor &&
			!enemy.IsProtected;
	}

	private float GetReluctance(Enemy enemy)
	{
		float distance = _mount.GlobalPosition.DistanceTo(enemy.GlobalPosition);
		return enemy == _target ? distance - Loyalty : distance;
	}

	// Nothing solid in between, and no gas that this weapon would set off
	private bool HasFreeLine(Enemy enemy)
	{
		uint blocks = _mount.Weapon.Kind == DamageKind.Energy
			? Layers.Obstacles | Layers.Gas
			: Layers.Obstacles;
		var ray = PhysicsRayQueryParameters2D.Create(
			_mount.GlobalPosition,
			enemy.GlobalPosition,
			blocks
		);

		return _ship.GetWorld2D().DirectSpaceState.IntersectRay(ray).Count == 0;
	}

	// Where the target is going to be when the shot gets there
	private Vector2 AimAhead(Node2D target)
	{
		// Beams are there right away
		if (ShotSpeed <= 0f || target is not CharacterBody2D body)
			return target.GlobalPosition;

		Vector2 way = target.GlobalPosition - _mount.GlobalPosition;
		Vector2 velocity = body.Velocity;

		// The shot doesn't start in the middle of the mount
		float barrel = _mount.GlobalPosition.DistanceTo(_mount.Gun.MuzzlePosition);

		// After t seconds the target is at way + velocity * t and the shot has
		// come barrel + speed * t far. Both are the same when they meet, which
		// is a quadratic equation for t.
		float a = velocity.LengthSquared() - ShotSpeed * ShotSpeed;
		float b = 2f * (way.Dot(velocity) - barrel * ShotSpeed);
		float c = way.LengthSquared() - barrel * barrel;

		// Faster than the shot, or already at the barrel
		if (a >= 0f || c <= 0f)
			return target.GlobalPosition;

		float seconds = (-b - Mathf.Sqrt(b * b - 4f * a * c)) / (2f * a);
		return target.GlobalPosition + velocity * seconds;
	}
}
