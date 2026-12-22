// How a group of enemies gets into the arena.
public enum ArrivalKind
{
	// Where the data of the fight says
	AtPlace,

	// Together from one edge
	Side,

	// Half of them from the opposite edge
	TwoSides,

	// From every direction at the same time
	Around,

	// Close to a ship, after a warning flash
	Jump,

	// From behind rocks
	Ambush,

	// Out of a boss, see EncounterData.FromHangar
	Hangar
}
