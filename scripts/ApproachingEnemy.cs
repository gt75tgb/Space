using Godot;

// Comes closer slowly and then stays there, facing the ship it attacks.
public partial class ApproachingEnemy : Enemy
{
	[Export]
	public float HoldDistance = 360f;

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		Vector2 away = (GlobalPosition - Target.GlobalPosition).Normalized();

		FlyToFight(
			Run.Encounter.KeepInside(Target.GlobalPosition + away * HoldDistance),
			delta
		);
		TurnToward(-away, delta);
	}
}
