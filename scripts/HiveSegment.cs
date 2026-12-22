using System.Linq;
using Godot;

// One piece of the second boss. Follows the piece in front of it, and protects the
// head of its own worm. What it attacks with is set in its scene, so losing one takes
// that attack away.
public partial class HiveSegment : Enemy
{
	private const float Gap = 135f;
	private const float MaxSpeed = 448f;

	public override bool Protects(Enemy other)
	{
		return base.Protects(other) && other.Chain == Chain;
	}

	protected override void Move(double delta)
	{
		// The segment that came right before it, or the head when it is the first
		Enemy previous = Run.Enemies
			.Where(enemy => enemy is HiveSegment && enemy.Chain == Chain && enemy.Id > Id && enemy.IsAlive)
			.MinBy(enemy => enemy.Id) ??
			Run.Enemies.FirstOrDefault(enemy => enemy is HiveHead && enemy.Chain == Chain && enemy.IsAlive);

		if (previous == null)
			return;

		Vector2 way = previous.GlobalPosition - GlobalPosition;
		float tooFar = way.Length() - Gap;

		TurnToward(way, delta);
		Dash(way.Normalized() * Mathf.Clamp(tooFar * 4f, -MaxSpeed, MaxSpeed));
	}
}
