using Godot;

// Stops everything like any rock, until it has been shot to pieces.
public partial class BreakableRock : Enemy
{
	// What it breaks into, and how many of them
	[Export]
	public PackedScene Pieces;

	[Export]
	public int PieceCount = 3;

	public override bool IsObstacle => true;

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = Layers.Obstacles;
	}

	public override void OnDestroyed()
	{
		if (Pieces == null)
			return;

		for (int i = 0; i < PieceCount; i++)
		{
			Vector2 side = Vector2.FromAngle(Rotation + i * Mathf.Tau / PieceCount);
			Run.SpawnNextTick(Pieces, Position + side * Size * 0.75f, side.Angle());
		}
	}
}
