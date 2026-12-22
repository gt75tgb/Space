public enum RewardKind
{
	Item,
	Repair,
	Credits,
	MaxHull,
	LargeMount,
	Upgrade
}

// One of the things a player can pick. Value is the item ID, how much hull or
// how many credits, or the mount of the weapon that gets upgraded.
public readonly record struct Reward(RewardKind Kind, int Value);
