using Godot;

// Holds on to the shield of a ship and drinks from it until nothing is left.
public partial class Leech : ClingingEnemy
{
	private const float DrainPerSecond = 3f;

	// How far out it sits, as a part of the body
	private const float EdgePart = 0.62f;

	protected override Vector2? PickPlace(Ship ship)
	{
		if (ship.Shield is not { IsUp: true })
			return null;

		// On the side where it is already
		Vector2 direction = ship.ToLocal(GlobalPosition).Normalized();
		return ship.ToGlobal(direction * ship.BodyShape.GetRect().Size * EdgePart);
	}

	protected override bool Cling(double delta)
	{
		if (Host.Shield is not { IsUp: true } shield)
			return false;

		shield.Take(DrainPerSecond * (float)delta);

		if (Run.IsInvasion)
			Run.CreditEnemy(AsAttacker, DrainPerSecond * (float)delta);

		return true;
	}
}
