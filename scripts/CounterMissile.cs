using System.Collections.Generic;
using System.Linq;
using Godot;

// One of the micro missiles of the Countermeasures. It swims through space like a fish,
// always turning from side to side, and hunts enemy missiles first, then craft, and then
// small enemies. Every machine flies its own ones, and only the host does damage.
public partial class CounterMissile : Bullet
{
	// To a small enemy: three of them destroy a drone. Missiles and craft never survive.
	public const float SmallDamage = 5f;
	private const float Destroys = 9999f;

	public const double StunSeconds = 2.0;

	// Straight out of the ship, before it looks for something
	private const float LaunchTime = 0.2f;
	private const float LookInterval = 0.25f;

	// How far it swings to each side, in radians, and how fast. Close to its target it
	// swings less, or it would swim around it.
	private const float Swing = 0.75f;
	private const float SwingSpeed = 10f;
	private const float CalmDistance = 150f;
	private const float LeastSwing = 0.2f;

	// Radians per second. The longer it hunts the same thing the better it turns, so that
	// it can't circle around it.
	private const float Turn = 6f;
	private const float TurnGrowth = 5f;

	// Without a target it swims in curves
	private const float WanderTurn = 2.6f;
	private const float WanderSpeed = 1.7f;

	// A new target has to be this much closer than the old one
	private const float Loyalty = 200f;

	// Small enemies are sorted by size in steps like this, so drones come before gunships
	private const float SizeStep = 25f;

	private float _age;
	private float _huntsFor;
	private float _lookIn;
	private float _heading;
	private float _phase;
	private Enemy _target;

	public Run Run { get; set; }

	// Which one it is, and all that were fired together. Set before it enters the tree.
	public int Index { get; set; }
	public List<CounterMissile> School { get; set; }

	public float SeekRange { get; set; }
	public bool Stuns { get; set; }

	public override void _Ready()
	{
		base._Ready();

		_heading = GlobalRotation;

		// No two of them swing together, and it is the same on every machine
		_phase = Index * 2.4f;
		_lookIn = LaunchTime + LookInterval * Index / School.Count;
	}

	// What it is made for. Everything else that flies is ignored.
	private static bool IsPrey(Enemy enemy)
	{
		if (!enemy.IsAlive || enemy.IsFriendly || enemy.IsObstacle || enemy.IsImage)
			return false;

		return enemy is Missile or WingCraft ||
			(enemy is not Mine &&
				enemy.Speed > 0f &&
				enemy.Size < DamageRules.MediumSize &&
				enemy.Stage == 0 &&
				!enemy.IsLeader &&
				!enemy.IsBoss);
	}

	public static bool CanHunt(Enemy enemy)
	{
		return IsPrey(enemy) && !enemy.IsUnseen && !enemy.IsProtected;
	}

	private static bool DiesAtOnce(Enemy enemy) => enemy is Missile or WingCraft;

	// Lower ones come first
	private static int GetRank(Enemy enemy) => enemy switch
	{
		Missile => 0,
		WingCraft => 1,
		_ => 2 + (int)(enemy.Size / SizeStep)
	};

	// How many of them it takes
	private static int GetNeeded(Enemy enemy)
	{
		if (DiesAtOnce(enemy))
			return 1;

		float life = enemy.Hull + enemy.Armor + (enemy.Shield?.Current ?? 0f);
		return Mathf.Max(Mathf.CeilToInt(life / SmallDamage), 1);
	}

	private static bool IsThere(Enemy enemy)
	{
		return IsInstanceValid(enemy) && !enemy.IsQueuedForDeletion();
	}

	// 0 as long as fewer hunt it than it takes, and then one more for every time that it
	// would be destroyed. So they share the targets.
	private int GetCrowd(Enemy enemy)
	{
		int others = School.Count(other =>
			other != this && IsInstanceValid(other) && !other.HasHit && other._target == enemy);

		return others / GetNeeded(enemy);
	}

	private Enemy FindTarget()
	{
		return Run.Enemies
			.Where(enemy =>
				IsThere(enemy) &&
				enemy.GlobalPosition.DistanceTo(GlobalPosition) < SeekRange &&
				CanHunt(enemy))
			.OrderBy(GetCrowd)
			.ThenBy(GetRank)
			.ThenBy(enemy => enemy.GlobalPosition.DistanceTo(GlobalPosition) - (enemy == _target ? Loyalty : 0f))
			.FirstOrDefault(enemy => Run.Encounter.HasClearView(this, enemy.GlobalPosition));
	}

	protected override void Steer(float delta)
	{
		// A Mirror has sent it back
		if (OwnerId == 0 || Run.Encounter == null)
			return;

		_age += delta;
		_lookIn -= delta;

		if (_lookIn <= 0f || (_target != null && !IsThere(_target)))
		{
			Enemy found = _age < LaunchTime ? null : FindTarget();

			if (found != _target)
				_huntsFor = 0f;

			_target = found;
			_lookIn = LookInterval;
		}

		float calm = 1f;

		if (_target != null)
		{
			float distance = GlobalPosition.DistanceTo(_target.GlobalPosition);
			Vector2 ahead = _target.GlobalPosition + _target.Velocity * distance / Speed;

			_huntsFor += delta;
			_heading = Mathf.RotateToward(
				_heading,
				GlobalPosition.AngleToPoint(ahead),
				(Turn + TurnGrowth * _huntsFor) * delta
			);
			calm = Mathf.Clamp(distance / CalmDistance, LeastSwing, 1f);
		}
		else if (_age > LaunchTime)
		{
			_heading += Mathf.Sin(_age * WanderSpeed + _phase) * WanderTurn * delta;
		}

		GlobalRotation = _heading + Mathf.Sin(_age * SwingSpeed + _phase) * Swing * calm;
	}

	protected override void OnBodyEntered(Node2D body)
	{
		// It has already hit something, and only its trail is left. A dome or a plate
		// is no enemy, so those still stop it.
		if (HasHit)
			return;

		if (OwnerId > 0 && body is not ShieldBubble { IsDome: true } && ShieldBubble.GetBody(body) is Enemy { IsObstacle: false } enemy)
		{
			// Flies over everything that it isn't made for
			if (!IsPrey(enemy) || enemy.IsProtected)
				return;

			Damage = DiesAtOnce(enemy) ? Destroys : SmallDamage;

			if (Stuns && !DiesAtOnce(enemy))
				Run.StunByHit(enemy, StunSeconds);
		}

		base.OnBodyEntered(body);
	}
}
