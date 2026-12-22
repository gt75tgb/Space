using System.Linq;
using Godot;

// A bubble that stays where it was made. Enemy shots and missiles in it are
// slow. Every machine makes its own, so nothing is sent for it.
public partial class SlowField : Node2D
{
	// Speed of shots in here, as a part of their normal speed
	private const float ShotSpeed = 0.3f;

	// Missiles leave the slow effect this many seconds after the bubble
	private const double MissileTime = 0.3;

	// Above 1, so that it glows
	private static readonly Color FieldColor = new(0.9f, 0.8f, 2f);

	// Speed of enemies in here, and how long they stay slow after they have left
	private const float EnemySpeed = 0.6f;
	private const double EnemyTime = 0.3;

	public float Radius;
	public double TimeLeft;

	// With its options: a ship that it moves with, or whether it slows enemies too
	public Ship Follows;
	public Run SlowsEnemiesOf;

	public override void _PhysicsProcess(double delta)
	{
		TimeLeft -= delta;

		if (TimeLeft <= 0.0)
		{
			QueueFree();
			return;
		}

		if (IsInstanceValid(Follows))
			Position = Follows.Position;

		if (SlowsEnemiesOf != null)
		{
			foreach (Enemy enemy in SlowsEnemiesOf.Enemies)
			{
				if (!enemy.IsFriendly && !enemy.IsObstacle && enemy is not Missile && IsInside(enemy))
					enemy.Slow(EnemyTime, EnemySpeed);
			}
		}

		// All shots are next to this in the run scene
		foreach (Bullet bullet in GetParent().GetChildren().OfType<Bullet>())
		{
			bool isEnemy = (bullet.CollisionMask & Layers.Players) != 0;

			if (isEnemy && IsInside(bullet))
				bullet.SlowDown(ShotSpeed);
		}

		foreach (Missile missile in GetTree().GetNodesInGroup(Missile.Group).OfType<Missile>())
		{
			if (IsInside(missile))
				missile.Slow(MissileTime);
		}
	}

	private bool IsInside(Node2D thing)
	{
		return thing.GlobalPosition.DistanceTo(GlobalPosition) < Radius;
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	public override void _Draw()
	{
		// Fades during the last second
		float fade = Mathf.Clamp((float)TimeLeft, 0f, 1f);

		DrawCircle(Vector2.Zero, Radius, new Color(FieldColor, 0.07f * fade));
		DrawArc(Vector2.Zero, Radius, 0f, Mathf.Tau, 96, new Color(FieldColor, 0.6f * fade), 4f);
	}
}
