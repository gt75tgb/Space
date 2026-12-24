// A civilian station without any weapons. Stands still, and everybody flies around it.
public partial class Station : Enemy
{
	public override bool IsFriendly => true;
	public override bool IsTarget => true;
	public override bool IsInTheWay => true;

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = Layers.Players;
	}
}
