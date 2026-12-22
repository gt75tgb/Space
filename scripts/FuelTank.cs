// Stands around like a rock until somebody shoots it.
public partial class FuelTank : Enemy
{
	private const float BlastRadius = 280f;
	private const float BlastDamage = 48f;

	public override bool IsObstacle => true;
	public override bool Leaks => true;

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = Layers.Obstacles;
	}

	public override void OnDestroyed()
	{
		Run.ExplodeAt(Position, BlastRadius, BlastDamage, Layers.BothSides);
	}
}
