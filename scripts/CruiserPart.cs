using Godot;

// A turret or the engine of a Cruiser. Has a hull of its own and moves with the
// ship.
public partial class CruiserPart : Enemy
{
	// Host only
	public Enemy Body { get; set; }
	public Vector2 Place { get; set; }

	public override bool TakesTurns => false;
	protected override bool AvoidsShips => false;
	protected override bool AvoidsObstacles => false;

	protected override void Move(double delta)
	{
		// Escaped without it
		if (!IsInstanceValid(Body) || Body.IsQueuedForDeletion())
		{
			Run.RemoveEnemy(this);
			return;
		}

		GlobalPosition = Body.ToGlobal(Place);
		Rotation = Body.Rotation;
	}
}
