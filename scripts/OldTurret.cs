using System.Linq;
using Godot;

// Left over from an old fight. A ship that stays next to it for a moment wakes it
// up, and then it fights for the party.
public partial class OldTurret : Enemy
{
	private const float Reach = 300f;
	private const double WakeTime = 4.0;
	private const double FightTime = 60.0;
	private const float Power = 0.6f;

	private static readonly Color RingColor = new(0.5f, 1.6f, 0.8f);

	// Every machine counts by itself, because all of them see the same ships
	private double _progress;

	public override bool IsObstacle => true;
	public override bool Leaks => false;

	public override void _Ready()
	{
		base._Ready();

		// Ships and shots go over it
		CollisionLayer = 0;
	}

	public override void _Process(double delta)
	{
		if (Run.IsPaused)
			return;

		bool isClose = Run.Ships.Any(ship => ship.Position.DistanceTo(Position) < Reach);

		_progress = Mathf.Clamp(_progress + (isClose ? delta : -delta * 2.0), 0.0, WakeTime);
		QueueRedraw();
	}

	protected override void Move(double delta)
	{
		if (_progress < WakeTime)
			return;

		Ship ship = Run.Ships.MinBy(other => other.Position.DistanceTo(Position));
		Vector2 place = Position;

		if (ship == null || !Run.RemoveEnemy(this))
			return;

		Run.Flash(place, 120f, RingColor, BlastKind.Collect);

		FriendlyCraft turret =
			Run.LaunchCraft(ship, Effects.Load("res://enemies/captured_turret.tscn"), place, 0f, Power, Attacker.Other);
		turret.Lifetime = FightTime;
	}

	protected override void Hurt(float damage, DamageKind kind, bool ignoresShields)
	{
		// Nobody can destroy it
	}

	public override void _Draw()
	{
		DrawArc(Vector2.Zero, Reach, 0f, Mathf.Tau, 72, new Color(RingColor, 0.12f), 2f);

		if (_progress <= 0.0)
			return;

		float part = (float)(_progress / WakeTime);
		DrawArc(Vector2.Zero, 46f, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * part, 40, RingColor, 4f);
	}
}
