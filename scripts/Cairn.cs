using System.Linq;
using Godot;

// A lithoid boulder full of Shards. It has no weapon and only comes closer, and it breaks
// when it gets there or when it is destroyed. Destroying it early keeps the Shards away.
public partial class Cairn : Enemy
{
	[Export]
	public PackedScene Pieces;

	[Export]
	public int PieceCount = 6;

	// From its edge to that of a ship
	[Export]
	public float BreakDistance = 110f;

	// Otherwise it would never get close enough
	protected override bool AvoidsShips => false;

	// It never attacks by itself, so it doesn't take a turn from others
	public override bool TakesTurns => false;

	// It bursts at once, and a wreck would lie over the Shards
	public override bool BreaksApart => false;

	protected override void Move(double delta)
	{
		if (Run.Ships.Any(IsClose) || (Target != null && Pilot == null && IsClose(Target)))
		{
			Run.DestroyEnemy(this);
			return;
		}

		if (Target == null)
			return;

		FlyToward(Target.GlobalPosition, delta);
		TurnToward(Velocity, delta);
	}

	private bool IsClose(Node2D target)
	{
		float reach = Size + BreakDistance + target switch
		{
			Ship ship => ship.Radius,
			Enemy enemy => enemy.Size,
			_ => 0f
		};

		return !target.IsQueuedForDeletion() &&
			GlobalPosition.DistanceTo(target.GlobalPosition) < reach &&
			Run.Encounter.CanSee(this, target);
	}

	public override void OnDestroyed()
	{
		for (int i = 0; i < PieceCount; i++)
		{
			Vector2 side = Vector2.FromAngle(Rotation + i * Mathf.Tau / PieceCount);
			Run.SpawnNextTick(Pieces, Position + side * Size * 0.7f, side.Angle() + Mathf.Pi / 2f);
		}
	}
}
