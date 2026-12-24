// What a wing does. The numbers are sent.
public enum WingOrder
{
	Defend,
	Attack,

	// Only enemies: all craft of the player that the target is
	Hunt,

	// Only players: back into the hangar, and stay there. See FlightDeck.
	Land
}
