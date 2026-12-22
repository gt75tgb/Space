using System.Collections.Generic;
using System.Linq;
using Godot;

// The front of the second boss. Drags its segments around the party, and can't
// be hurt before all of its own are gone. Every lost segment makes it faster. From
// time to time it stops aiming for a moment and fires a burst of its laser.
public partial class HiveHead : Enemy
{
	private const float SpeedPerLoss = 0.14f;
	private const float FireRatePerLoss = 1.12f;

	// It flies around the party in circles that get wider and tighter
	private const float MiddleDistance = 560f;
	private const float DistanceChange = 170f;
	private const float LookAhead = 0.55f;

	private bool _hasSplit;
	private int _mostSegments;
	private int _lost;

	private IEnumerable<HiveSegment> Segments =>
		Run.Enemies.OfType<HiveSegment>().Where(segment => segment.IsAlive && segment.Chain == Chain);

	public override void _Ready()
	{
		base._Ready();
		Laser.Gun.Kind = DamageKind.Energy;
	}

	protected override void Arrive()
	{
		// Two worms from the start stay as they are
		_hasSplit = Run.Enemies.Any(enemy => enemy is HiveHead && enemy != this);
	}

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		CountSegments();
		TickLaser(delta);

		// The second one flies the other way around, and is far away when the first one
		// is close
		Vector2 center = Target.GlobalPosition;
		float distance = MiddleDistance + DistanceChange * Mathf.Sin((float)Age * 0.45f + Chain * Mathf.Pi);
		float angle = center.AngleToPoint(GlobalPosition) + (Chain == 0 ? LookAhead : -LookAhead);
		Vector2 goal = Run.Encounter.KeepInside(center + Vector2.FromAngle(angle) * distance);

		FlyToward(goal, delta);
		TurnToward(Velocity, delta);
	}

	private void TrySplit(int segments)
	{
		if (_hasSplit || segments < 2 || segments > _mostSegments / 2)
			return;

		_hasSplit = true;

		// The rear half goes with the new head
		HiveSegment[] rear = Segments
			.OrderByDescending(segment => segment.Id)
			.Skip((segments + 1) / 2)
			.ToArray();

		if (rear.Length == 0)
			return;

		Vector2 way = Vector2.Up.Rotated(rear[0].Rotation);
		var other = (HiveHead)Run.SpawnEnemy(
			Effects.Load(SceneFilePath),
			Run.Encounter.KeepInside(rear[0].Position - way * 150f),
			rear[0].Rotation + Mathf.Pi,
			EnemyVariant.None,
			true,
			chain: Chain + 1
		);

		other._hasSplit = true;
		other.ComeDamaged(SecondHead);
		Run.Say("The Hive splits in two!", true);
		Run.Flash(other.Position, 260f, SplitColor, BlastKind.Jump);

		foreach (HiveSegment segment in rear)
			Run.SendChain(segment, other.Chain);

		// Those are not lost, only somewhere else
		_mostSegments -= rear.Length;
	}

	private const float SecondHead = 0.6f;
	private static readonly Color SplitColor = new(2.2f, 1.2f, 0.4f);

	private void CountSegments()
	{
		int segments = Segments.Count();

		_mostSegments = Mathf.Max(_mostSegments, segments);

		int lost = _mostSegments - segments;

		if (lost <= _lost)
			return;

		foreach (GunMountScript mount in Mounts)
			mount.Gun.FireRate *= Mathf.Pow(FireRatePerLoss, lost - _lost);

		_lost = lost;
		SpeedFactor = 1f + SpeedPerLoss * lost;
		TrySplit(segments);
	}

	// =========================
	// THE LASER
	// =========================

	// Its mount is the last one. It turns by itself, because the others aim ahead for
	// slow shells.
	private GunMountScript Laser => Mounts[^1];

	private const double LaserPause = 7.0;
	private const float LaserRange = 1000f;
	private const float LaserTurn = 2.4f;

	// The line shows for this long, and stops following the ship before the end, so that
	// moving away at the right moment works
	private const double LaserAim = 1.0;
	private const double LaserLock = 0.6;

	private const int LaserShots = 3;
	private const double LaserShotPause = 0.14;

	// Not right at the start
	private double _laserIn = LaserPause;
	private double _shotIn;
	private int _shotsLeft;
	private float _laserAngle;

	// The line of the laser is the warning
	public override bool DrawsOwnWarning => true;

	protected override bool MayFire(int mount) => Mounts[mount] != Laser;

	private void TickLaser(double delta)
	{
		if (_shotsLeft > 0)
		{
			Laser.GlobalRotation = _laserAngle;
			_shotIn -= delta;

			if (_shotIn > 0.0)
				return;

			_shotIn = LaserShotPause;
			_shotsLeft--;
			Run.FireGun(Id, Mounts, Mounts.Count - 1);
			return;
		}

		bool isLocked = _laserIn <= LaserLock;

		if (!isLocked)
		{
			_laserAngle = Mathf.RotateToward(
				Laser.GlobalRotation,
				Laser.GlobalPosition.AngleToPoint(Target.GlobalPosition) + Mathf.Pi / 2f,
				LaserTurn * (float)delta
			);
		}

		Laser.GlobalRotation = _laserAngle;

		// Waits right before the line until there is somebody to fire at
		if (_laserIn > LaserAim && _laserIn - delta <= LaserAim)
		{
			if (TargetDistance > LaserRange || !Run.Encounter.CanSee(this, Target))
				return;

			Warn(LaserAim);
		}

		_laserIn -= delta;

		if (_laserIn > 0.0)
			return;

		_laserIn = LaserPause / Mathf.Pow(FireRatePerLoss, _lost);
		_shotsLeft = LaserShots;
		_shotIn = 0.0;
	}

	// Above 1, so that it glows
	private static readonly Color LaserColor = new(2.6f, 0.5f, 0.35f);

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (WarningLeft <= 0.0 || !IsAlive)
			return;

		Vector2 way = Vector2.Up.Rotated(Laser.Rotation);
		Vector2 start = Laser.Position + way * 30f;
		bool isLocked = WarningLeft <= LaserLock;

		// Thin while it aims, and wide when it won't follow any more
		DrawLine(start, start + way * LaserRange, new Color(LaserColor, isLocked ? 0.12f : 0.08f), isLocked ? 14f : 5f);
		DrawLine(start, start + way * LaserRange, new Color(LaserColor, isLocked ? 0.65f : 0.4f), 2f);
	}
}
