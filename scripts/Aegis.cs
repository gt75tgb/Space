using System.Linq;
using Godot;

// Carries a shield that is big enough for its whole group. Shots from outside
// stop at it, those of a ship that has flown inside don't.
public partial class Aegis : Enemy
{
	// The size of the body that the bubble is made for, so the bubble itself
	// reaches a bit more than 330 px
	private const float DomeSize = 410f;

	private const float HoldDistance = 640f;

	protected override Vector2 BubbleSize => Vector2.One * DomeSize;
	protected override bool HasDome => true;

	// It has to stay with the others
	public override bool SpreadsOut => false;

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		// In the middle of the others, but never too close to the ship
		Enemy[] others = Run.Enemies
			.Where(enemy =>
				enemy != this &&
				enemy.Counts &&
				enemy.IsAlive &&
				enemy.GlobalPosition.DistanceTo(Target.GlobalPosition) > HoldDistance * 0.6f)
			.ToArray();

		Vector2 center = others.Length > 0
			? others.Aggregate(Vector2.Zero, (sum, enemy) => sum + enemy.GlobalPosition) / others.Length
			: GlobalPosition;
		Vector2 away = (center - Target.GlobalPosition).Normalized();
		float distance = Mathf.Max(center.DistanceTo(Target.GlobalPosition), HoldDistance);

		FlyToFight(
			Run.Encounter.KeepInside(Target.GlobalPosition + away * distance),
			delta
		);
		Turn(delta);
	}

	protected virtual void Turn(double delta)
	{
		Rotation += 0.15f * (float)delta;
	}
}
