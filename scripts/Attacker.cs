// Who has done some damage, and with what. Only players count, so everything that
// enemies do comes from nobody, which is the same as default.
public readonly record struct Attacker(long PlayerId, int ItemId)
{
	// For what doesn't come from an item. Those have IDs from 0, which is the Laser.
	public const int Other = -1;
	public const int Ramming = -2;
	public const int OwnFighters = -3;

	// What augments do besides the hits of their weapon, see ShipAugments
	public const int Augment = -4;

	// The guns of an enemy that an invader flies have a number of their own, and still belong to
	// nobody. Each invader has another one, from their place in the list.
	private const int FirstInvader = -100;

	// And those that the game flies during an invasion have one for their kind, so that the
	// RunLog can compare them
	private const int FirstKind = -1000;

	public static int GetCode(int invader) => FirstInvader - invader;
	public static int GetKindCode(int kind) => FirstKind - kind;

	// The place of the invader, below 0 for all others
	public int Invader => PlayerId == 0 && ItemId <= FirstInvader && ItemId > FirstKind ? FirstInvader - ItemId : -1;

	// Below 0 for all others
	public int EnemyKind => PlayerId == 0 && ItemId <= FirstKind ? FirstKind - ItemId : -1;

	// The weapons of players also say on which mount they are, because the augments are
	// different for each. Added to their ID above everything that GameData looks at.
	private const int MountStep = 1000;

	public static int WithMount(int itemId, int mountId) => itemId + (mountId + 1) * MountStep;

	// Below 0 for whatever isn't on a mount
	public static int GetMount(int itemId) => itemId < MountStep ? -1 : itemId / MountStep - 1;

	public static int WithoutMount(int itemId) => itemId < MountStep ? itemId : itemId % MountStep;
}
