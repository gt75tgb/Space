using Godot;

// Big and slow, and full of drones that come out when it breaks.
public partial class Splitter : ApproachingEnemy
{
	[Export]
	public PackedScene Pieces;

	[Export]
	public int PieceCount = 4;

	public override void OnDestroyed()
	{
		for (int i = 0; i < PieceCount; i++)
		{
			Vector2 side = Vector2.FromAngle(Rotation + i * Mathf.Tau / PieceCount);
			Run.SpawnNextTick(Pieces, Position + side * Size * 0.8f, side.Angle() + Mathf.Pi / 2f);
		}
	}
}
