using System.Linq;
using Godot;

// Burns, flies to where most of the party is and explodes there. Destroying it
// makes it explode too, which is best next to its friends.
public partial class FireShip : Enemy
{
	private const float BlastRadius = 235f;
	private const float BlastDamage = 24f;

	// Ships this close to each other count as a group
	private const float GroupSize = 600f;
	private const float TouchRoom = 14f;

	protected override bool AvoidsShips => false;
	public override bool TakesTurns => false;

	protected override Node2D PickTarget()
	{
		return Run.Ships
			.Where(ship => !ship.IsQueuedForDeletion())
			.OrderByDescending(ship => Run.Ships.Count(other =>
				other.GlobalPosition.DistanceTo(ship.GlobalPosition) < GroupSize))
			.ThenBy(ship => ship.GlobalPosition.DistanceSquaredTo(GlobalPosition))
			.FirstOrDefault();
	}

	protected override void Move(double delta)
	{
		if (Pilot != null)
		{
			FlyToward(Target.GlobalPosition, delta);
			TurnToward(Velocity, delta);

			if (Run.Ships.Any(IsTouching))
				Run.DestroyEnemy(this);

			return;
		}

		if (Target is not Ship ship)
			return;

		FlyToward(ship.GlobalPosition, delta);
		TurnToward(Velocity, delta);

		if (IsTouching(ship))
			Run.DestroyEnemy(this);
	}

	private bool IsTouching(Ship ship) =>
		GlobalPosition.DistanceTo(ship.GlobalPosition) < ship.Radius + Size + TouchRoom;

	public override void OnDestroyed()
	{
		Run.ExplodeAt(Position, BlastRadius, BlastDamage, Layers.BothSides, AsAttacker);
	}
}
