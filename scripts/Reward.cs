public enum RewardKind
{
	Item,
	Repair,
	Credits,
	MaxHull,
	LargeMount,
	Upgrade,

	// Only in the packages of an arena: points of armor, a ship, and an upgrade that is
	// picked already. That one is the item ID times ten, plus which of its upgrades.
	Armor,
	Ship,
	KnownUpgrade,

	// For one weapon, or for the storage
	Augment
}

// One of the things a player can pick. Value is the item ID, how much hull or
// how many credits, or which augment.
public readonly record struct Reward(RewardKind Kind, int Value);
