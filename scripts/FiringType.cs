// How a weapon fires. Decides which four upgrades it can get, see WeaponUpgrades.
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
