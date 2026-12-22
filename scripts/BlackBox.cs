using System.Linq;
using Godot;

// Something that the party has to carry to the exit. It hangs behind the ship
// that has it, and the big weapons of that ship don't work meanwhile.
public partial class BlackBox : Enemy
{
	private const float GrabRoom = 60f;

	// Behind the end of the ship
	private const float HangDistance = 30f;
	private const float SamePlace = 40f;

	private Ship _carrier;
	private bool _wasFound;

	public override bool IsFriendly => true;
	public override bool Leaks => false;

	// Host only
	public bool IsCarried => _carrier != null;

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = 0;
		ZIndex = 1;
	}

	// Every machine sees that from where it is
	public bool IsCarriedBy(Ship ship) => Position.DistanceTo(GetPlace(ship)) < SamePlace;

	private static Vector2 GetPlace(Ship ship)
	{
		return ship.Position + Vector2.Down.Rotated(ship.Rotation) * (ship.Radius + HangDistance);
	}

	protected override void Move(double delta)
	{
		// Its ship is gone, so it stays where that was
		if (_carrier != null && (!IsInstanceValid(_carrier) || _carrier.IsQueuedForDeletion()))
			_carrier = null;

		if (_carrier == null)
		{
			_carrier = Run.Ships
				.Where(ship => !ship.IsQueuedForDeletion())
				.FirstOrDefault(ship => ship.Position.DistanceTo(Position) < ship.Radius + GrabRoom);

			if (_carrier == null)
				return;

			if (!_wasFound)
				Run.Say("We have the box. Whoever carries it can't fire the big weapons", false);

			_wasFound = true;
		}

		Position = GetPlace(_carrier);
		Rotation = _carrier.Rotation;
	}
}
