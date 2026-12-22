using System.Linq;
using Godot;

// Flies beside the leader, or whoever is hurt the most, and protects everything
// around itself. Gets out of the way of ships, but not faster than a ship can follow.
public partial class ShieldTender : Enemy
{
	private const float DodgeDistance = 330f;
	private const float DodgeSpeed = 1.1f;

	// Where it is, seen from the one it follows: 0 is right behind it. Beside it, a
	// ship can always shoot at one of two.
	private const float SideAngle = 1.45f;

	[Export]
	public float ShieldRange = 420f;

	// How far it stays from the enemy it follows
	[Export]
	public float FollowDistance = 300f;

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		Enemy patient = Run.Enemies
			.Where(enemy => enemy.Counts && enemy is not ShieldTender)
			.OrderByDescending(enemy => enemy.IsLeader)
			.ThenBy(enemy => enemy.Hull / enemy.MaxHull)
			.FirstOrDefault();

		Vector2 fromShip = GlobalPosition - Target.GlobalPosition;
		SpeedFactor = 1f;

		// With nobody left to protect it only runs
		if (patient == null || fromShip.Length() < DodgeDistance)
		{
			SpeedFactor = DodgeSpeed;
			Vector2 escape = fromShip.Normalized().Rotated(Id % 2 == 0 ? 0.5f : -0.5f);
			FlyToward(Run.Encounter.KeepInside(GlobalPosition + escape * 400f), delta);
			TurnToward(-fromShip, delta);
			return;
		}

		Vector2 center = patient.GlobalPosition;
		Vector2 away = (center - Target.GlobalPosition).Normalized();

		// Two of them go to different sides
		float side = Id % 2 == 0 ? SideAngle : -SideAngle;

		FlyToward(
			Run.Encounter.KeepInside(center + away.Rotated(side) * FollowDistance),
			delta
		);
		TurnToward(-away, delta);
	}

	public override bool Protects(Enemy other)
	{
		return base.Protects(other) ||
			(other.Counts &&
			other is not ShieldTender &&
			GlobalPosition.DistanceTo(other.GlobalPosition) < ShieldRange);
	}
}
