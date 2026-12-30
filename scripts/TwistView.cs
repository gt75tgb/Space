// What the host tells everyone to show. One message is enough for all of them,
// see Run.ShowTwist.
public enum TwistView
{
	// A place, its size and how many seconds it is open
	Wormhole,

	// Where the light comes from, and how many seconds are left
	FlareWarning,
	Flare,

	// The bonus goal of the fight can't be reached any more
	GoalLost,

	// What a mine has left behind, and how far its blast reached
	Cloud,

	// A place, its size and how many seconds everybody can hide in it
	Ink,

	// The ID of a prime enemy without its minus, and the new state of its trick
	Trick
}
