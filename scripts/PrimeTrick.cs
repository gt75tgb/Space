// What is special about a prime enemy, one for each. The numbers are sent, so new ones
// come at the end. See PrimeTricks for the list and Trick for what they do.
public enum PrimeTrick
{
	None,

	// Who to shoot first
	BattleOrders,
	Avenger,
	BloodBond,

	// When to shoot
	HotGuns,
	SelfRepair,
	LastStand,

	// What to shoot with
	AdaptivePlating,
	Decoys,

	// Where to be
	StaticField,
	DistressCall,
	Vendetta
}
