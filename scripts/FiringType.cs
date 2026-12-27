// How a weapon fires. Decides which of the augments fit that change how it fires, see Augments.
// The numbers are in WeaponDatabase.tres, and the order is the one in Upgrade.
public enum FiringType
{
	Gun,
	Blast,
	Missile,
	Beam,
	Lightning,

	// Small ones that fire by themselves
	Small,

	// Shield chargers and target painters
	Helper,
	Hangar
}
