using System.Linq;
using Godot;

// Fights for the party without belonging to anybody. Enemies attack it too.
public partial class PatrolShip : Enemy
{
	private const float CircleDistance = 430f;
	private const float LookAhead = 0.45f;

	private static readonly Color LineColor = new(0.5f, 1f, 0.7f);

	public override bool IsFriendly => true;
	public override bool IsTarget => true;
	public override bool TakesTurns => false;

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = Layers.Players;

		foreach (GunMountScript mount in Mounts)
		{
			mount.Gun.TargetMask = Layers.HitByPlayers;
			mount.Gun.Kind = DamageKind.Kinetic;
		}

		Sprite2D sprite = GetNode<Sprite2D>("Sprite2D");
		Sprite2D outline = UiStyle.CreateOutline(sprite.Texture, LineColor);

		outline.ShowBehindParent = true;
		sprite.AddChild(outline);
	}

	protected override Node2D PickTarget()
	{
		return Run.Enemies
			.Where(enemy =>
				enemy.IsAlive &&
				!enemy.IsFriendly &&
				!enemy.IsObstacle &&
				!enemy.IsProtected &&
				enemy is not Mine)
			.MinBy(enemy => enemy.GlobalPosition.DistanceSquaredTo(GlobalPosition));
	}

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		Vector2 center = Target.GlobalPosition;
		float angle = center.AngleToPoint(GlobalPosition) + LookAhead;

		FlyToFight(
			Run.Encounter.KeepInside(center + Vector2.FromAngle(angle) * CircleDistance),
			delta
		);
		TurnToward(Velocity, delta);
	}
}
