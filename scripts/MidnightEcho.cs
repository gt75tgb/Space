using System.Linq;
using Godot;

// What stays of an attack of Midnight. It drifts to a place around it and waits there, until
// all lamps of Midnight are lit. Whoever flies through it or shoots it before that gets rid
// of it. Small weapons leave it alone, so somebody has to do it.
public partial class MidnightEcho : Enemy
{
	private const float Closest = 260f;
	private const float Furthest = 620f;

	// Ships are this much smaller than a circle around them
	private const float ShipPart = 0.55f;

	// It doesn't turn any more in the last moment, so that one can get out of the way
	private const double LockTime = 1.0;

	private const float LineLength = 1500f;

	private static readonly Color LineColor = new(2.4f, 0.5f, 0.3f);
	private static readonly Color FadeColor = new(2.2f, 0.7f, 0.45f);

	private Vector2? _place;
	private Midnight _clock;

	public override bool LeftAlone => true;
	public override bool HasStatus => false;
	public override bool TakesTurns => false;
	public override bool Leaks => false;
	public override bool DrawsOwnWarning => true;
	protected override bool WantsToFire => false;
	protected override bool AvoidsShips => false;
	protected override bool AvoidsObstacles => false;

	public override void _Ready()
	{
		base._Ready();

		// Shots hit it there, but nobody bumps into it
		CollisionLayer = Layers.EnemyShields;
		CollisionMask = 0;
	}

	protected override void Move(double delta)
	{
		_place ??= Run.Encounter.KeepInside(
			GlobalPosition + Vector2.FromAngle(GD.Randf() * Mathf.Tau) * (float)GD.RandRange(Closest, Furthest));

		FlyToward(_place.Value, delta);

		if (Target != null && _clock is not { IsFinale: true, WarningLeft: < LockTime })
			TurnToward(Target.GlobalPosition - GlobalPosition, delta);

		if (Run.Ships.Any(ship => ship.GlobalPosition.DistanceTo(GlobalPosition) < ship.Radius * ShipPart + Size))
			Fade();
	}

	// Host only
	public void Fire()
	{
		Run.FireGun(Id, Mounts, 0);
		Fade();
	}

	// Host only. It is gone, and nobody gets anything for it.
	public void Fade()
	{
		if (Run.RemoveEnemy(this))
			Run.Flash(GlobalPosition, 34f, FadeColor, BlastKind.Silent);
	}

	public override void _Process(double delta)
	{
		if (!IsInstanceValid(_clock))
			_clock = Run.Enemies.OfType<Midnight>().FirstOrDefault();

		Modulate = new Color(1f, 1f, 1f, 0.85f + 0.15f * Mathf.Sin((float)Run.Time * 2f + Id));
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_clock is not { IsFinale: true })
			return;

		float part = 1f - (float)(_clock.WarningLeft / Midnight.FinaleTime);
		bool isLocked = _clock.WarningLeft < LockTime;

		DrawLine(Vector2.Zero, new Vector2(0f, -LineLength), new Color(LineColor, isLocked ? 0.75f : 0.2f + 0.2f * part), isLocked ? 2.5f : 1.5f);
	}
}
