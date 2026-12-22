using System.Linq;
using Godot;

// The safe area gets smaller and smaller. Progress is its radius.
public partial class MinefieldEncounter : CombatEncounter
{
	private static readonly Color DangerColor = new(2f, 0.4f, 0.25f);

	// Seconds between hits on ships that are outside
	private const double HitInterval = 1.0;

	[Export]
	public float StartRadius = 2650f;

	[Export]
	public float EndRadius = 650f;

	[Export]
	public float ShrinkSeconds = 90f;

	[Export]
	public float DamagePerSecond = 4f;

	private double _nextHit = HitInterval;

	public override void _Ready()
	{
		base._Ready();
		Progress = StartRadius;
	}

	public override void Tick(double delta)
	{
		base.Tick(delta);

		float shrinkSpeed = (StartRadius - EndRadius) / ShrinkSeconds;
		Progress = Mathf.Max(Progress - shrinkSpeed * (float)delta, EndRadius);

		_nextHit -= delta;

		if (_nextHit > 0.0)
			return;

		_nextHit = HitInterval;

		// A copy, because the damage can destroy ships
		foreach (Ship ship in Run.Ships.ToArray())
		{
			if (ship.GlobalPosition.Length() > Progress)
				ship.TakeDamage(DamagePerSecond);
		}
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	public override void _Draw()
	{
		base._Draw();
		DrawArc(Vector2.Zero, Progress, 0f, Mathf.Tau, 128, new Color(DangerColor, 0.8f), 6f);

		// Everything outside is red. The ring is wide enough to cover it all.
		DrawArc(
			Vector2.Zero,
			Progress + 1500f,
			0f,
			Mathf.Tau,
			128,
			new Color(1f, 0.15f, 0.1f, 0.12f),
			3000f
		);
	}
}
