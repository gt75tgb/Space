using System.Linq;

// Something worth having. Ships collect it by touching it, thieves drag it out
// of the arena.
public partial class Crate : Enemy
{
	private const float CollectDistance = 150f;

	public override bool IsFriendly => true;

	// Host only, null when nobody has it
	public Thief Thief { get; private set; }

	public bool IsFree => !IsInstanceValid(Thief) || !Thief.IsAlive;

	public override void _Ready()
	{
		base._Ready();

		// Shots and ships go through it
		CollisionLayer = 0;
	}

	protected override void Move(double delta)
	{
		if (!IsFree)
			return;

		bool isReached = Run.Ships.Any(ship =>
			ship.GlobalPosition.DistanceTo(GlobalPosition) < CollectDistance);

		if (isReached && Run.Encounter is SalvageEncounter race)
			race.Collect(this);
	}

	public void AttachTo(Thief thief)
	{
		Thief = thief;
	}
}
