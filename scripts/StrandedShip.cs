// A friendly ship without engines, that needs time until it can jump.
public partial class StrandedShip : Enemy
{
	public override bool IsFriendly => true;
	public override bool IsTarget => true;

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = Layers.Players;
	}
}
